using System;

namespace GameKit.Core
{
    public readonly struct TimeOfDayLight : IEquatable<TimeOfDayLight>
    {
        public const float MaxPitchDegrees = 90f;

        public const float FullTurnDegrees = 360f;

        public TimeOfDayLight(PaletteColor color, float intensity, float pitchDegrees, float yawDegrees)
        {
            Color = color;
            Intensity = SpecGuard.NonNegativeFinite(intensity, nameof(intensity));
            if (!(pitchDegrees >= -MaxPitchDegrees && pitchDegrees <= MaxPitchDegrees))
            {
                throw new ArgumentOutOfRangeException(nameof(pitchDegrees), pitchDegrees, nameof(pitchDegrees) + " must be between -90 and 90");
            }

            PitchDegrees = pitchDegrees;
            if (float.IsNaN(yawDegrees) || float.IsInfinity(yawDegrees))
            {
                throw new ArgumentOutOfRangeException(nameof(yawDegrees), yawDegrees, nameof(yawDegrees) + " must be a finite number");
            }

            YawDegrees = Turn(yawDegrees);
        }

        public PaletteColor Color { get; }

        public float Intensity { get; }

        // 下向きが正。0 で水平、90 で真下を照らす。
        public float PitchDegrees { get; }

        // 0 以上 360 未満に直して持つ。
        public float YawDegrees { get; }

        // 水平の向きを値のまま補間すると 350 度から 10 度へ逆回りに一周するので、近い回りで補間する。
        public static TimeOfDayLight Lerp(TimeOfDayLight from, TimeOfDayLight to, float t)
        {
            var k = t < 0f ? 0f : t > 1f ? 1f : t;
            var yawStep = Turn(to.YawDegrees - from.YawDegrees + (FullTurnDegrees / 2f)) - (FullTurnDegrees / 2f);
            return new TimeOfDayLight(
                new PaletteColor(Mix(from.Color.R, to.Color.R, k), Mix(from.Color.G, to.Color.G, k), Mix(from.Color.B, to.Color.B, k)),
                Mix(from.Intensity, to.Intensity, k),
                Mix(from.PitchDegrees, to.PitchDegrees, k),
                from.YawDegrees + (yawStep * k));
        }

        public static bool operator ==(TimeOfDayLight left, TimeOfDayLight right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(TimeOfDayLight left, TimeOfDayLight right)
        {
            return !left.Equals(right);
        }

        public bool Equals(TimeOfDayLight other)
        {
            return Color.Equals(other.Color)
                && Intensity.Equals(other.Intensity)
                && PitchDegrees.Equals(other.PitchDegrees)
                && YawDegrees.Equals(other.YawDegrees);
        }

        public override bool Equals(object obj)
        {
            return obj is TimeOfDayLight other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(Color, Intensity, PitchDegrees, YawDegrees);
        }

        private static float Turn(float degrees)
        {
            var turned = degrees % FullTurnDegrees;
            if (turned < 0f)
            {
                turned += FullTurnDegrees;
            }

            // 負のごく小さい値に 360 を足すと丸めで 360 ちょうどになる。
            return turned >= FullTurnDegrees ? 0f : turned;
        }

        // 丸めで両端をわずかに越えると PaletteColor や向きの検査が断るので、両端の間に収める。
        private static float Mix(float from, float to, float t)
        {
            return Clamp(from + ((to - from) * t), Math.Min(from, to), Math.Max(from, to));
        }

        private static float Clamp(float value, float min, float max)
        {
            return value < min ? min : value > max ? max : value;
        }
    }
}
