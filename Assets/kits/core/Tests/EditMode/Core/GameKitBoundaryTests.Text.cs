namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea TextArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(ITextSource),
                typeof(StringTable),
                typeof(LocalizedText),
                typeof(TextKeyCheck),
                typeof(TextLookup),
                typeof(GameLanguage),
                typeof(GameLanguageEntry),
                typeof(GameLanguageList),
                typeof(GameLanguages),
            },
            new[]
            {
                typeof(ITextSource),
                typeof(StringTable),
                typeof(LocalizedText),
                typeof(TextKeyCheck),
                typeof(TextLookup),
                typeof(GameLanguage),
                typeof(GameLanguageList),
                typeof(GameLanguages),
            });
    }
}
