using System;

namespace GameKit.Core.Tests
{
    public sealed partial class GenreNeutralTypesTests
    {
        internal static readonly Type[] WeatherTypes =
        {
            typeof(WeatherSpec),
            typeof(WeatherPreset),
            typeof(WeatherJson),
            typeof(WeatherLog),
            typeof(WeatherChoice),
        };
    }
}
