using System;
using NUnit.Framework;

namespace GameKit.Runtime.Tests
{
    public sealed partial class GameKitRuntimeBoundaryTests
    {
        internal static readonly Type[] TextTypes =
        {
            typeof(TextTableLoader),
            typeof(LanguagePreferenceStore),
        };

        [Test]
        public void SavedLanguageKeepsItsKeyFromTheShooterKit()
        {
            Assert.That(LanguagePreferenceStore.DefaultKey, Is.EqualTo("Shooter.Language"));
            Assert.That(LanguagePreferenceStore.DefaultLegacyKey, Is.EqualTo("Shooter.ControlSettings"));
            Assert.That(TextTableLoader.DefaultLogTag, Is.EqualTo("[Localization]"));

            var store = new LanguagePreferenceStore();
            Assert.That(store.Key, Is.EqualTo("Shooter.Language"));
            Assert.That(store.LegacyKey, Is.EqualTo("Shooter.ControlSettings"));
        }
    }
}
