namespace GameKit.Core
{
    public sealed class HumanLookSpec
    {
        public const float DefaultMaxYawDegrees = 70f;
        public const float DefaultMaxPitchUpDegrees = 40f;
        public const float DefaultMaxPitchDownDegrees = 35f;
        public const float DefaultGiveUpYawDegrees = 110f;
        public const float DefaultRegainMarginDegrees = 10f;
        public const float DefaultSharpness = 8f;
        public const float DefaultBlendSeconds = 0.3f;
        public const float DefaultTorsoShare = 0.2f;
        public const float DefaultNeckShare = 0.3f;
        public const float DefaultMaxCameraDistance = 30f;

        public static HumanLookSpec Default { get; } = new HumanLookSpec();

        public HumanLookSpec(
            float maxYawDegrees = DefaultMaxYawDegrees,
            float maxPitchUpDegrees = DefaultMaxPitchUpDegrees,
            float maxPitchDownDegrees = DefaultMaxPitchDownDegrees,
            float giveUpYawDegrees = DefaultGiveUpYawDegrees,
            float regainMarginDegrees = DefaultRegainMarginDegrees,
            float sharpness = DefaultSharpness,
            float blendSeconds = DefaultBlendSeconds,
            float torsoShare = DefaultTorsoShare,
            float neckShare = DefaultNeckShare,
            float maxCameraDistance = DefaultMaxCameraDistance)
        {
            MaxYawDegrees = SpecGuard.Angle(maxYawDegrees, nameof(maxYawDegrees));
            MaxPitchUpDegrees = SpecGuard.Angle(maxPitchUpDegrees, nameof(maxPitchUpDegrees));
            MaxPitchDownDegrees = SpecGuard.Angle(maxPitchDownDegrees, nameof(maxPitchDownDegrees));
            GiveUpYawDegrees = SpecGuard.NonNegativeFinite(giveUpYawDegrees, nameof(giveUpYawDegrees));
            RegainMarginDegrees = SpecGuard.NonNegativeFinite(regainMarginDegrees, nameof(regainMarginDegrees));
            Sharpness = SpecGuard.PositiveFinite(sharpness, nameof(sharpness));
            BlendSeconds = SpecGuard.NonNegativeFinite(blendSeconds, nameof(blendSeconds));
            TorsoShare = SpecGuard.Fraction(torsoShare, nameof(torsoShare));
            NeckShare = SpecGuard.Fraction(neckShare, nameof(neckShare));
            SpecGuard.Fraction(torsoShare + neckShare, nameof(neckShare));
            MaxCameraDistance = SpecGuard.NonNegativeFinite(maxCameraDistance, nameof(maxCameraDistance));
        }

        public float MaxYawDegrees { get; }

        public float MaxPitchUpDegrees { get; }

        public float MaxPitchDownDegrees { get; }

        public float GiveUpYawDegrees { get; }

        public float RegainMarginDegrees { get; }

        public float Sharpness { get; }

        public float BlendSeconds { get; }

        public float TorsoShare { get; }

        public float NeckShare { get; }

        public float MaxCameraDistance { get; }

        // 0 は距離で切らない。
        public bool SolvesAt(float cameraDistance)
        {
            return !(MaxCameraDistance > 0f) || cameraDistance <= MaxCameraDistance;
        }
    }
}
