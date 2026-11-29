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
            typeof(IRenderScaleTarget),
            typeof(GraphicsSettingsLog),
            typeof(AppliedGraphicsSettings),
            typeof(AppliedGraphicsOptions),
            typeof(VoiceSettingsStore),
            typeof(VoiceSettingsLog),
            typeof(ControlSettingsStore),
            typeof(ISettingsSink),
            typeof(ControlSettingsLog),
            typeof(AppliedControlSettings),
            typeof(AppliedControlSettingsOptions),
        };

        [Test]
        public void SavedSettingsKeepTheirKeyFromTheShooterKit()
        {
            Assert.That(GraphicsSettingsStore.DefaultKey, Is.EqualTo("Shooter.GraphicsSettings"));
            Assert.That(VoiceSettingsStore.DefaultKey, Is.EqualTo("Shooter.VoiceSettings"));
            Assert.That(ControlSettingsStore.DefaultKey, Is.EqualTo("Shooter.ControlSettings"));
            Assert.That(GraphicsSettingsLog.Tag, Is.EqualTo("[Graphics]"));
            Assert.That(VoiceSettingsLog.Tag, Is.EqualTo("[Voice]"));
            Assert.That(AppliedControlSettings.LogTag, Is.EqualTo("[Settings]"));
            Assert.That(ControlSettingsLog.StoreTag, Is.EqualTo("[Input]"));
        }

        [Test]
        public void TheLanguageIsReadOverFromTheControlSettingsKey()
        {
            Assert.That(LanguagePreferenceStore.DefaultLegacyKey, Is.EqualTo(ControlSettingsStore.DefaultKey));
        }
    }
}
