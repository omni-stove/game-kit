using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Arena.Core
{
    // 順に戦う回の並び。どこまで進んだかは持たず TournamentProgress が持つのは、同じ並びを複数のセーブスロットで遊べるようにするため。
    public sealed class Tournament
    {
        public static readonly Tournament Default = new Tournament(new[]
        {
            new TournamentRound(RobotCatalog.BastionId, StageSpec.OpenId, PartCatalog.GlideLegsId),
            new TournamentRound(RobotCatalog.SwiftId, StageSpec.PillarsId),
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

        // item には、合わない id を持つ回の項目名を返す。
        internal static string ProblemOf(TournamentRound round, Content content, out string item)
        {
            if (!content.Robots.Contains(round.RobotId))
            {
                item = TournamentJson.RobotIdItem;
                return "no robot with id '" + round.RobotId + "'";
            }

            if (!content.HasStage(round.StageId))
            {
                item = TournamentJson.StageIdItem;
                return "no stage with id '" + round.StageId + "'";
            }

            if (round.HasReward && !content.Parts.Contains(round.RewardPartId))
            {
                item = TournamentJson.RewardPartIdItem;
                return "no part with id '" + round.RewardPartId + "'";
            }

            item = null;
            return null;
        }
    }
}
