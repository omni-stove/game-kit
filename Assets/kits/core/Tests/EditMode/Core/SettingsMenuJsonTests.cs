using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class SettingsMenuJsonTests
    {
        private const string _source = "settings-menu.json";
        private static readonly string[] _itemNames = { "timeMode", "suspendMaps", "keepEnabled", "pages" };
        private static readonly string[] _hero = { "Hero" };
        private static readonly string[] _heroPause = { "Hero/Pause" };
        private static readonly string[] _go = { "go" };
        private static readonly string[] _entryItemNames = { "id", "labelKey", "kind", "target", "step", "irreversible" };

        [Test]
        public void ReadsTheOrderStepsAndTargetsOfAPage()
        {
            var spec = SettingsMenuJson.Parse(
                "{\"timeMode\": \"KeepRunning\", \"suspendMaps\": [\"Hero\"], \"keepEnabled\": [\"Hero/Pause\"], \"pages\": [" +
                "{\"page\": \"Volume\", \"items\": [" +
                "{\"id\": \"music\", \"labelKey\": \"menu.music\", \"kind\": \"Volume\", \"target\": \"Music\", \"step\": 5}," +
                "{\"id\": \"master\", \"labelKey\": \"menu.master\", \"kind\": \"Volume\", \"target\": \"Master\"}," +
                "{\"id\": \"mute\", \"labelKey\": \"menu.mute\", \"kind\": \"Mute\", \"target\": \"Music\"}," +
                "{\"id\": \"back\", \"labelKey\": \"menu.back\", \"kind\": \"Back\"}]}]}",
                _source);

            var items = spec.PageOf(SettingsMenuPage.Volume).Items;
            Assert.That(spec.TimeMode, Is.EqualTo(PauseTimeMode.KeepRunning));
            Assert.That(spec.SuspendMaps, Is.EqualTo(_hero));
            Assert.That(spec.KeepEnabled, Is.EqualTo(_heroPause));
            Assert.That(items, Has.Count.EqualTo(4));
            Assert.That(items[0].Id, Is.EqualTo("music"));
            Assert.That(items[0].LabelKey, Is.EqualTo("menu.music"));
            Assert.That(items[0].Channel, Is.EqualTo(VolumeChannel.Music));
            Assert.That(items[0].Step, Is.EqualTo(5));
            Assert.That(items[1].Step, Is.EqualTo(SettingsMenuSpec.DefaultVolumeStep));
            Assert.That(items[2].Kind, Is.EqualTo(SettingsMenuItemKind.Mute));
            Assert.That(items[3].Kind, Is.EqualTo(SettingsMenuItemKind.Back));
        }

        [Test]
        public void PagesLeftOutKeepTheBuiltInOrder()
        {
            var empty = SettingsMenuJson.Parse("{}", _source);
            var onlyPause = SettingsMenuJson.Parse(
                "{\"pages\": [{\"page\": \"Pause\", \"items\": [{\"id\": \"go\", \"labelKey\": \"menu.go\", \"kind\": \"Resume\"}]}]}", _source);

            Assert.That(empty.TimeMode, Is.EqualTo(SettingsMenuSpec.DefaultTimeMode));
            Assert.That(empty.SuspendMaps, Is.Empty);
            Assert.That(empty.KeepEnabled, Is.Empty);
            // Unity の .NET には Enum.GetValues<TEnum>() が無いので、dotnet でだけ出る CA2263 を止める
#pragma warning disable CA2263
            foreach (SettingsMenuPage page in Enum.GetValues(typeof(SettingsMenuPage)))
#pragma warning restore CA2263
            {
                Assert.That(Ids(empty.PageOf(page)), Is.EqualTo(Ids(SettingsMenuSpec.DefaultPage(page))));
            }

            Assert.That(Ids(onlyPause.PageOf(SettingsMenuPage.Pause)), Is.EqualTo(_go));
            Assert.That(Ids(onlyPause.PageOf(SettingsMenuPage.Controls)), Is.EqualTo(Ids(SettingsMenuSpec.DefaultPage(SettingsMenuPage.Controls))));
        }

        [Test]
        public void ControlStepsDefaultPerValue()
        {
            var spec = SettingsMenuJson.Parse(
                "{\"pages\": [{\"page\": \"Controls\", \"items\": [" +
                "{\"id\": \"fov\", \"labelKey\": \"menu.fov\", \"kind\": \"Control\", \"target\": \"FieldOfView\"}," +
                "{\"id\": \"text\", \"labelKey\": \"menu.text\", \"kind\": \"Accessibility\", \"target\": \"TextScale\"}," +
                "{\"id\": \"invert\", \"labelKey\": \"menu.invert\", \"kind\": \"Toggle\", \"target\": \"InvertLookY\"}," +
                "{\"id\": \"keys\", \"labelKey\": \"menu.keys\", \"kind\": \"Open\", \"target\": \"Bindings\"}," +
                "{\"id\": \"toTitle\", \"labelKey\": \"menu.toTitle\", \"kind\": \"Command\"}]}]}",
                _source);

            var items = spec.PageOf(SettingsMenuPage.Controls).Items;
            Assert.That(items[0].Control, Is.EqualTo(ControlValue.FieldOfView));
            Assert.That(items[0].Step, Is.EqualTo(SettingsMenuSpec.DefaultStepOf(ControlValue.FieldOfView)));
            Assert.That(items[1].AccessibilityValue, Is.EqualTo(AccessibilityValue.TextScale));
            Assert.That(items[1].Step, Is.EqualTo(SettingsMenuSpec.DefaultAccessibilityStep));
            Assert.That(items[2].ToggleValue, Is.EqualTo(SettingsMenuToggle.InvertLookY));
            Assert.That(items[3].Page, Is.EqualTo(SettingsMenuPage.Bindings));
            Assert.That(items[4].Kind, Is.EqualTo(SettingsMenuItemKind.Command));
        }

        [Test]
        public void OnlyTheCommandsMarkedIrreversibleAskFirst()
        {
            var spec = SettingsMenuJson.Parse(Page(
                "{\"id\": \"toTitle\", \"labelKey\": \"menu.toTitle\", \"kind\": \"Command\", \"irreversible\": true}," +
                "{\"id\": \"photo\", \"labelKey\": \"menu.photo\", \"kind\": \"Command\", \"irreversible\": false}," +
                "{\"id\": \"help\", \"labelKey\": \"menu.help\", \"kind\": \"Command\"}"), _source);

            var items = spec.PageOf(SettingsMenuPage.Pause).Items;
            Assert.That(items[0].Irreversible, Is.True);
            Assert.That(items[1].Irreversible, Is.False);
            Assert.That(items[2].Irreversible, Is.False, "leaving the mark out runs the command at once, as before");
        }

        [Test]
        public void TheIrreversibleMarkIsOnlyForCommands()
        {
            Assert.That(
                Reject(Page("{\"id\": \"a\", \"labelKey\": \"k\", \"kind\": \"Resume\", \"irreversible\": true}")).Item,
                Is.EqualTo("pages[0].items[0].irreversible"));
            Assert.That(
                Reject(Page("{\"id\": \"a\", \"labelKey\": \"k\", \"kind\": \"Volume\", \"target\": \"Master\", \"irreversible\": false}")).Item,
                Is.EqualTo("pages[0].items[0].irreversible"));
            Assert.That(
                Reject(Page("{\"id\": \"a\", \"labelKey\": \"k\", \"kind\": \"Command\", \"irreversible\": \"yes\"}")).Item,
                Is.EqualTo("pages[0].items[0].irreversible"));
        }

        [Test]
        public void ABadItemNamesWhereItIs()
        {
            Assert.That(Reject(Page("{\"id\": \"a\", \"labelKey\": \"k\", \"kind\": \"Resume\", \"step\": 2}")).Item, Is.EqualTo("pages[0].items[0].step"));
            Assert.That(Reject(Page("{\"id\": \"a\", \"labelKey\": \"k\", \"kind\": \"Back\", \"target\": \"Pause\"}")).Item, Is.EqualTo("pages[0].items[0].target"));
            Assert.That(Reject(Page("{\"id\": \"a\", \"labelKey\": \"k\", \"kind\": \"Volume\", \"target\": \"Master\", \"step\": 0}")).Item, Is.EqualTo("pages[0].items[0].step"));
            Assert.That(Reject(Page("{\"id\": \"a\", \"labelKey\": \"k\", \"kind\": \"Volume\"}")).Item, Is.EqualTo("pages[0].items[0].target"));
            Assert.That(Reject(Page("{\"id\": \"a\", \"labelKey\": \"k\", \"kind\": \"Volume\", \"target\": \"Loud\"}")).Item, Is.EqualTo("pages[0].items[0].target"));
            Assert.That(Reject(Page("{\"id\": \"a\", \"labelKey\": \"k\", \"kind\": \"Jump\"}")).Item, Is.EqualTo("pages[0].items[0].kind"));
            Assert.That(Reject(Page("{\"id\": \"a\", \"labelKey\": \"k\", \"kind\": \"Binding\"}")).Item, Is.EqualTo("pages[0].items[0].kind"));
            Assert.That(Reject(Page("{\"id\": \"a\", \"kind\": \"Back\"}")).Item, Is.EqualTo("pages[0].items[0].labelKey"));
            Assert.That(Reject(Page("{\"id\": \"a b\", \"labelKey\": \"k\", \"kind\": \"Back\"}")).Item, Is.EqualTo("pages[0].items[0].id"));
            Assert.That(Reject(Page("{\"id\": \"a\", \"labelKey\": \"k\", \"kind\": \"Back\", \"color\": \"red\"}")).Item, Is.EqualTo("pages[0].items[0].color"));
        }

        [Test]
        public void TheSameIdTwiceOnAPageIsRefusedAtTheSecond()
        {
            var e = Reject(Page(
                "{\"id\": \"a\", \"labelKey\": \"k\", \"kind\": \"Back\"}, {\"id\": \"a\", \"labelKey\": \"k2\", \"kind\": \"Resume\"}"));

            Assert.That(e.Item, Is.EqualTo("pages[0].items[1].id"));
        }

        [Test]
        public void APageMustBeWrittenOnceWithItsItems()
        {
            var twice = Reject(
                "{\"pages\": [{\"page\": \"Volume\", \"items\": []}, {\"page\": \"Volume\", \"items\": []}]}");
            var noItems = Reject("{\"pages\": [{\"page\": \"Volume\"}]}");
            var opensItself = Reject(
                "{\"pages\": [{\"page\": \"Volume\", \"items\": [{\"id\": \"a\", \"labelKey\": \"k\", \"kind\": \"Open\", \"target\": \"Volume\"}]}]}");
            var unknownPage = Reject("{\"pages\": [{\"page\": \"Video\", \"items\": []}]}");

            Assert.That(twice.Item, Is.EqualTo("pages"));
            Assert.That(noItems.Item, Is.EqualTo("pages[0].items"));
            Assert.That(opensItself.Item, Is.EqualTo("pages[0].items"));
            Assert.That(unknownPage.Item, Is.EqualTo("pages[0].page"));
        }

        [Test]
        public void TheTopLevelIsChecked()
        {
            Assert.That(Reject("{\"timeMode\": \"Slow\"}").Item, Is.EqualTo("timeMode"));
            Assert.That(Reject("{\"keepEnabled\": [\"Hero/Pause\", \"Hero/Pause\"]}").Item, Is.EqualTo("keepEnabled"));
            Assert.That(Reject("{\"menu\": []}").Item, Is.EqualTo("menu"));
            Assert.Throws<TuningJsonException>(() => SettingsMenuJson.Parse("{\"pages\": ", _source));
            Assert.Throws<ArgumentNullException>(() => SettingsMenuJson.Parse(null, _source));
        }

        [Test]
        public void TheNamesStayAsWritten()
        {
            Assert.That(SettingsMenuJson.ResourcePath, Is.EqualTo("Tuning/settings-menu"));
            Assert.That(SettingsMenuJson.ItemNames, Is.EqualTo(_itemNames));
            Assert.That(SettingsMenuJson.EntryItemNames, Is.EqualTo(_entryItemNames));
        }

        private static string Page(string items)
        {
            return "{\"pages\": [{\"page\": \"Pause\", \"items\": [" + items + "]}]}";
        }

        private static TuningJsonException Reject(string json)
        {
            return Assert.Throws<TuningJsonException>(() => SettingsMenuJson.Parse(json, _source));
        }

        private static string[] Ids(SettingsMenuPageSpec page)
        {
            var ids = new string[page.Items.Count];
            for (var i = 0; i < ids.Length; i++)
            {
                ids[i] = page.Items[i].Id;
            }

            return ids;
        }
    }
}
