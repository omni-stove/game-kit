using System;
using NUnit.Framework;

namespace GameKit.Runtime.Tests
{
    public sealed partial class GameKitRuntimeBoundaryTests
    {
        internal static readonly Type[] SettingsTypes =
        {
            typeof(GraphicsSettingsStore),
            typeof(IGraphicsSettingsSink),
            typeof(GraphicsSettingsLog),
            typeof(AppliedGraphicsSettings),
            typeof(AppliedGraphicsOptions),
            typeof(VoiceSettingsStore),
            typeof(VoiceSettingsLog),
        };

        [Test]
        public void SavedSettingsKeepTheirKeyFromTheShooterKit()
        {
            Assert.That(GraphicsSettingsStore.DefaultKey, Is.EqualTo("Shooter.GraphicsSettings"));
            Assert.That(VoiceSettingsStore.DefaultKey, Is.EqualTo("Shooter.VoiceSettings"));
            Assert.That(GraphicsSettingsLog.Tag, Is.EqualTo("[Graphics]"));
            Assert.That(VoiceSettingsLog.Tag, Is.EqualTo("[Voice]"));
        }
    }
}
