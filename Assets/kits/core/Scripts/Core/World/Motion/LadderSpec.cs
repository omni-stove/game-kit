namespace GameKit.World
{
    public sealed class LadderSpec
    {
        public const float DefaultClimbSpeed = 2.5f;

        public const float DefaultGrabDistance = 0.4f;

        public const float DefaultJumpOffSpeed = 4f;

        public const float DefaultRegrabSeconds = 0.4f;

        public static readonly LadderSpec Default = new LadderSpec(
            DefaultClimbSpeed, DefaultGrabDistance, DefaultJumpOffSpeed, DefaultRegrabSeconds);

        public LadderSpec(float climbSpeed, float grabDistance, float jumpOffSpeed, float regrabSeconds)
        {
            ClimbSpeed = WorldGeometry.RequirePositive(climbSpeed, nameof(climbSpeed));
            GrabDistance = WorldGeometry.RequireNonNegative(grabDistance, nameof(grabDistance));
            JumpOffSpeed = WorldGeometry.RequireNonNegative(jumpOffSpeed, nameof(jumpOffSpeed));
            RegrabSeconds = WorldGeometry.RequireNonNegative(regrabSeconds, nameof(regrabSeconds));
        }

        public float ClimbSpeed { get; }

        public float GrabDistance { get; }

        public float JumpOffSpeed { get; }

        public float RegrabSeconds { get; }
    }
}
