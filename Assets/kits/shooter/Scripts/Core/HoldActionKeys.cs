using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Shooter.Core
{
    // GameKit.Core の AccessibilitySettings が操作ごとの押し方を引くキー。
    // ダッシュ・しゃがみ・ADS をここに入れないのは、機器ごとに分けて ShooterControlSettings (HoldAction) が持っており、2 か所で持つと食い違うため。
    public static class HoldActionKeys
    {
        public const string Lean = "lean";

        public static IReadOnlyList<string> All { get; } = Array.AsReadOnly(new[] { Lean });

        // 既定を AccessibilitySettings.DefaultHoldMode にしないのは、保存の無い操作は部品に付いた押し方のまま動かすため。
        public static HoldMode ModeOf(ControlSettings settings, string action, HoldMode fallback)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            return settings.Accessibility.HoldModeOf(action, fallback);
        }
    }
}
