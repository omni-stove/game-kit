namespace GameKit.Core
{
    public sealed class HumanRecoilSpec
    {
        public const float DefaultSharpness = 14f;
        public const float DefaultMaxDegrees = 25f;
        public const float DefaultMaxCameraDistance = 30f;

        public static HumanRecoilSpec Default { get; } = new HumanRecoilSpec();

        public HumanRecoilSpec(
            float sharpness = DefaultSharpness,
            float maxDegrees = DefaultMaxDegrees,
            float maxCameraDistance = DefaultMaxCameraDistance)
        {
            Sharpness = SpecGuard.PositiveFinite(sharpness, nameof(sharpness));
            MaxDegrees = SpecGuard.Angle(maxDegrees, nameof(maxDegrees));
            MaxCameraDistance = SpecGuard.NonNegativeFinite(maxCameraDistance, nameof(maxCameraDistance));
        }

        public float Sharpness { get; }

        public float MaxDegrees { get; }

        public float MaxCameraDistance { get; }

        // 0 は距離で切らない。
        public bool SolvesAt(float cameraDistance)
        {
            return !(MaxCameraDistance > 0f) || cameraDistance <= MaxCameraDistance;
        }
    }
}
