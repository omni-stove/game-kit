namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea SettingsArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(ScreenResolution),
                typeof(GraphicsSettings),
                typeof(GraphicsSpec),
                typeof(GraphicsJson),
                typeof(GraphicsPlan),
            },
            new[]
            {
                typeof(ScreenResolution),
                typeof(GraphicsSettings),
                typeof(GraphicsSpec),
                typeof(GraphicsJson),
                typeof(GraphicsPlan),
            });
    }
}
