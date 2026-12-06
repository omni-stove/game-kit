namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea ScreenEffectArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(ScreenEffectKind),
                typeof(ScreenEffectSpec),
                typeof(ScreenEffectPulse),
                typeof(ScreenEffectJson),
                typeof(ScreenEffectModel),
                typeof(ScreenEffectWeights),
            },
            new[]
            {
                typeof(ScreenEffectKind),
                typeof(ScreenEffectSpec),
                typeof(ScreenEffectPulse),
                typeof(ScreenEffectJson),
                typeof(ScreenEffectModel),
                typeof(ScreenEffectWeights),
            });
    }
}
