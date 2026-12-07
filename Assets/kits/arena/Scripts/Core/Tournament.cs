using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using GameKit.Core;

namespace Arena.Core
{
    // 順に戦う回の並び。どこまで進んだかは持たず TournamentProgress が持つのは、同じ並びを複数のセーブスロットで遊べるようにするため。
    public sealed class Tournament
    {
        // 定数配列を直接渡すと CA1861 になるので、欄に置く。Default より前に置くのは、静的な欄が書いた順に作られるため。
        private static readonly string[] _twoOnTwoOpponents = { RobotCatalog.BastionId, RobotCatalog.SwiftId };

        private static readonly string[] _twoOnTwoAllies = { RobotCatalog.SwiftId };

        public static readonly Tournament Default = new Tournament(new[]
        {
            new TournamentRound(RobotCatalog.BastionId, StageSpec.OpenId, PartCatalog.GlideLegsId),
            new TournamentRound(RobotCatalog.SwiftId, StageSpec.PillarsId),
            new TournamentRound(_twoOnTwoOpponents, StageSpec.CrossfireId, allies: _twoOnTwoAllies),
        });

        public Tournament(IEnumerable<TournamentRound> rounds)
        {
            if (rounds == null)
            {
                throw new ArgumentNullException(nameof(rounds));
            }

            var list = new List<TournamentRound>();
            foreach (var round in rounds)
            {
                if (round == null)
                {
                    throw new ArgumentException("rounds must not contain null", nameof(rounds));
                }

                list.Add(round);
            }

            // 回の無い勝ち抜き戦は始めた時点で優勝になり、報酬も試合も無いまま終わるので断る。
            if (list.Count == 0)
            {
                throw new ArgumentException("a tournament needs at least one round", nameof(rounds));
            }

            Rounds = new ReadOnlyCollection<TournamentRound>(list);
        }

        public IReadOnlyList<TournamentRound> Rounds { get; }

        // 各回の id が content の機体・ステージ・パーツにあるかを確かめ、無ければどの回かを付けた ArgumentException で断る。
        // 試合を始める直前でなく読んだ時点で断り、勝ち進んだ先で止まるのを避けるため。
        public void Check(Content content)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            for (var i = 0; i < Rounds.Count; i++)
            {
                var problem = ProblemOf(Rounds[i], content, out _);
                if (problem != null)
                {
                    throw new ArgumentException("round " + i + ": " + problem, nameof(content));
                }
            }
        }

        // item には、合わない id を持つ回の項目名 (一覧の要素なら添字付き) を返す。
        internal static string ProblemOf(TournamentRound round, Content content, out string item)
        {
            for (var i = 0; i < round.Opponents.Count; i++)
            {
                if (!content.Robots.Contains(round.Opponents[i]))
                {
                    item = round.IsSingleOpponent ? TournamentJson.RobotIdItem : ElementOf(TournamentJson.OpponentsItem, i);
                    return "no robot with id '" + round.Opponents[i] + "'";
                }
            }

            for (var i = 0; i < round.Allies.Count; i++)
            {
                if (!content.Robots.Contains(round.Allies[i]))
                {
                    item = ElementOf(TournamentJson.AlliesItem, i);
                    return "no robot with id '" + round.Allies[i] + "'";
                }
            }

            if (!content.HasStage(round.StageId))
            {
                item = TournamentJson.StageIdItem;
                return "no stage with id '" + round.StageId + "'";
            }

            // 出る位置が足りない回は、勝ち進んでその回を始めたときに止まるので、読んだ時点で断る。
            var stage = content.FindStage(round.StageId);
            var problem = SpawnProblem(stage, TournamentRound.PlayerTeam, round.PlayerTeamSize)
                ?? SpawnProblem(stage, TournamentRound.OpponentTeam, round.Opponents.Count);
            if (problem != null)
            {
                item = TournamentJson.StageIdItem;
                return problem;
            }

            if (round.HasReward && !content.Parts.Contains(round.RewardPartId))
            {
                item = TournamentJson.RewardPartIdItem;
                return "no part with id '" + round.RewardPartId + "'";
            }

            item = null;
            return null;
        }

        private static string SpawnProblem(StageSpec stage, Team team, int needed)
        {
            var count = stage.CountSpawns(team);
            return count >= needed
                ? null
                : "stage '" + stage.Id + "' has " + count.ToString(CultureInfo.InvariantCulture) + " spawns for " + team + ", but the round puts "
                    + needed.ToString(CultureInfo.InvariantCulture) + " robots there";
        }

        private static string ElementOf(string item, int index)
        {
            return item + "[" + index.ToString(CultureInfo.InvariantCulture) + "]";
        }
    }
}
