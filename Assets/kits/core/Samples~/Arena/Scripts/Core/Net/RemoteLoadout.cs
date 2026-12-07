using System;
using System.Collections.Generic;
using GameKit.Core;

namespace GameKit.Samples.Arena.Core.Net
{
    // 相手から届いた組を自分の JSON で組み直す。知らない id は試合を始めずに断るので、断る理由を返す。
    public static class RemoteLoadout
    {
        // 組めれば null を返し、組めなければ NetReasons の理由を返す。detail はログに出す説明。
        public static string Check(Content content, string robotId, IReadOnlyList<EquippedItem> equipped, out RobotBuild build, out string detail)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            build = null;
            detail = string.Empty;
            if (string.IsNullOrEmpty(robotId) || !content.Robots.Contains(robotId))
            {
                detail = "no robot '" + (robotId ?? string.Empty) + "'";
                return NetReasons.UnknownRobot;
            }

            if (equipped == null)
            {
                detail = "no loadout";
                return NetReasons.UnknownPart;
            }

            var problem = content.Armory.ProblemOf(equipped, out _);
            if (problem != null)
            {
                detail = problem;
                return NetReasons.UnknownPart;
            }

            build = content.Build(equipped);
            return null;
        }
    }
}
