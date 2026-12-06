namespace GameKit.Core
{
    public sealed class RosterSpec
    {
        public const int DefaultMaxMembers = 4;

        public const float DefaultSwapCooldownSeconds = 1f;

        public const bool DefaultAutoSwapOnDown = true;

        public static RosterSpec Default { get; } = new RosterSpec();

        public RosterSpec(
            int maxMembers = DefaultMaxMembers,
            float swapCooldownSeconds = DefaultSwapCooldownSeconds,
            bool autoSwapOnDown = DefaultAutoSwapOnDown)
        {
            MaxMembers = SpecGuard.AtLeast(maxMembers, 1, nameof(maxMembers));
            SwapCooldownSeconds = SpecGuard.NonNegativeFinite(swapCooldownSeconds, nameof(swapCooldownSeconds));
            AutoSwapOnDown = autoSwapOnDown;
        }

        public int MaxMembers { get; }

        public float SwapCooldownSeconds { get; }

        public bool AutoSwapOnDown { get; }
    }
}
