using System;

namespace GameKit.Core
{
    public sealed class HorseSpec
    {
        public const float DefaultMass = 500f;
        public const float DefaultWalkSpeed = 1.8f;
        public const float DefaultTrotSpeed = 4.5f;
        public const float DefaultCanterSpeed = 9f;
        public const float DefaultReverseSpeed = 1.2f;
        public const float DefaultAcceleration = 4f;
        public const float DefaultDeceleration = 8f;
        public const float DefaultTurnRate = 120f;
        public const float DefaultCanterTurnScale = 0.35f;
        public const float DefaultJumpSpeed = 5f;
        public const float DefaultMaxSlopeAngle = 40f;
        public const float DefaultWalkThreshold = 0.2f;
        public const float DefaultTrotThreshold = 2.5f;
        public const float DefaultCanterThreshold = 6f;
        public const float DefaultWalkThrottle = 0.5f;

        // これより速く逆へ進んでいる間は、逆向きの入力を止まる指示として扱う。前へ駆けている馬がその場で後ずさりを始めないため。
        public const float DefaultDirectionChangeSpeed = 0.5f;

        public const float MaxSlopeAngleLimit = 90f;

        public HorseSpec(
            float mass = DefaultMass,
            float walkSpeed = DefaultWalkSpeed,
            float trotSpeed = DefaultTrotSpeed,
            float canterSpeed = DefaultCanterSpeed,
            float reverseSpeed = DefaultReverseSpeed,
            float acceleration = DefaultAcceleration,
            float deceleration = DefaultDeceleration,
            float turnRate = DefaultTurnRate,
            float canterTurnScale = DefaultCanterTurnScale,
            float jumpSpeed = DefaultJumpSpeed,
            float maxSlopeAngle = DefaultMaxSlopeAngle,
            float walkThreshold = DefaultWalkThreshold,
            float trotThreshold = DefaultTrotThreshold,
            float canterThreshold = DefaultCanterThreshold,
            float walkThrottle = DefaultWalkThrottle,
            float directionChangeSpeed = DefaultDirectionChangeSpeed)
        {
            SpecGuard.PositiveFinite(mass, nameof(mass));
            SpecGuard.PositiveFinite(walkSpeed, nameof(walkSpeed));
            SpecGuard.PositiveFinite(trotSpeed, nameof(trotSpeed));
            SpecGuard.PositiveFinite(canterSpeed, nameof(canterSpeed));
            // 段階が上がるほど速くないと、スロットルを強めたり Gallop を押したりして遅くなるため。
            if (trotSpeed < walkSpeed)
            {
                throw new ArgumentOutOfRangeException(nameof(trotSpeed), trotSpeed, $"trotSpeed must not be less than walkSpeed {walkSpeed}");
            }

            if (canterSpeed < trotSpeed)
            {
                throw new ArgumentOutOfRangeException(nameof(canterSpeed), canterSpeed, $"canterSpeed must not be less than trotSpeed {trotSpeed}");
            }

            SpecGuard.NonNegativeFinite(reverseSpeed, nameof(reverseSpeed));
            if (reverseSpeed > walkSpeed)
            {
                throw new ArgumentOutOfRangeException(nameof(reverseSpeed), reverseSpeed, $"reverseSpeed must not exceed walkSpeed {walkSpeed}");
            }

            SpecGuard.PositiveFinite(acceleration, nameof(acceleration));
            SpecGuard.PositiveFinite(deceleration, nameof(deceleration));
            SpecGuard.NonNegativeFinite(turnRate, nameof(turnRate));
            if (!(canterTurnScale >= 0f && canterTurnScale <= 1f))
            {
                throw new ArgumentOutOfRangeException(nameof(canterTurnScale), canterTurnScale, "canterTurnScale must be between 0 and 1");
            }

            SpecGuard.NonNegativeFinite(jumpSpeed, nameof(jumpSpeed));
            if (!(maxSlopeAngle > 0f && maxSlopeAngle < MaxSlopeAngleLimit))
            {
                throw new ArgumentOutOfRangeException(nameof(maxSlopeAngle), maxSlopeAngle, "maxSlopeAngle must be greater than 0 and less than 90");
            }

            SpecGuard.PositiveFinite(walkThreshold, nameof(walkThreshold));
            if (!(trotThreshold > walkThreshold) || float.IsInfinity(trotThreshold))
            {
                throw new ArgumentOutOfRangeException(nameof(trotThreshold), trotThreshold, $"trotThreshold must be finite and greater than walkThreshold {walkThreshold}");
            }

            if (!(canterThreshold > trotThreshold) || float.IsInfinity(canterThreshold))
            {
                throw new ArgumentOutOfRangeException(nameof(canterThreshold), canterThreshold, $"canterThreshold must be finite and greater than trotThreshold {trotThreshold}");
            }

            // 境目がその段階の最高速度より上だと、その段階の入力では届かず、歩き方が上がらないため。
            if (walkThreshold > walkSpeed)
            {
                throw new ArgumentOutOfRangeException(nameof(walkThreshold), walkThreshold, $"walkThreshold must not exceed walkSpeed {walkSpeed}");
            }

            if (trotThreshold > trotSpeed)
            {
                throw new ArgumentOutOfRangeException(nameof(trotThreshold), trotThreshold, $"trotThreshold must not exceed trotSpeed {trotSpeed}");
            }

            if (canterThreshold > canterSpeed)
            {
                throw new ArgumentOutOfRangeException(nameof(canterThreshold), canterThreshold, $"canterThreshold must not exceed canterSpeed {canterSpeed}");
            }

            // 1 を除くのは、スロットルを入れ切っても Walk の最高速度で止まり、Trot の最高速度へ届かなくなるため。
            if (!(walkThrottle > 0f && walkThrottle < 1f))
            {
                throw new ArgumentOutOfRangeException(nameof(walkThrottle), walkThrottle, "walkThrottle must be greater than 0 and less than 1");
            }

            SpecGuard.NonNegativeFinite(directionChangeSpeed, nameof(directionChangeSpeed));

            Mass = mass;
            WalkSpeed = walkSpeed;
            TrotSpeed = trotSpeed;
            CanterSpeed = canterSpeed;
            ReverseSpeed = reverseSpeed;
            Acceleration = acceleration;
            Deceleration = deceleration;
            TurnRate = turnRate;
            CanterTurnScale = canterTurnScale;
            JumpSpeed = jumpSpeed;
            MaxSlopeAngle = maxSlopeAngle;
            WalkThreshold = walkThreshold;
            TrotThreshold = trotThreshold;
            CanterThreshold = canterThreshold;
            WalkThrottle = walkThrottle;
            DirectionChangeSpeed = directionChangeSpeed;
        }

        public static HorseSpec Default => new HorseSpec();

        public float Mass { get; }

        public float WalkSpeed { get; }

        public float TrotSpeed { get; }

        public float CanterSpeed { get; }

        public float ReverseSpeed { get; }

        public float Acceleration { get; }

        public float Deceleration { get; }

        public float TurnRate { get; }

        public float CanterTurnScale { get; }

        public float JumpSpeed { get; }

        public float MaxSlopeAngle { get; }

        public float WalkThreshold { get; }

        public float TrotThreshold { get; }

        public float CanterThreshold { get; }

        public float WalkThrottle { get; }

        public float DirectionChangeSpeed { get; }
    }
}
