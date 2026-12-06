using System;
using GameKit.Core;

namespace Shmup.Core
{
    // 自機の 1 回のショット。count 発を、真上を中心に spread 度へ扇に広げ、横に gap ずつずらして並べる。
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class ShotSpec
    {
        public const float Up = 90f;

        public ShotSpec(int count, float spread, float gap, float speed, int damage, float interval, float radius, string visualId)
        {
            Count = SpecGuard.AtLeast(count, 1, nameof(count));
            Spread = SpecGuard.NonNegativeFinite(spread, nameof(spread));
            if (Spread > 180f)
            {
                throw new ArgumentOutOfRangeException(nameof(spread), spread, "spread must be at most 180");
            }

            Gap = SpecGuard.NonNegativeFinite(gap, nameof(gap));
            Speed = SpecGuard.PositiveFinite(speed, nameof(speed));
            Damage = SpecGuard.AtLeast(damage, 1, nameof(damage));

            // 0 秒の間隔は毎刻み撃つことになり、刻みの長さで弾の数が変わるので断る。
            Interval = SpecGuard.PositiveFinite(interval, nameof(interval));
            Radius = SpecGuard.NonNegativeFinite(radius, nameof(radius));
            VisualId = SpecGuard.ReferenceId(visualId);
        }

        public static ShotSpec DefaultWide { get; } = new ShotSpec(3, 24f, 0f, 600f, 1, 0.1f, 4f, "shot.wide");

        public static ShotSpec DefaultFocused { get; } = new ShotSpec(2, 0f, 12f, 720f, 2, 0.1f, 4f, "shot.focused");

        public int Count { get; }

        public float Spread { get; }

        public float Gap { get; }

        public float Speed { get; }

        public int Damage { get; }

        public float Interval { get; }

        public float Radius { get; }

        public string VisualId { get; }

        public float HeadingOf(int index)
        {
            return Count == 1 ? Up : Up - (Spread / 2f) + (index * Spread / (Count - 1));
        }

        public float OffsetOf(int index)
        {
            return (index - ((Count - 1) / 2f)) * Gap;
        }
    }
}
