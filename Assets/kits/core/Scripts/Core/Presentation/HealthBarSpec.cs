using System;

namespace GameKit.Core
{
    // 体の上に浮かべる仮の体力バーの寸法。長さは世界の単位で書き、Gap は体の高さの上に空ける隙間。
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class HealthBarSpec
    {
        public const float DefaultWidth = 1f;
        public const float DefaultHeight = 0.12f;
        public const float DefaultDepth = 0.15f;
        public const float DefaultGap = 0.35f;

        // 向けないのを既定にするのは、バーの回転を自分で決めているキットの見え方を変えないため。
        public const CameraFacing DefaultFacing = CameraFacing.None;

        public HealthBarSpec(
            float width = DefaultWidth,
            float height = DefaultHeight,
            float depth = DefaultDepth,
            float gap = DefaultGap,
            CameraFacing facing = DefaultFacing)
        {
            Width = SpecGuard.PositiveFinite(width, nameof(width));
            Height = SpecGuard.PositiveFinite(height, nameof(height));
            Depth = SpecGuard.PositiveFinite(depth, nameof(depth));
            Gap = SpecGuard.NonNegativeFinite(gap, nameof(gap));
            if (!Enum.IsDefined(typeof(CameraFacing), facing))
            {
                throw new ArgumentOutOfRangeException(nameof(facing), facing, "unknown camera facing");
            }

            Facing = facing;
        }

        public static HealthBarSpec Default { get; } = new HealthBarSpec();

        public float Width { get; }

        public float Height { get; }

        public float Depth { get; }

        public float Gap { get; }

        public CameraFacing Facing { get; }

        public static float Fraction(int current, int max)
        {
            return max > 0 ? Fraction((float)current / max) : 0f;
        }

        public static float Fraction(float fraction)
        {
            return float.IsNaN(fraction) ? 0f : Math.Min(Math.Max(fraction, 0f), 1f);
        }
    }
}
