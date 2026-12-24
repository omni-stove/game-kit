using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class SettingsMenuSpecTests
    {
        [Test]
        public void TheDefaultHasEveryPage()
        {
            var spec = SettingsMenuSpec.Default;

            // Unity の .NET には Enum.GetValues<TEnum>() が無いので、dotnet でだけ出る CA2263 を止める
#pragma warning disable CA2263
            Assert.That(spec.Pages, Has.Count.EqualTo(Enum.GetValues(typeof(SettingsMenuPage)).Length));
            foreach (SettingsMenuPage page in Enum.GetValues(typeof(SettingsMenuPage)))
#pragma warning restore CA2263
            {
                Assert.That(spec.PageOf(page).Page, Is.EqualTo(page));
                Assert.That(spec.PageOf(page).Items, Is.Not.Empty);
            }

            Assert.That(spec.TimeMode, Is.EqualTo(PauseTimeMode.Freeze));
            Assert.That(spec.PageOf(SettingsMenuPage.Bindings).ListsBindings, Is.True);
            Assert.That(spec.PageOf(SettingsMenuPage.Volume).ListsBindings, Is.False);
        }

        [Test]
        public void TheDefaultLabelsAreKeys()
        {
            foreach (var page in SettingsMenuSpec.Default.Pages)
            {
                foreach (var item in page.Items)
                {
                    Assert.That(item.LabelKey, Does.StartWith(SettingsMenuSpec.LabelKeyPrefix), item.Id);
                }
            }
        }

        [Test]
        public void EveryControlValueHasADefaultStep()
        {
            foreach (var value in ControlSettings.Values)
            {
                Assert.That(SettingsMenuSpec.DefaultStepOf(value), Is.GreaterThan(0), value.ToString());
            }

            Assert.That(SettingsMenuSpec.DefaultStepOf(ControlValue.StickDeadzone), Is.EqualTo(25));
            Assert.That(SettingsMenuSpec.DefaultStepOf(ControlValue.FieldOfView), Is.EqualTo(5));
            Assert.That(SettingsMenuSpec.DefaultStepOf(ControlValue.MouseSensitivity), Is.EqualTo(10));
        }

        [Test]
        public void APageIsChecked()
        {
            var back = SettingsMenuItem.Back("back", "menu.back");

            Assert.Throws<ArgumentException>(() => new SettingsMenuPageSpec(SettingsMenuPage.Volume, new[] { back, SettingsMenuItem.Back("back", "menu.other") }));
            Assert.Throws<ArgumentException>(() => new SettingsMenuPageSpec(
                SettingsMenuPage.Volume, new[] { SettingsMenuItem.Open("self", "menu.self", SettingsMenuPage.Volume) }));
            Assert.Throws<ArgumentException>(() => new SettingsMenuPageSpec(
                SettingsMenuPage.Bindings, new[] { SettingsMenuItem.Bindings("a", "menu.a"), SettingsMenuItem.Bindings("b", "menu.b") }));
            Assert.Throws<ArgumentException>(() => new SettingsMenuPageSpec(
                SettingsMenuPage.Bindings, new[] { SettingsMenuItem.Binding("fire", "menu.fire", new RebindSlot("Fire", InputDeviceKind.Gamepad)) }));
            Assert.Throws<ArgumentNullException>(() => new SettingsMenuPageSpec(SettingsMenuPage.Volume, null));
        }

        [Test]
        public void TheSamePageTwiceIsRefused()
        {
            var page = new SettingsMenuPageSpec(SettingsMenuPage.Volume, new[] { SettingsMenuItem.Back("back", "menu.back") });

            Assert.Throws<ArgumentException>(() => new SettingsMenuSpec(new[] { page, page }));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SettingsMenuSpec(timeMode: (PauseTimeMode)7));
        }

        [Test]
        public void AnItemIsChecked()
        {
            Assert.Throws<ArgumentException>(() => SettingsMenuItem.Back(string.Empty, "menu.back"));
            Assert.Throws<ArgumentException>(() => SettingsMenuItem.Back("back", null));
            Assert.Throws<ArgumentException>(() => SettingsMenuItem.Back("go back", "menu.back"));
            Assert.Throws<ArgumentOutOfRangeException>(() => SettingsMenuItem.Volume("v", "menu.v", VolumeChannel.Music, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => SettingsMenuItem.Volume("v", "menu.v", (VolumeChannel)42, 5));
            Assert.Throws<ArgumentException>(() => SettingsMenuItem.Binding("b", "menu.b", default));
            Assert.Throws<InvalidOperationException>(() => SettingsMenuItem.Back("back", "menu.back").BindingFor(new RebindSlot("Fire", InputDeviceKind.Gamepad)));
        }
    }
}
