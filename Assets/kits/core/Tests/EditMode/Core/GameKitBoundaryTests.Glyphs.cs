namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea GlyphsArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(ButtonGlyphSpec),
                typeof(ButtonGlyphEntry),
                typeof(ButtonGlyphPath),
                typeof(ButtonGlyphResult),
                typeof(ButtonGlyphJson),
                typeof(ButtonGlyphLog),
            },
            new[]
            {
                typeof(ButtonGlyphJson),
            });
    }
}
