using System;

namespace Shooter.Core
{
    // 骨の位置を知らない計算なので、手の置き場は 3 つの点への重みで返し、位置は受け取る側が重みで混ぜる。
    // 中断で区間の途中から戻るときは始点が 3 点のどれでもなくなるので、区間の始点と終点だけでは表せない。
    public readonly struct ReloadHandWeights
    {
        public static readonly ReloadHandWeights Support = new ReloadHandWeights(1f, 0f, 0f);

        public ReloadHandWeights(float support, float magazine, float hip)
        {
            SupportWeight = support;
            MagazineWeight = magazine;
            HipWeight = hip;
        }

        public float SupportWeight { get; }

        public float MagazineWeight { get; }

        public float HipWeight { get; }

        public float Of(ReloadHandPoint point)
        {
            switch (point)
            {
                case ReloadHandPoint.Support: return SupportWeight;
                case ReloadHandPoint.Magazine: return MagazineWeight;
                case ReloadHandPoint.Hip: return HipWeight;
                default: throw new ArgumentOutOfRangeException(nameof(point), point, "unknown reload hand point");
            }
        }

        public static ReloadHandWeights At(ReloadHandPoint point)
        {
            switch (point)
            {
                case ReloadHandPoint.Support: return new ReloadHandWeights(1f, 0f, 0f);
                case ReloadHandPoint.Magazine: return new ReloadHandWeights(0f, 1f, 0f);
                case ReloadHandPoint.Hip: return new ReloadHandWeights(0f, 0f, 1f);
                default: throw new ArgumentOutOfRangeException(nameof(point), point, "unknown reload hand point");
            }
        }

        public static ReloadHandWeights Between(ReloadHandPoint from, ReloadHandPoint to, float blend)
        {
            return Lerp(At(from), At(to), blend);
        }

        public static ReloadHandWeights Lerp(ReloadHandWeights from, ReloadHandWeights to, float t)
        {
            return new ReloadHandWeights(
                from.SupportWeight + ((to.SupportWeight - from.SupportWeight) * t),
                from.MagazineWeight + ((to.MagazineWeight - from.MagazineWeight) * t),
                from.HipWeight + ((to.HipWeight - from.HipWeight) * t));
        }

        public static float Distance(ReloadHandWeights a, ReloadHandWeights b)
        {
            return Math.Abs(a.SupportWeight - b.SupportWeight) + Math.Abs(a.MagazineWeight - b.MagazineWeight) + Math.Abs(a.HipWeight - b.HipWeight);
        }
    }
}
