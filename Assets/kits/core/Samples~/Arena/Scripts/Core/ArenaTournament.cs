using System;
using System.Collections.Generic;
using System.Globalization;
using GameKit.Core;

namespace GameKit.Samples.Arena.Core
{
    // core の勝ち抜き戦 (Tournament) を arena の機体・ステージ・パーツの一覧に合わせる部分。
    // 回の相手と味方は robots.json の id、ステージは stages.json の id、報酬は parts.json の品の id で書く。手元の機体と味方は Alpha、相手は Bravo に入る。
    public static class ArenaTournament
    {
        public const Team PlayerTeam = Team.Alpha;
        public const Team OpponentTeam = Team.Bravo;

        // 定数配列を直接渡すと CA1861 になるので、欄に置く。Default より前に置くのは、静的な欄が書いた順に作られるため。
        private static readonly string[] _bastion = { RobotCatalog.BastionId };

        private static readonly string[] _swift = { RobotCatalog.SwiftId };

        private static readonly string[] _twoOnTwoOpponents = { RobotCatalog.BastionId, RobotCatalog.SwiftId };

        public static readonly Tournament Default = new Tournament(new[]
        {
            new TournamentRound(_bastion, null, StageSpec.OpenId, Armory.GlideLegsId),
            new TournamentRound(_swift, null, StageSpec.PillarsId),
            new TournamentRound(_twoOnTwoOpponents, _swift, StageSpec.CrossfireId),
        });

        // 相手と味方は robots.json、ステージは stages.json、報酬は parts.json の id で引く。
        public static TournamentLookup LookupOf(Content content)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            return new TournamentLookup(
                id => content.Robots.Contains(id),
                id => content.Robots.Contains(id),
                id => content.HasStage(id),
                id => content.Armory.Contains(id));
        }

        // id は core の Tournament.Check で照らし、そのあと各回のステージに出る位置が足りるかを確かめる。
        // 出る位置が足りない回は、勝ち進んでその回を始めたときに止まるので、遊び始める前に断る。
        public static void Check(Tournament tournament, Content content)
        {
            if (tournament == null)
            {
                throw new ArgumentNullException(nameof(tournament));
            }

            tournament.Check(LookupOf(content));
            for (var i = 0; i < tournament.Rounds.Count; i++)
            {
                var problem = SpawnProblemOf(tournament.Rounds[i], content);
                if (problem != null)
                {
                    throw new ArgumentException("round " + i.ToString(CultureInfo.InvariantCulture) + ": " + problem, nameof(tournament));
                }
            }
        }

        // tournament.json の項目名で、合わない id を持つ回の項目 (一覧の要素なら添字付き) を item に返す。
        // singleOpponent は相手を robotId 1 つで書いた回で、合わない相手を robotId の項目で示す。
        public static string ProblemOf(TournamentRound round, Content content, bool singleOpponent, out string item)
        {
            if (round == null)
            {
                throw new ArgumentNullException(nameof(round));
            }

            var lookup = LookupOf(content);
            for (var i = 0; i < round.OpponentIds.Count; i++)
            {
                if (!lookup.HasOpponent(round.OpponentIds[i]))
                {
                    item = singleOpponent ? ArenaTournamentJson.RobotIdItem : ElementOf(ArenaTournamentJson.OpponentsItem, i);
                    return "no robot with id '" + round.OpponentIds[i] + "'";
                }
            }

            for (var i = 0; i < round.AllyIds.Count; i++)
            {
                if (!lookup.HasAlly(round.AllyIds[i]))
                {
                    item = ElementOf(ArenaTournamentJson.AlliesItem, i);
                    return "no robot with id '" + round.AllyIds[i] + "'";
                }
            }

            if (!lookup.HasStage(round.StageId))
            {
                item = ArenaTournamentJson.StageIdItem;
                return "no stage with id '" + round.StageId + "'";
            }

            var spawns = SpawnProblemOf(round, content);
            if (spawns != null)
            {
                item = ArenaTournamentJson.StageIdItem;
                return spawns;
            }

            if (round.HasReward && !lookup.HasItem(round.RewardItemId))
            {
                item = ArenaTournamentJson.RewardPartIdItem;
                return "no part with id '" + round.RewardItemId + "'";
            }

            item = null;
            return null;
        }

        // 手元の機体を含めた、Alpha の機体の数。
        public static int PlayerTeamSize(TournamentRound round)
        {
            if (round == null)
            {
                throw new ArgumentNullException(nameof(round));
            }

            return round.AllyIds.Count + 1;
        }

        // 手元の機体を 1 番目に、味方、相手の順に並べた参加の一覧。手元の機体は playerBuild の組で、ほかは robots.json の組で出す。
        public static IReadOnlyList<Entrant> EntrantsOf(TournamentRound round, string playerRobotId, RobotBuild playerBuild)
        {
            var entrants = new List<Entrant>(PlayerTeamSize(round) + round.OpponentIds.Count) { new Entrant(playerRobotId, PlayerTeam, playerBuild) };
            foreach (var ally in round.AllyIds)
            {
                entrants.Add(new Entrant(ally, PlayerTeam));
            }

            foreach (var opponent in round.OpponentIds)
            {
                entrants.Add(new Entrant(opponent, OpponentTeam));
            }

            return entrants;
        }

        // ステージが content に無い回は id の検査で断るので、ここでは出る位置の数だけを見る。
        private static string SpawnProblemOf(TournamentRound round, Content content)
        {
            if (!content.HasStage(round.StageId))
            {
                return null;
            }

            var stage = content.FindStage(round.StageId);
            return SpawnProblem(stage, PlayerTeam, PlayerTeamSize(round)) ?? SpawnProblem(stage, OpponentTeam, round.OpponentIds.Count);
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
