using System;

namespace GameKit.Core
{
    public readonly struct ScreenEffectWeights : IEquatable<ScreenEffectWeights>
    {
        public const int KindCount = 7;

        public static ScreenEffectWeights Zero => default;

        public float MotionBlur { get; }

        public float RadialBlur { get; }

        public float ChromaticAberration { get; }

        public float Vignette { get; }

        public float LensDistortion { get; }

        public float Flash { get; }

        public float DepthOfField { get; }

        public bool IsZero =>
            MotionBlur <= 0f && RadialBlur <= 0f && ChromaticAberration <= 0f && Vignette <= 0f
            && LensDistortion <= 0f && Flash <= 0f && DepthOfField <= 0f;

        public ScreenEffectWeights(
            float motionBlur,
            float radialBlur,
            float chromaticAberration,
            float vignette,
            float lensDistortion,
            float flash,
            float depthOfField)
        {
            MotionBlur = SpecGuard.Fraction(motionBlur, nameof(motionBlur));
            RadialBlur = SpecGuard.Fraction(radialBlur, nameof(radialBlur));
            ChromaticAberration = SpecGuard.Fraction(chromaticAberration, nameof(chromaticAberration));
            Vignette = SpecGuard.Fraction(vignette, nameof(vignette));
            LensDistortion = SpecGuard.Fraction(lensDistortion, nameof(lensDistortion));
            Flash = SpecGuard.Fraction(flash, nameof(flash));
            DepthOfField = SpecGuard.Fraction(depthOfField, nameof(depthOfField));
        }

        public static int IndexOf(ScreenEffectKind kind)
        {
            var index = (int)kind;
            if (index < 0 || index >= KindCount)
            {
                throw new ArgumentOutOfRangeException(nameof(kind), kind, "kind must be one of the ScreenEffectKind values");
            }

            return index;
        }

        public float Of(ScreenEffectKind kind)
        {
            switch (kind)
            {
                case ScreenEffectKind.MotionBlur:
                    return MotionBlur;
                case ScreenEffectKind.RadialBlur:
                    return RadialBlur;
                case ScreenEffectKind.ChromaticAberration:
                    return ChromaticAberration;
                case ScreenEffectKind.Vignette:
                    return Vignette;
                case ScreenEffectKind.LensDistortion:
                    return LensDistortion;
                case ScreenEffectKind.Flash:
                    return Flash;
                case ScreenEffectKind.DepthOfField:
                    return DepthOfField;
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), kind, "kind must be one of the ScreenEffectKind values");
            }
        }

        public bool Equals(ScreenEffectWeights other)
        {
            return MotionBlur.Equals(other.MotionBlur)
                && RadialBlur.Equals(other.RadialBlur)
                && ChromaticAberration.Equals(other.ChromaticAberration)
                && Vignette.Equals(other.Vignette)
                && LensDistortion.Equals(other.LensDistortion)
                && Flash.Equals(other.Flash)
                && DepthOfField.Equals(other.DepthOfField);
        }

        public override bool Equals(object obj)
        {
            return obj is ScreenEffectWeights other && Equals(other);
        }

        public static bool operator ==(ScreenEffectWeights left, ScreenEffectWeights right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(ScreenEffectWeights left, ScreenEffectWeights right)
        {
            return !left.Equals(right);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                var hash = MotionBlur.GetHashCode();
                hash = (hash * 397) ^ RadialBlur.GetHashCode();
                hash = (hash * 397) ^ ChromaticAberration.GetHashCode();
                hash = (hash * 397) ^ Vignette.GetHashCode();
                hash = (hash * 397) ^ LensDistortion.GetHashCode();
                hash = (hash * 397) ^ Flash.GetHashCode();
                return (hash * 397) ^ DepthOfField.GetHashCode();
            }
        }
    }
}
