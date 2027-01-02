using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;

namespace GameKit.Runtime.Tests
{
    public sealed class SettingsMenuTextTests
    {
        private static readonly GameLanguage[] _shipped = { GameLanguage.Japanese, GameLanguage.English };

        [Test]
        public void TheCoreTablesHaveEveryKeyOfTheBuiltInOrder()
        {
            foreach (var language in _shipped)
            {
                var table = SettingsMenuText.BuiltIn(language);
                foreach (var key in BuiltInKeys())
                {
                    Assert.That(table.Contains(key), Is.True, language.Code + " has no '" + key + "'");
                }
            }
        }

        [Test]
        public void TheCoreTablesAreInTheirOwnLanguage()
        {
            Assert.That(SettingsMenuText.BuiltIn(GameLanguage.Japanese).Get("settingsMenu.back"), Is.EqualTo("戻る"));
            Assert.That(SettingsMenuText.BuiltIn(GameLanguage.English).Get("settingsMenu.back"), Is.EqualTo("Back"));
            Assert.That(SettingsMenuText.ResourcePathOf(GameLanguage.English), Is.EqualTo("GameKitCore/Localization/en/settings-menu"));
        }

        [Test]
        public void ALanguageWithoutCoreWordsUsesEnglish()
        {
            Assert.That(SettingsMenuText.BuiltIn(new GameLanguage("xx")).Get("settingsMenu.back"), Is.EqualTo("Back"));
            Assert.That(SettingsMenuText.BuiltIn(default).Get("settingsMenu.back"), Is.EqualTo("Back"));
        }

        [Test]
        public void TheGameTableComesFirstThenTheCoreThenTheKey()
        {
            var game = new StringTable(new Dictionary<string, string> { ["settingsMenu.back"] = "Return", ["menu.toTitle"] = "Title" });
            var text = new SettingsMenuText(() => game, () => GameLanguage.English);

            Assert.That(text.Get("settingsMenu.back"), Is.EqualTo("Return"));
            Assert.That(text.Get("settingsMenu.reset"), Is.EqualTo("Reset to Defaults"));
            Assert.That(text.Get("menu.toTitle"), Is.EqualTo("Title"));
            Assert.That(text.Get("menu.nowhere"), Is.EqualTo("menu.nowhere"));
            Assert.That(text.Contains("settingsMenu.reset"), Is.True);
            Assert.That(text.Contains("menu.nowhere"), Is.False);
        }

        [Test]
        public void WithoutAGameTableTheCoreWordsAndKeysAreShown()
        {
            var language = GameLanguage.Japanese;
            var text = new SettingsMenuText(null, () => language);

            Assert.That(text.Get("settingsMenu.resume"), Is.EqualTo("ゲームに戻る"));
            Assert.That(text.Get("menu.nowhere"), Is.EqualTo("menu.nowhere"));

            language = GameLanguage.English;

            Assert.That(text.Get("settingsMenu.resume"), Is.EqualTo("Resume"));
        }

        [Test]
        public void TheStateNamesItsKeys()
        {
            Assert.That(SettingsMenuViewState.PageKeyOf(SettingsMenuPage.Bindings), Is.EqualTo("settingsMenu.page.bindings"));
            Assert.That(SettingsMenuViewState.DeviceKeyOf(InputDeviceKind.KeyboardMouse), Is.EqualTo("settingsMenu.device.keyboardMouse"));
            Assert.That(SettingsMenuPresenter.ConfirmQuestionKey, Is.EqualTo("settingsMenu.confirm.question"));
        }

        [Test]
        public void TheStateNeverShrinksTextAndTakesNoInputWhileWaiting()
        {
            var rows = new[] { new SettingsMenuViewRow("a", "A", "1", SettingsMenuItemKind.Volume, 0.5f) };

            var waiting = new SettingsMenuViewState(SettingsMenuPage.Volume, "Volume", rows, 0, true, "Press", 0.5f);
            var scaled = new SettingsMenuViewState(SettingsMenuPage.Volume, "Volume", rows, 0, textScale: 1.5f, reduceMotion: true);

            Assert.That(waiting.TextScale, Is.EqualTo(1f));
            Assert.That(waiting.AcceptsInput, Is.False);
            Assert.That(waiting.Waiting, Is.EqualTo("Press"));
            Assert.That(scaled.TextScale, Is.EqualTo(1.5f));
            Assert.That(scaled.ReduceMotion, Is.True);
            Assert.That(scaled.AcceptsInput, Is.True);
            Assert.That(scaled.Rows[0].CanStep, Is.True);
            Assert.That(new SettingsMenuViewRow("b", "B", string.Empty, SettingsMenuItemKind.Command).CanStep, Is.False);
        }

        private static IEnumerable<string> BuiltInKeys()
        {
            foreach (var page in SettingsMenuSpec.Default.Pages)
            {
                yield return SettingsMenuViewState.PageKeyOf(page.Page);
                foreach (var item in page.Items)
                {
                    yield return item.LabelKey;
                }
            }

            yield return SettingsMenuViewState.OnKey;
            yield return SettingsMenuViewState.OffKey;
            yield return SettingsMenuViewState.WaitingKey;
            yield return SettingsMenuViewState.UnboundKey;
            yield return SettingsMenuViewState.ConflictKey;
            yield return SettingsMenuViewState.DeviceKeyOf(InputDeviceKind.KeyboardMouse);
            yield return SettingsMenuViewState.DeviceKeyOf(InputDeviceKind.Gamepad);
            yield return SettingsMenuPresenter.ConfirmQuestionKey;
            yield return SettingsMenuPresenter.ConfirmYesKey;
            yield return SettingsMenuPresenter.ConfirmNoKey;
        }
    }
}
