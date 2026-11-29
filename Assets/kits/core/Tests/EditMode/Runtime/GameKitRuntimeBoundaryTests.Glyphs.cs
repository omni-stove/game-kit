using System;

namespace GameKit.Runtime.Tests
{
    public sealed partial class GameKitRuntimeBoundaryTests
    {
        internal static readonly Type[] GlyphTypes =
        {
            typeof(ButtonGlyphResolver),
            typeof(LastUsedInputDevice),
            typeof(ButtonGlyphCatalog),
        };
    }
}
