using System;
using System.Collections.Generic;
using GameKit.Core;

namespace GameKit.Samples.Arena.Core
{
    // 1 人で勝ち抜き戦を遊ぶときの、所持パーツ・進み具合・いま戦っている回。組み替えから決着までの流れを Unity に依存させないのは、
    // 報酬が所持に入り次の回へ進むところまでを、dotnet のテストで機器無しに確かめるため。
    // 所持は core の Inventory (枠に着けていないパーツ) と Equipment (枠に着けたパーツ) で持ち、Equipment が補正を手元の機体の StatSheet に乗せる。
    public sealed class Career
    {
        private TournamentRound _playing;

        public Career(Content content, Tournament tournament, Holdings owned, TournamentProgress progress = null)
        {
            Content = content ?? throw new ArgumentNullException(nameof(content));
            Tournament = tournament ?? throw new ArgumentNullException(nameof(tournament));
            if (owned == null)
            {
                throw new ArgumentNullException(nameof(owned));
            }

            ArenaTournament.Check(tournament, content);
            CheckFits(owned, nameof(owned));
            Inventory = new Inventory(content.Armory.Items);
            Stats = new StatSheet(content.Spec.BaseStats);
            Equipment = new Equipment(content.Armory.Equipment, Stats, Inventory);
            Put(owned);

            progress ??= new TournamentProgress(tournament);

            // 別の並びの進み具合を受けると、回の添字が今の並びのどの回を指すか分からなくなるので断る。
            if (!ReferenceEquals(progress.Tournament, tournament))
            {
                throw new ArgumentException("the progress belongs to another tournament", nameof(progress));
            }

            Progress = progress;
        }

        public Content Content { get; }

        public Tournament Tournament { get; }

        // 枠に着けていないパーツ。
        public Inventory Inventory { get; }

        // 枠に着けたパーツ。
        public Equipment Equipment { get; }

        // 基の値に枠のパーツの補正を乗せた、手元の機体の能力。試合の機体は PlayerBuild から自分の StatSheet を作るので、試合の中の変化はここに来ない。
        public StatSheet Stats { get; }

        // 今の所持の写し。保存と組み替えの途中の組はこの形で扱う。
        public Holdings Owned
        {
            get
            {
                var carried = new List<string>();
                foreach (var stack in Inventory.Stacks)
                {
                    // 同じパーツは 1 つしか持たない規則なので、Inventory を直に触って重ねた分は 1 つに数える。
                    if (!carried.Contains(stack.ItemId) && Equipment.Spec.FindItem(stack.ItemId) != null)
                    {
                        carried.Add(stack.ItemId);
                    }
                }

                var equipped = new List<EquippedItem>();
                foreach (var entry in Equipment.Equipped)
                {
                    carried.Remove(entry.ItemId);
                    equipped.Add(entry);
                }

                return new Holdings(carried, equipped);
            }
        }

        public TournamentProgress Progress { get; private set; }

        // 優勝したあとは、次の StartRound で最初の回から始め直す。
        public TournamentRound NextRound => Progress.Current ?? Tournament.Rounds[0];

        // StartRound から Finish か Abandon までの間。
        public bool IsPlaying => _playing != null;

        // 今の枠のパーツの組。
        public RobotBuild PlayerBuild => Content.Build(Equipment.Equipped);

        // 組み替えで決めた所持に替える。試合の途中に替えると、決着で足す報酬がどちらの所持に入るか決まらないので断る。
        public void Equip(Holdings owned)
        {
            if (owned == null)
            {
                throw new ArgumentNullException(nameof(owned));
            }

            if (IsPlaying)
            {
                throw new InvalidOperationException("the owned parts cannot change during a round; finish or abandon it first");
            }

            CheckFits(owned, nameof(owned));
            Put(owned);
        }

        // 手元の機体は参加の一覧の 1 番目に入るので、この id になる。
        public const int PlayerRobotId = 0;

        public static Side PlayerSide => Side.FromTeam(ArenaTournament.PlayerTeam);

        // 枠に着けていないパーツ (Inventory) か、枠に着けたパーツ (Equipment) にあれば持っている。
        // 枠に着けたパーツは Inventory から出ているので、Inventory だけで決めると、着けている報酬をもう一度新しく手に入れたことになる。
        public bool Owns(string itemId)
        {
            if (itemId == null)
            {
                return false;
            }

            if (Inventory.CountOf(itemId) > 0)
            {
                return true;
            }

            foreach (var entry in Equipment.Equipped)
            {
                if (string.Equals(entry.ItemId, itemId, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        // playerRobotId は見た目と名前を引く robots.json の id で、組はその機体の組でなく今の枠のパーツから作る。
        // 回の味方 (allies) は手元の機体と同じ陣営に、相手 (opponents) は向かいの陣営に出る。手元の機体のほかはゲームが AI で動かす。
        public Game StartRound(string playerRobotId)
        {
            if (IsPlaying)
            {
                throw new InvalidOperationException("finish or abandon the round being played before starting another");
            }

            if (Progress.IsChampion)
            {
                Progress = new TournamentProgress(Tournament);
            }

            var round = Progress.Current;
            if (playerRobotId == null)
            {
                throw new ArgumentNullException(nameof(playerRobotId));
            }

            var game = new Game(Content, ArenaTournament.EntrantsOf(round, playerRobotId, PlayerBuild), round.StageId);
            _playing = round;
            return game;
        }

        // winner は Game.Ended の値で、引き分けなら null。手元の機体の陣営 (PlayerSide) が勝てば報酬を品として Inventory へ足して次の回へ進む。
        // 手元の機体が倒れても、味方が残って勝てば勝ちに数える。すでに持っている報酬は足さない。
        public TournamentResult Finish(Side? winner)
        {
            if (!IsPlaying)
            {
                throw new InvalidOperationException("no round is being played");
            }

            TournamentResult result;
            if (!winner.HasValue)
            {
                result = Progress.Draw();
            }
            else if (winner.Value == PlayerSide)
            {
                result = Progress.Win(Owns);
            }
            else
            {
                result = Progress.Lose();
            }

            // 足せないまま進むと、その報酬を二度と手に入れられないので、進み具合を変える前に断る。
            if (result.RewardIsNew && Inventory.Add(result.RewardItemId, 1) < 1)
            {
                throw new InvalidOperationException("the inventory has no room for the reward '" + result.RewardItemId + "'");
            }

            Progress = result.Progress;
            _playing = null;
            return result;
        }

        // 決着させずに抜ける。負けとして数えないのは、遊び手が自分で抜けたのか止まったのかを、ここでは分けられないため。
        public void Abandon()
        {
            _playing = null;
        }

        // 読めなければ problems に理由を残し、FallbackTournament を使う。
        public static Tournament ReadTournament(ContentSource source, Content content, ICollection<string> problems)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }

            return ContentSourceReader.ReadOr(
                source,
                (text, name) => ArenaTournamentJson.Parse(text, name, content),
                FallbackTournament(content),
                Log.Tag,
                problems);
        }

        // 読めなければ problems に理由を残し、FallbackOwned を使う。
        public static Holdings ReadStarter(ContentSource source, Content content, ICollection<string> problems)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }

            return ContentSourceReader.ReadOr(
                source,
                (text, name) => HoldingsJson.ParseStarter(text, name, content.Armory),
                FallbackOwned(content),
                Log.Tag,
                problems);
        }

        // 既定の並びがゲームの JSON の機体やステージに合わなければ、2 番目 (1 機しか無ければ 1 番目) の機体と 1 番目のステージの 1 回だけにする。
        // ゲームが JSON を差し替えても、勝ち抜き戦の JSON が読めないだけで遊べなくならないようにするため。
        public static Tournament FallbackTournament(Content content)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            foreach (var round in ArenaTournament.Default.Rounds)
            {
                if (ArenaTournament.ProblemOf(round, content, false, out _) != null)
                {
                    var robots = content.Robots.Robots;
                    var opponent = new[] { robots[Math.Min(1, robots.Count - 1)].Id };
                    return new Tournament(new[] { new TournamentRound(opponent, null, content.Stages[0].Id) });
                }
            }

            return ArenaTournament.Default;
        }

        // 既定の所持がゲームのパーツの表で組めなければ、1 番目の機体の組のパーツだけを着けて持たせる。機体の組は Content が組めると確かめてある。
        public static Holdings FallbackOwned(Content content)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            if (Fits(Holdings.Starter, content))
            {
                return Holdings.Starter;
            }

            // 機体の組は同じパーツを 2 つの枠に着けてもよいが、所持は同じパーツを 1 つしか持たないので、2 つ目からは空の枠にする。
            var equipped = new List<EquippedItem>();
            var used = new HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in content.Robots.Robots[0].Equipped)
            {
                if (used.Add(entry.ItemId))
                {
                    equipped.Add(entry);
                }
            }

            return new Holdings(null, equipped);
        }

        private static bool Fits(Holdings owned, Content content)
        {
            return ProblemOf(owned, content) == null;
        }

        private static string ProblemOf(Holdings owned, Content content)
        {
            foreach (var id in owned.Carried)
            {
                if (!content.Armory.Contains(id))
                {
                    return "no part with id '" + id + "'";
                }
            }

            return content.Armory.ProblemOf(owned.Equipped, out _);
        }

        // パーツの表に無い id を持つ所持は、書いたセーブが読み直せなくなるので、組めない組と一緒に断る。
        private void CheckFits(Holdings owned, string name)
        {
            var problem = ProblemOf(owned, Content);
            if (problem != null)
            {
                throw new ArgumentException("the owned parts do not fit the parts table: " + problem, name);
            }
        }

        // 枠のパーツは Restore で所持品を通さずに置く。着けていないパーツは先に所持品へ入れ直してあるため。
        private void Put(Holdings owned)
        {
            Inventory.Clear();
            foreach (var id in owned.Carried)
            {
                if (Inventory.Add(id, 1) < 1)
                {
                    throw new ArgumentException("the inventory has no room for part '" + id + "'", nameof(owned));
                }
            }

            Equipment.Restore(owned.Equipped);
        }
    }
}
