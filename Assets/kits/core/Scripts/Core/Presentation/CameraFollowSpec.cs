namespace GameKit.Core
{
    public sealed class CameraFollowSpec
    {
        public const float DefaultHalfLifeSeconds = 0.2f;
        public const float DefaultDeadZoneX = 0f;
        public const float DefaultDeadZoneY = 0f;
        public const float DefaultDeadZoneZ = 0f;
        public const float DefaultLookaheadSeconds = 0.25f;
        public const float DefaultLookaheadMaxDistance = 2f;
        public const float DefaultLookaheadChangeSpeed = 6f;
        public const float DefaultMaxLagDistance = 8f;

        public static CameraFollowSpec Default { get; } = new CameraFollowSpec();

        public CameraFollowSpec(
            float halfLifeSeconds = DefaultHalfLifeSeconds,
            float deadZoneX = DefaultDeadZoneX,
            float deadZoneY = DefaultDeadZoneY,
            float deadZoneZ = DefaultDeadZoneZ,
            float lookaheadSeconds = DefaultLookaheadSeconds,
            float lookaheadMaxDistance = DefaultLookaheadMaxDistance,
            float lookaheadChangeSpeed = DefaultLookaheadChangeSpeed,
            float maxLagDistance = DefaultMaxLagDistance)
        {
            HalfLifeSeconds = SpecGuard.NonNegativeFinite(halfLifeSeconds, nameof(halfLifeSeconds));
            DeadZoneX = SpecGuard.NonNegativeFinite(deadZoneX, nameof(deadZoneX));
            DeadZoneY = SpecGuard.NonNegativeFinite(deadZoneY, nameof(deadZoneY));
            DeadZoneZ = SpecGuard.NonNegativeFinite(deadZoneZ, nameof(deadZoneZ));
            LookaheadSeconds = SpecGuard.NonNegativeFinite(lookaheadSeconds, nameof(lookaheadSeconds));
            LookaheadMaxDistance = SpecGuard.NonNegativeFinite(lookaheadMaxDistance, nameof(lookaheadMaxDistance));

            // 0 だと先読みが一度も動かず、先読みの秒数を書いても効かない設定を黙って通してしまう。
            LookaheadChangeSpeed = SpecGuard.PositiveFinite(lookaheadChangeSpeed, nameof(lookaheadChangeSpeed));

            // 0 だと焦点が目標に貼り付き、バネの半減時間が効かなくなる。追わないなら半減時間 0 で表す。
            MaxLagDistance = SpecGuard.PositiveFinite(maxLagDistance, nameof(maxLagDistance));
        }

        public float HalfLifeSeconds { get; }

        public float DeadZoneX { get; }

        public float DeadZoneY { get; }

        public float DeadZoneZ { get; }

        public float LookaheadSeconds { get; }

        public float LookaheadMaxDistance { get; }

        public float LookaheadChangeSpeed { get; }

        public float MaxLagDistance { get; }
    }
}
