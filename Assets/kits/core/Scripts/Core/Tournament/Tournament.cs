using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace GameKit.Core
{
    // 順に戦う回の並び。どこまで進んだかは持たず TournamentProgress が持つのは、同じ並びを複数のセーブスロットで遊べるようにするため。
    public sealed class Tournament
    {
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

        // 各回の id が lookup の一覧にあるかを確かめ、無ければどの回かを付けた ArgumentException で断る。
        // 試合を始める直前でなく読んだ時点で断り、勝ち進んだ先で止まるのを避けるため。
        public void Check(TournamentLookup lookup)
        {
            if (lookup == null)
            {
                throw new ArgumentNullException(nameof(lookup));
            }

            for (var i = 0; i < Rounds.Count; i++)
            {
                var problem = ProblemOf(Rounds[i], lookup, out var item);
                if (problem != null)
                {
                    throw new ArgumentException("round " + i + " (" + item + "): " + problem, nameof(lookup));
                }
            }
        }

        // item には、合わない id を持つ回の項目のパス (opponentIds[1] など) を返す。
        internal static string ProblemOf(TournamentRound round, TournamentLookup lookup, out string item)
        {
            for (var i = 0; i < round.OpponentIds.Count; i++)
            {
                if (!lookup.HasOpponent(round.OpponentIds[i]))
                {
                    item = TournamentJson.OpponentIdsItem + "[" + i + "]";
                    return "no opponent with id '" + round.OpponentIds[i] + "'";
                }
            }

            for (var i = 0; i < round.AllyIds.Count; i++)
            {
                if (!lookup.HasAlly(round.AllyIds[i]))
                {
                    item = TournamentJson.AllyIdsItem + "[" + i + "]";
                    return "no ally with id '" + round.AllyIds[i] + "'";
                }
            }

            if (!lookup.HasStage(round.StageId))
            {
                item = TournamentJson.StageIdItem;
                return "no stage with id '" + round.StageId + "'";
            }

            if (round.HasReward && !lookup.HasItem(round.RewardItemId))
            {
                item = TournamentJson.RewardItemIdItem;
                return "no item with id '" + round.RewardItemId + "'";
            }

            item = null;
            return null;
        }
    }
}
