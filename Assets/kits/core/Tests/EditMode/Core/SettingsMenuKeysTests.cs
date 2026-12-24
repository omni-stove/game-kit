using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class SettingsMenuKeysTests
    {
        [Test]
        public void EveryKeyStartsWithTheKitPrefix()
        {
            var keys = new SettingsMenuKeys("Platformer");

            Assert.That(keys.Prefix, Is.EqualTo("Platformer"));
            Assert.That(keys.Volume, Is.EqualTo("Platformer.VolumeSettings"));
            Assert.That(keys.Controls, Is.EqualTo("Platformer.ControlSettings"));
            Assert.That(keys.Bindings, Is.EqualTo("Platformer.InputBindingOverrides"));
        }

        [Test]
        public void TwoKitsNeverShareAKey()
        {
            var shmup = new SettingsMenuKeys("Shmup");
            var topDown = new SettingsMenuKeys("TopDown");

            Assert.That(shmup.Volume, Is.Not.EqualTo(topDown.Volume));
            Assert.That(shmup.Controls, Is.Not.EqualTo(topDown.Controls));
            Assert.That(shmup.Bindings, Is.Not.EqualTo(topDown.Bindings));
        }

        [Test]
        public void APrefixIsRequired()
        {
            Assert.Throws<ArgumentNullException>(() => new SettingsMenuKeys(null));
            Assert.Throws<ArgumentException>(() => new SettingsMenuKeys(string.Empty));
            Assert.Throws<ArgumentException>(() => new SettingsMenuKeys("My Kit"));
            Assert.Throws<ArgumentException>(() => new SettingsMenuKeys("Kit."));
            Assert.Throws<ArgumentException>(() => new SettingsMenuKeys(".Kit"));
            Assert.Throws<ArgumentException>(() => new SettingsMenuKeys(new string('k', SettingsMenuKeys.MaxPrefixLength + 1)));
            Assert.That(SettingsMenuKeys.IsValidPrefix("Kit.Sub"), Is.True);
        }

        [Test]
        public void TheLogTellsWhichKeysAreUsed()
        {
            var line = SettingsMenuLog.Configured(new SettingsMenuKeys("Shmup"));

            Assert.That(line, Does.StartWith("[SettingsMenu] configured prefix=Shmup"));
            Assert.That(line, Does.Contain("volume=Shmup.VolumeSettings"));
            Assert.That(line, Does.Contain("bindings=Shmup.InputBindingOverrides"));
        }

        [Test]
        public void TheLogLinesCarryTheTag()
        {
            Assert.That(SettingsMenuLog.Opened(SettingsMenuPage.Pause, true, 3), Is.EqualTo("[SettingsMenu] opened page=Pause time=frozen suspended=3"));
            Assert.That(SettingsMenuLog.Closed(0.5f, 2, 1), Is.EqualTo("[SettingsMenu] closed time=0.5 resumed=2 waitingForRelease=1"));
            Assert.That(SettingsMenuLog.PageChanged(SettingsMenuPage.Pause, SettingsMenuPage.Bindings), Is.EqualTo("[SettingsMenu] page Pause -> Bindings"));
            Assert.That(SettingsMenuLog.Saved(SettingsMenuSaveParts.Volume, "Shmup.VolumeSettings"), Is.EqualTo("[SettingsMenu] saved Volume key=Shmup.VolumeSettings"));
        }

        [Test]
        public void TheValueLogShowsTheNewValue()
        {
            var menu = new SettingsMenu(SettingsMenuSpec.Default, VolumeSettings.Default, VolumeSettings.Default, ControlSettings.Default, ControlSettings.Default);
            var volume = SettingsMenuSpec.Default.PageOf(SettingsMenuPage.Volume).Items;

            Assert.That(SettingsMenuLog.ValueChanged(menu, volume[0]), Is.EqualTo("[SettingsMenu] value master=100"));
            Assert.That(SettingsMenuLog.ValueChanged(menu, volume[4]), Is.EqualTo("[SettingsMenu] value muteMaster=off"));
        }
    }
}
