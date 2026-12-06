using System;

namespace Arena.Core.Net
{
    // 相手から届いた組を自分の JSON で組み直す。知らない id は試合を始めずに断るので、断る理由を返す。
    public static class RemoteLoadout
    {
        // 組めれば null を返し、組めなければ NetReasons の理由を返す。detail はログに出す説明。
        public static string Check(Content content, string robotId, Loadout loadout, out RobotStats stats, out string detail)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            stats = null;
            detail = string.Empty;
            if (string.IsNullOrEmpty(robotId) || !content.Robots.Contains(robotId))
            {
                detail = "no robot '" + (robotId ?? string.Empty) + "'";
                return NetReasons.UnknownRobot;
            }

            if (loadout == null)
            {
                detail = "no loadout";
                return NetReasons.UnknownPart;
            }

            try
            {
                stats = RobotStatsComposer.Compose(loadout, content.Parts, content.Spec.BaseStats);
                return null;
            }
            catch (LoadoutException e)
            {
                detail = e.Message;
                return NetReasons.UnknownPart;
            }
        }
    }
}
