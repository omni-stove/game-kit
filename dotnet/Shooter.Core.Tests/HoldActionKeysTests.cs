using System;
using GameKit.Core;
using NUnit.Framework;

namespace Shooter.Core.Tests
{
    public sealed class HoldActionKeysTests
    {
        private static readonly string[] _expectedKeys = { "lean" };

        [Test]
        public void EveryKeyIsAnActionTheAccessibilitySettingsAccept()
        {
            Assert.That(HoldActionKeys.All, Is.EqualTo(_expectedKeys));
            foreach (var key in HoldActionKeys.All)
            {
                Assert.That(AccessibilitySettings.IsValidAction(key), Is.True, key);
            }
        }

        [Test]
        public void TheKeysDoNotOverlapTheHoldActionsKeptPerDevice()
        {
            foreach (var key in HoldActionKeys.All)
            {
                foreach (HoldAction action in Enum.GetValues<HoldAction>())
                {
                    Assert.That(key, Is.Not.EqualTo(action.ToString()).IgnoreCase, key);
                }
            }
        }

        [TestCase(HoldMode.Hold)]
        [TestCase(HoldMode.Toggle)]
        public void WithoutASavedModeTheGivenFallbackIsUsed(HoldMode fallback)
        {
            Assert.That(HoldActionKeys.ModeOf(ControlSettings.Default, HoldActionKeys.Lean, fallback), Is.EqualTo(fallback));
        }

        [TestCase(HoldMode.Hold)]
        [TestCase(HoldMode.Toggle)]
        public void TheSavedModeWinsOverTheFallback(HoldMode fallback)
        {
            var settings = ControlSettings.Default.WithAccessibility(
                AccessibilitySettings.Default.WithHoldMode(HoldActionKeys.Lean, HoldMode.Toggle));

            Assert.That(HoldActionKeys.ModeOf(settings, HoldActionKeys.Lean, fallback), Is.EqualTo(HoldMode.Toggle));
        }

        [Test]
        public void TheSavedModeSurvivesTheSaveFormat()
        {
            var settings = ControlSettings.Default.WithAccessibility(
                AccessibilitySettings.Default.WithHoldMode(HoldActionKeys.Lean, HoldMode.Toggle));

            var loaded = ControlSettings.FromJson(settings.ToJson(), out var problems);

            Assert.That(problems, Is.Empty);
            Assert.That(HoldActionKeys.ModeOf(loaded, HoldActionKeys.Lean, HoldMode.Hold), Is.EqualTo(HoldMode.Toggle));
        }

        [Test]
        public void NullSettingsAreRejected()
        {
            Assert.Throws<ArgumentNullException>(() => HoldActionKeys.ModeOf(null, HoldActionKeys.Lean, HoldMode.Hold));
        }
    }
}
