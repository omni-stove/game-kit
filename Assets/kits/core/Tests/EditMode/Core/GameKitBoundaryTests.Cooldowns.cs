namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea CooldownsArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(CooldownSpec),
                typeof(CooldownBlock),
                typeof(CooldownCharges),
                typeof(CooldownJson),
                typeof(Countdown),
            },
            new[]
            {
                typeof(CooldownSpec),
                typeof(CooldownCharges),
                typeof(CooldownJson),
                typeof(Countdown),
            });
    }
}
