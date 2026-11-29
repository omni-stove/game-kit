using System;
using GameKit.Core;

namespace Shooter.Core
{
    public static class KillStatLog
    {
        public static string Configured(KillStatSpec spec)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            return AchievementLog.LogTag + " kill stats melee=" + string.Join(",", spec.MeleeWeaponIds);
        }
    }
}
