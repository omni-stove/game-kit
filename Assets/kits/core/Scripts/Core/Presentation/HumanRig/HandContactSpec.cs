namespace GameKit.Core
{
    public sealed class HandContactSpec
    {
        public const float DefaultBlendSeconds = 0.15f;
        public const float DefaultMoveSharpness = 18f;
        public const float DefaultOverreachMeters = 0.1f;
        public const float DefaultMaxCameraDistance = 30f;

        public static HandContactSpec Default { get; } = new HandContactSpec();

        public HandContactSpec(
            float blendSeconds = DefaultBlendSeconds,
            float moveSharpness = DefaultMoveSharpness,
            float overreachMeters = DefaultOverreachMeters,
            float maxCameraDistance = DefaultMaxCameraDistance)
        {
            BlendSeconds = SpecGuard.NonNegativeFinite(blendSeconds, nameof(blendSeconds));
            MoveSharpness = SpecGuard.PositiveFinite(moveSharpness, nameof(moveSharpness));
            OverreachMeters = SpecGuard.NonNegativeFinite(overreachMeters, nameof(overreachMeters));
            MaxCameraDistance = SpecGuard.NonNegativeFinite(maxCameraDistance, nameof(maxCameraDistance));
        }

        public float BlendSeconds { get; }

        public float MoveSharpness { get; }

        public float OverreachMeters { get; }

        public float MaxCameraDistance { get; }

        // 0 は距離で切らない。
        public bool SolvesAt(float cameraDistance)
        {
            return !(MaxCameraDistance > 0f) || cameraDistance <= MaxCameraDistance;
        }
    }
}
