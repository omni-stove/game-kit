using System;
using System.Reflection;
using NUnit.Framework;

namespace GameKit.Runtime.Tests
{
    public sealed partial class GameKitRuntimeBoundaryTests
    {
        internal static readonly Type[] WeatherTypes =
        {
            typeof(WeatherController),
        };

        [Test]
        public void TheSceneLookStaysInsideTheWeatherController()
        {
            var look = typeof(WeatherController).GetNestedType("SceneLook", BindingFlags.NonPublic);

            Assert.That(look, Is.Not.Null);
            Assert.That(look.IsValueType, Is.True);
        }

        [Test]
        public void TheRulesFieldNamesNoGenreType()
        {
            var rules = typeof(WeatherController).GetField("_rules", BindingFlags.NonPublic | BindingFlags.Instance);

            Assert.That(rules, Is.Not.Null, "the serialized field keeps its name so scenes keep their rules");
            Assert.That(rules.FieldType, Is.EqualTo(typeof(UnityEngine.ScriptableObject)));
        }

        [Test]
        public void TheWeatherKeepsItsNamesFromTheShooterKit()
        {
            Assert.That(WeatherController.LogTag, Is.EqualTo("[Weather]"));
            Assert.That(WeatherController.SunName, Is.EqualTo("WeatherSun"));
            Assert.That(WeatherController.RainName, Is.EqualTo("WeatherRain"));
        }
    }
}
