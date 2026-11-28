using GameKit.Runtime;
using NUnit.Framework;
using Shooter.Runtime;

namespace Shooter.Tests.EditMode
{
    public sealed class GraphicsSettingsInstallerTests
    {
        [TearDown]
        public void TearDown()
        {
            GraphicsSettingsInstaller.Install();
            KitTuning.Reload();
        }

        [Test]
        public void ThePlayerInTheEditorHasAScreen()
        {
            var options = GraphicsSettingsInstaller.OptionsFor(true, true, false);

            Assert.That(options.IsHeadless, Is.False);
            Assert.That(options.IsDedicatedServer, Is.False);
        }

        [Test]
        public void ABatchModeClientIsHeadless()
        {
            var options = GraphicsSettingsInstaller.OptionsFor(false, true, false);

            Assert.That(options.IsHeadless, Is.True);
            Assert.That(options.IsDedicatedServer, Is.False);
        }

        [Test]
        public void TheDedicatedServerIsHeadlessAndLeavesGraphicsAlone()
        {
            var options = GraphicsSettingsInstaller.OptionsFor(false, false, true);

            Assert.That(options.IsHeadless, Is.True);
            Assert.That(options.IsDedicatedServer, Is.True);
        }

        [Test]
        public void TheSpecComesFromTheTuningData()
        {
            KitTuning.Reload();

            var options = GraphicsSettingsInstaller.OptionsFor(true, false, false);

            Assert.That(options.Spec, Is.SameAs(KitTuning.Graphics));
        }

        [Test]
        public void InstallHandsTheShooterOptionsToTheKit()
        {
            KitTuning.Reload();
            AppliedGraphicsSettings.Configure(AppliedGraphicsOptions.Default);

            GraphicsSettingsInstaller.Install();

            Assert.That(AppliedGraphicsSettings.Options, Is.Not.SameAs(AppliedGraphicsOptions.Default));
            Assert.That(AppliedGraphicsSettings.Options.Spec, Is.SameAs(KitTuning.Graphics));
            Assert.That(AppliedGraphicsSettings.Defaults, Is.EqualTo(KitTuning.Graphics.Defaults));
            Assert.That(AppliedGraphicsSettings.IsHeadless, Is.False, "Edit Mode runs in the editor, which has a screen");
        }

        [Test]
        public void TheSavedKeysStayApartFromTheControlSettings()
        {
            Assert.That(GraphicsSettingsStore.DefaultKey, Is.Not.EqualTo(ControlSettingsStore.DefaultKey));
            Assert.That(VoiceSettingsStore.DefaultKey, Is.Not.EqualTo(ControlSettingsStore.DefaultKey));
        }
    }
}
