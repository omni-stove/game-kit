using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class SaveMenuModelTests
    {
        private static readonly DateTime _savedAt = new DateTime(2026, 12, 7, 9, 0, 0, DateTimeKind.Utc);

        private static readonly string[] _newGameOnly = { SaveMenuModel.NewGameRow };
        private static readonly string[] _titleWithSaves = { SaveMenuModel.ContinueRow, SaveMenuModel.LoadRow, SaveMenuModel.NewGameRow };
        private static readonly string[] _systemWithSaveAndLoad = { SaveMenuModel.SaveRow, SaveMenuModel.LoadRow, SaveMenuModel.ToTitleRow };
        private static readonly string[] _systemWithoutSaves = { SaveMenuModel.ToTitleRow };
        private static readonly string[] _allSlots = { "1", "2", "3" };
        private static readonly string[] _savedSlots = { "2" };
        private static readonly string[] _toTitleOnly = { SaveMenuModel.ToTitleRow };

        private static readonly StorySaveKeySet _keys = new StorySaveKeySet(
            "test.title",
            "test.newGame",
            "test.continue",
            "test.save",
            "test.load",
            "test.toTitle",
            "test.slot",
            "test.slot.empty",
            "test.slot.broken",
            "test.cleared");

        private static readonly TextLookup _text = new TextLookup(() => new StringTable(new Dictionary<string, string>
        {
            ["test.continue"] = "Continue",
            ["test.load"] = "Load",
            ["test.newGame"] = "New Game",
            ["test.slot"] = "{0}: {1}",
            ["test.slot.empty"] = "{0}: -",
            ["map.village"] = "Village",
        }));

        [Test]
        public void TheTitleOffersOnlyANewGameUntilSomethingIsSaved()
        {
            var menu = new SaveMenuModel { Saves = ThreeSlots() };

            menu.OpenTitle();

            Assert.That(menu.Page, Is.EqualTo(SaveMenuPage.Title));
            Assert.That(menu.RowIds, Is.EqualTo(_newGameOnly));
            Assert.That(menu.Selected, Is.Zero);

            menu.Saves.Save(2, "village", "{}", _savedAt);
            menu.Refresh();

            Assert.That(menu.RowIds, Is.EqualTo(_titleWithSaves));
        }

        [Test]
        public void WithoutStorageTheTitleOffersOnlyANewGame()
        {
            var menu = new SaveMenuModel();

            menu.OpenTitle();

            Assert.That(menu.RowIds, Is.EqualTo(_newGameOnly));
        }

        [Test]
        public void TheSystemMenuShowsSaveOnlyWhileTheGameCanSave()
        {
            var canSave = true;
            var saves = ThreeSlots();
            saves.Save(1, "village", "{}", _savedAt);
            var menu = new SaveMenuModel(() => canSave) { Saves = saves };

            Assert.That(menu.Open(SaveMenuPage.System), Is.True);
            Assert.That(menu.RowIds, Is.EqualTo(_systemWithSaveAndLoad));

            canSave = false;
            menu.Close();
            menu.Open(SaveMenuPage.System);

            Assert.That(menu.RowIds, Has.None.EqualTo(SaveMenuModel.SaveRow));
        }

        [Test]
        public void WithoutStorageTheSystemMenuOnlyGoesToTheTitle()
        {
            var menu = new SaveMenuModel(() => true);

            menu.Open(SaveMenuPage.System);

            Assert.That(menu.RowIds, Is.EqualTo(_systemWithoutSaves));
        }

        [Test]
        public void MovingWrapsAroundTheRows()
        {
            var saves = ThreeSlots();
            saves.Save(1, "village", "{}", _savedAt);
            var menu = new SaveMenuModel { Saves = saves };
            menu.OpenTitle();

            Assert.That(menu.Move(-1), Is.True);
            Assert.That(menu.Selected, Is.EqualTo(2));
            menu.Move(1);
            Assert.That(menu.Selected, Is.Zero);
            Assert.That(new SaveMenuModel().Move(1), Is.False, "nothing is open");
        }

        [Test]
        public void DecidingTheTitleRowsTellsTheCallerWhatToDo()
        {
            var saves = ThreeSlots();
            saves.Save(2, "village", "{}", _savedAt);
            var menu = new SaveMenuModel { Saves = saves };
            menu.OpenTitle();

            Assert.That(menu.Decide().Action, Is.EqualTo(SaveMenuAction.Continue));

            menu.Move(2);
            Assert.That(menu.Decide().Action, Is.EqualTo(SaveMenuAction.NewGame));

            menu.Move(-1);
            Assert.That(menu.Decide().Action, Is.EqualTo(SaveMenuAction.Opened));
            Assert.That(menu.Page, Is.EqualTo(SaveMenuPage.LoadSlots));
            Assert.That(menu.Depth, Is.EqualTo(2));
            Assert.That(menu.RowIds, Is.EqualTo(_savedSlots), "only the saved slots can be loaded");

            var load = menu.Decide();
            Assert.That(load.Action, Is.EqualTo(SaveMenuAction.Load));
            Assert.That(load.SlotNumber, Is.EqualTo(2));
        }

        [Test]
        public void TheSaveRowOpensEverySlot()
        {
            var menu = new SaveMenuModel(() => true) { Saves = ThreeSlots() };
            menu.Open(SaveMenuPage.System);

            Assert.That(menu.Decide().Action, Is.EqualTo(SaveMenuAction.Opened));
            Assert.That(menu.Page, Is.EqualTo(SaveMenuPage.SaveSlots));
            Assert.That(menu.RowIds, Is.EqualTo(_allSlots));

            menu.Move(1);
            var save = menu.Decide();
            Assert.That(save.Action, Is.EqualTo(SaveMenuAction.Save));
            Assert.That(save.SlotNumber, Is.EqualTo(2));
        }

        [Test]
        public void TheToTitleRowAndTheEndingGoToTheTitle()
        {
            var menu = new SaveMenuModel();
            menu.Open(SaveMenuPage.System);

            Assert.That(menu.Decide().Action, Is.EqualTo(SaveMenuAction.ToTitle));

            menu.OpenEnding();

            Assert.That(menu.Page, Is.EqualTo(SaveMenuPage.Ending));
            Assert.That(menu.Depth, Is.EqualTo(1), "the ending replaces whatever was open");
            Assert.That(menu.RowIds, Is.EqualTo(_toTitleOnly));
            Assert.That(menu.Decide().Action, Is.EqualTo(SaveMenuAction.ToTitle));
        }

        [Test]
        public void BackClosesTheTopPageButNotTheTitleOrTheEnding()
        {
            var saves = ThreeSlots();
            saves.Save(1, "village", "{}", _savedAt);
            var menu = new SaveMenuModel { Saves = saves };
            menu.OpenTitle();
            menu.Move(1);
            menu.Decide();

            Assert.That(menu.Back(), Is.EqualTo(SaveMenuPage.LoadSlots));
            Assert.That(menu.Page, Is.EqualTo(SaveMenuPage.Title));
            Assert.That(menu.Selected, Is.EqualTo(1), "the title keeps the row it was on");
            Assert.That(menu.Back(), Is.Null);
            Assert.That(menu.Page, Is.EqualTo(SaveMenuPage.Title));

            menu.OpenEnding();
            Assert.That(menu.Back(), Is.Null);
            Assert.That(menu.IsOpen, Is.True);

            menu.Close();
            menu.Open(SaveMenuPage.SaveSlots);
            Assert.That(menu.Back(), Is.EqualTo(SaveMenuPage.SaveSlots));
            Assert.That(menu.IsOpen, Is.False);
            Assert.That(menu.Back(), Is.Null, "nothing is open");
        }

        [Test]
        public void ClosingFromAPageClosesItAndWhatIsAboveIt()
        {
            var saves = ThreeSlots();
            saves.Save(1, "village", "{}", _savedAt);
            var menu = new SaveMenuModel { Saves = saves };
            menu.Open(SaveMenuPage.System);
            menu.Open(SaveMenuPage.LoadSlots);

            Assert.That(menu.Contains(SaveMenuPage.System), Is.True);
            Assert.That(menu.CloseFrom(SaveMenuPage.System), Is.True);
            Assert.That(menu.IsOpen, Is.False);
            Assert.That(menu.CloseFrom(SaveMenuPage.System), Is.False);

            menu.OpenTitle();
            menu.Open(SaveMenuPage.LoadSlots);
            menu.BackToRoot();

            Assert.That(menu.Page, Is.EqualTo(SaveMenuPage.Title));
            Assert.That(menu.Root, Is.EqualTo(SaveMenuPage.Title));
            Assert.That(menu.Depth, Is.EqualTo(1));
        }

        [Test]
        public void ASlotPageWithNoRowsIsNotOpened()
        {
            var menu = new SaveMenuModel { Saves = ThreeSlots() };

            Assert.That(menu.Open(SaveMenuPage.LoadSlots), Is.False);
            Assert.That(menu.IsOpen, Is.False);
            Assert.That(menu.Page, Is.Null);
            Assert.That(menu.Selected, Is.EqualTo(MenuFocus.None));
            Assert.That(menu.RowIds, Is.Empty);
            Assert.That(menu.Decide().Action, Is.EqualTo(SaveMenuAction.None));
        }

        [Test]
        public void TheRowTextsComeFromTheKeysAndTheSlots()
        {
            var saves = ThreeSlots();
            saves.Save(1, "village", "{}", _savedAt);
            var menu = new SaveMenuModel { Saves = saves };
            menu.OpenTitle();

            Assert.That(menu.RowText(0, _text, _keys, null), Is.EqualTo("Continue"));
            Assert.That(menu.RowText(2, _text, _keys, null), Is.EqualTo("New Game"));

            menu.Move(1);
            menu.Decide();

            Assert.That(menu.RowText(0, _text, _keys, id => id == "village" ? _text.Get("map.village") : null), Is.EqualTo("1: Village"));
            Assert.That(menu.RowText(0, _text, _keys, null), Is.EqualTo("1: village"), "without a name the saved id is shown");
            Assert.Throws<ArgumentOutOfRangeException>(() => menu.RowText(1, _text, _keys, null));
        }

        [Test]
        public void TheRowKeysFollowTheKeySet()
        {
            Assert.That(SaveMenuModel.RowKey(SaveMenuModel.ContinueRow, _keys), Is.EqualTo("test.continue"));
            Assert.That(SaveMenuModel.RowKey(SaveMenuModel.NewGameRow, _keys), Is.EqualTo("test.newGame"));
            Assert.That(SaveMenuModel.RowKey(SaveMenuModel.SaveRow, _keys), Is.EqualTo("test.save"));
            Assert.That(SaveMenuModel.RowKey(SaveMenuModel.LoadRow, _keys), Is.EqualTo("test.load"));
            Assert.That(SaveMenuModel.RowKey(SaveMenuModel.ToTitleRow, _keys), Is.EqualTo("test.toTitle"));
            Assert.Throws<ArgumentException>(() => SaveMenuModel.RowKey("3", _keys));
            Assert.That(SaveMenuModel.IsSlotPage(SaveMenuPage.SaveSlots), Is.True);
            Assert.That(SaveMenuModel.IsSlotPage(SaveMenuPage.Title), Is.False);
        }

        private static StorySaveSlots ThreeSlots()
        {
            return new StorySaveSlots(new Storage(), StorySaveSlotJson.Parse("{\"slotCount\": 3}", "test"));
        }

        private sealed class Storage : ISaveStorage
        {
            private readonly Dictionary<string, string> _texts = new Dictionary<string, string>(StringComparer.Ordinal);

            public bool TryRead(string slot, out string text)
            {
                return _texts.TryGetValue(slot, out text);
            }

            public void Write(string slot, string text)
            {
                _texts[slot] = text;
            }

            public void Delete(string slot)
            {
                _texts.Remove(slot);
            }
        }
    }
}
