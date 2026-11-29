using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea WeatherArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(WeatherSpec),
                typeof(WeatherPreset),
                typeof(WeatherJson),
                typeof(WeatherLog),
                typeof(WeatherChoice),
                typeof(IWeatherRules),
            },
            new[]
            {
                typeof(WeatherJson),
                typeof(WeatherLog),
            });

        [Test]
        public void TheWeatherKeepsItsShooterKitIdsAndFile()
        {
            Assert.That(WeatherSpec.DefaultPresetId, Is.EqualTo("clear-noon"));
            Assert.That(WeatherJson.ResourcePath, Is.EqualTo("Tuning/weather"));
            Assert.That(WeatherLog.LogTag, Is.EqualTo("[Weather]"));
        }
    }
}
