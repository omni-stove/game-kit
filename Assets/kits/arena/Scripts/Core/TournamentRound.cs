using System;
using GameKit.Core;

namespace Arena.Core
{
    // 勝ち抜き戦の 1 回。相手・ステージ・報酬を id だけで持ち、一覧と照らすのは読み込み (TournamentJson) と Tournament.Check に任せる。
    public sealed class TournamentRound
    {
        // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
        public TournamentRound(string robotId, string stageId, string rewardPartId = null)
        {
            RobotId = SpecGuard.ReferenceId(robotId);
            if (RobotId.Length == 0)
            {
                throw new ArgumentException("robotId must not be empty", nameof(robotId));
            }

            StageId = SpecGuard.ReferenceId(stageId);
            if (StageId.Length == 0)
            {
                throw new ArgumentException("stageId must not be empty", nameof(stageId));
            }

            RewardPartId = SpecGuard.ReferenceId(rewardPartId);
        }

        public string RobotId { get; }

        public string StageId { get; }

        // 報酬の無い回は空。
        public string RewardPartId { get; }

        public bool HasReward => RewardPartId.Length > 0;
    }
}
