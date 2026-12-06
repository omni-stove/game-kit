using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Arena.Core
{
    // 1 人で勝ち抜き戦を遊ぶときの、所持パーツ・進み具合・いま戦っている回。組み替えから決着までの流れを Unity に依存させないのは、
    // 報酬が所持に入り次の回へ進むところまでを、dotnet のテストで機器無しに確かめるため。
    public sealed class Career
    {
        private TournamentRound _playing;

        public Career(Content content, Tournament tournament, OwnedParts owned, TournamentProgress progress = null)
        {
            Content = content ?? throw new ArgumentNullException(nameof(content));
            Tournament = tournament ?? throw new ArgumentNullException(nameof(tournament));
            if (owned == null)
            {
                throw new ArgumentNullException(nameof(owned));
            }

            tournament.Check(content);
            CheckFits(owned, nameof(owned));
            Owned = owned;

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

        public OwnedParts Owned { get; private set; }

        public TournamentProgress Progress { get; private set; }

        // 優勝したあとは、次の StartRound で最初の回から始め直す。
        public TournamentRound NextRound => Progress.Current ?? Tournament.Rounds[0];

        // StartRound から Finish か Abandon までの間。
        public bool IsPlaying => _playing != null;

        // 今の所持の組に tuning の baseStats を足した、手元の機体の能力。
        public RobotStats PlayerStats => RobotStatsComposer.Compose(Owned.Loadout, Content.Parts, Content.Spec.BaseStats);

        // 試合の後にもう一度開けば、勝って足された報酬も選べる。
        public LoadoutEditor OpenLoadout()
        {
            return new LoadoutEditor(Owned, Content.Parts, Content.Spec.BaseStats);
        }

        // 組み替えで決めた所持に替える。試合の途中に替えると、決着で足す報酬がどちらの所持に入るか決まらないので断る。
        public void Equip(OwnedParts owned)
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
            Owned = owned;
        }

        // playerRobotId は見た目と名前を引く robots.json の id で、能力はその機体の組でなく Owned の組から作る。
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
            var game = new Game(Content, playerRobotId, round.RobotId, round.StageId, PlayerStats);
            _playing = round;
            return game;
        }

        // winner は Game.Ended の値で、引き分けなら null。手元の機体 (Game.FirstId) の側が勝てば報酬を足して次の回へ進む。
        public TournamentResult Finish(Side? winner)
        {
            if (!IsPlaying)
            {
                throw new InvalidOperationException("no round is being played");
            }

            var won = winner.HasValue && winner.Value == Game.SideOf(Game.FirstId);
            var result = won ? Progress.Win(Owned) : Progress.Lose(Owned);
            Owned = result.Owned;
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
        public static Tournament ReadTournament(Source source, Content content, ICollection<string> problems)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }

            if (!source.Found)
            {
                problems.Add(Log.SourceMissing(source.Name));
                return FallbackTournament(content);
            }

            try
            {
                return TournamentJson.Parse(source.Text, source.Name, content);
            }
            catch (TuningJsonException e)
            {
                problems.Add(Log.SourceRejected(e.Message));
                return FallbackTournament(content);
            }
        }

        // 読めなければ problems に理由を残し、FallbackOwned を使う。
        public static OwnedParts ReadStarter(Source source, Content content, ICollection<string> problems)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }

            if (!source.Found)
            {
                problems.Add(Log.SourceMissing(source.Name));
                return FallbackOwned(content);
            }

            try
            {
                return OwnedPartsJson.ParseStarter(source.Text, source.Name, content.Parts);
            }
            catch (TuningJsonException e)
            {
                problems.Add(Log.SourceRejected(e.Message));
                return FallbackOwned(content);
            }
        }

        // 既定の並びがゲームの JSON の機体やステージに合わなければ、2 番目 (1 機しか無ければ 1 番目) の機体と 1 番目のステージの 1 回だけにする。
        // ゲームが JSON を差し替えても、勝ち抜き戦の JSON が読めないだけで遊べなくならないようにするため。
        public static Tournament FallbackTournament(Content content)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            foreach (var round in Tournament.Default.Rounds)
            {
                if (Tournament.ProblemOf(round, content, out _) != null)
                {
                    var robots = content.Robots.Robots;
                    return new Tournament(new[] { new TournamentRound(robots[Math.Min(1, robots.Count - 1)].Id, content.Stages[0].Id) });
                }
            }

            return Tournament.Default;
        }

        // 既定の所持がゲームのパーツの一覧で組めなければ、1 番目の機体の組のパーツだけを持たせる。機体の組は Content が組めると確かめてある。
        public static OwnedParts FallbackOwned(Content content)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            if (Fits(OwnedParts.Starter, content))
            {
                return OwnedParts.Starter;
            }

            var loadout = content.Robots.Robots[0].Loadout;
            var ids = new List<string>();
            foreach (var slot in PartSlots.All)
            {
                var id = loadout.IdOf(slot);
                if (!ids.Contains(id))
                {
                    ids.Add(id);
                }
            }

            return new OwnedParts(ids, loadout);
        }

        private static bool Fits(OwnedParts owned, Content content)
        {
            foreach (var id in owned.PartIds)
            {
                if (!content.Parts.Contains(id))
                {
                    return false;
                }
            }

            try
            {
                RobotStatsComposer.Compose(owned.Loadout, content.Parts, content.Spec.BaseStats);
                return true;
            }
            catch (LoadoutException)
            {
                return false;
            }
        }

        // パーツの一覧に無い id を持つ所持は、書いたセーブが読み直せなくなるので、組めない組と一緒に断る。
        private void CheckFits(OwnedParts owned, string name)
        {
            if (!Fits(owned, Content))
            {
                throw new ArgumentException("the owned parts do not fit the part catalog or cannot be built", name);
            }
        }
    }
}
