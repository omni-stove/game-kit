using System;

namespace GameKit.Core.Tests
{
    public sealed partial class GenreNeutralTypesTests
    {
        internal static readonly Type[] TextTypes =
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
            typeof(LanguageRules),
            typeof(PluralCategory),
            typeof(PluralOperands),
            typeof(PluralRule),
            typeof(PluralRules),
            typeof(RubySpan),
            typeof(RubyText),
        };
    }
}
