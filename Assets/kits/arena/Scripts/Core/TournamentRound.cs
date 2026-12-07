using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using GameKit.Core;

namespace Arena.Core
{
    // 勝ち抜き戦の 1 回。相手・味方・ステージ・報酬を id だけで持ち、一覧と照らすのは読み込み (TournamentJson) と Tournament.Check に任せる。
    // 手元の機体と味方は Alpha、相手は Bravo に入る。
    public sealed class TournamentRound
    {
        public const Team PlayerTeam = Team.Alpha;
        public const Team OpponentTeam = Team.Bravo;

        // 相手 1 機の回。
        // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
        public TournamentRound(string robotId, string stageId, string rewardPartId = null, IEnumerable<string> allies = null)
            : this(new[] { CheckRobotId(robotId) }, stageId, rewardPartId, allies)
        {
            IsSingleOpponent = true;
        }

        // allies は手元の機体と組む AI の機体。無ければ手元の機体だけで戦う。
        public TournamentRound(IEnumerable<string> opponents, string stageId, string rewardPartId = null, IEnumerable<string> allies = null)
        {
            Opponents = IdsOf(opponents, nameof(opponents));
            if (Opponents.Count == 0)
            {
                throw new ArgumentException("a round needs at least one opponent", nameof(opponents));
            }

            Allies = allies == null ? Array.Empty<string>() : IdsOf(allies, nameof(allies));

            StageId = SpecGuard.ReferenceId(stageId);
            if (StageId.Length == 0)
            {
                throw new ArgumentException("stageId must not be empty", nameof(stageId));
            }

            RewardPartId = SpecGuard.ReferenceId(rewardPartId);
        }

        // 相手の機体の robots.json の id。並びは出る位置を割り当てる順。
        public IReadOnlyList<string> Opponents { get; }

        // 手元の機体と組む AI の機体の robots.json の id。
        public IReadOnlyList<string> Allies { get; }

        public string StageId { get; }

        // 報酬の無い回は空。
        public string RewardPartId { get; }

        public bool HasReward => RewardPartId.Length > 0;

        // 相手を robotId 1 つで書いた回。合わない id を示す項目名を、書いた形 (robotId か opponents) に合わせるため。
        internal bool IsSingleOpponent { get; }

        // 手元の機体を含めた、Alpha の機体の数。
        public int PlayerTeamSize => Allies.Count + 1;

        // 手元の機体を 1 番目に、味方、相手の順に並べた参加の一覧。手元の機体の能力は playerStats で、ほかは robots.json の組で出す。
        public IReadOnlyList<Entrant> EntrantsWith(string playerRobotId, RobotStats playerStats)
        {
            var entrants = new List<Entrant>(PlayerTeamSize + Opponents.Count) { new Entrant(playerRobotId, PlayerTeam, playerStats) };
            foreach (var ally in Allies)
            {
                entrants.Add(new Entrant(ally, PlayerTeam));
            }

            foreach (var opponent in Opponents)
            {
                entrants.Add(new Entrant(opponent, OpponentTeam));
            }

            return entrants;
        }

        private static string CheckRobotId(string robotId)
        {
            var id = SpecGuard.ReferenceId(robotId);
            if (id.Length == 0)
            {
                throw new ArgumentException("robotId must not be empty", nameof(robotId));
            }

            return id;
        }

        private static ReadOnlyCollection<string> IdsOf(IEnumerable<string> ids, string name)
        {
            if (ids == null)
            {
                throw new ArgumentNullException(name);
            }

            var list = new List<string>();
            foreach (var id in ids)
            {
                var trimmed = SpecGuard.ReferenceId(id);
                if (trimmed.Length == 0)
                {
                    throw new ArgumentException(name + " must not hold an empty id", name);
                }

                list.Add(trimmed);
            }

            return new ReadOnlyCollection<string>(list);
        }
    }
}
