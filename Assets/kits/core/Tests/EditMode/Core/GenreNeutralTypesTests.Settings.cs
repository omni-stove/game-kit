using System;

namespace GameKit.Core.Tests
{
    public sealed partial class GenreNeutralTypesTests
    {
        internal static readonly Type[] SettingsTypes =
        {
            typeof(ScreenResolution),
            typeof(GraphicsSettings),
            typeof(GraphicsSpec),
            typeof(GraphicsJson),
            typeof(GraphicsPlan),
            typeof(ControlSettings),
            typeof(AccessibilitySettings),
            typeof(ColorVisionMode),
        };
    }
}
