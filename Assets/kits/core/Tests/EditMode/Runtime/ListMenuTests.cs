using System;
using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class ListMenuTests
    {
        private GameObject _host;

        [SetUp]
        public void SetUp()
        {
            _host = new GameObject("ListMenuTests");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_host);
        }

        [Test]
        public void ARowDefaultsToNoValueAndEnabled()
        {
            var row = new ListMenuRow("Potion");

            Assert.That(row.Label, Is.EqualTo("Potion"));
            Assert.That(row.Value, Is.Empty);
            Assert.That(row.Enabled, Is.True);
            Assert.That(new ListMenuRow(null, null, false).Label, Is.Empty);
            Assert.That(new ListMenuRow(null, null, false).Enabled, Is.False);
        }

        [Test]
        public void TheStateTurnsNullTextsIntoEmptyOnes()
        {
            var state = new ListMenuState(null, null, 0);

            Assert.That(state.Title, Is.Empty);
            Assert.That(state.Rows, Is.Empty);
            Assert.That(state.Message, Is.Empty);
            Assert.That(state.Detail, Is.Empty);
            Assert.That(state.Selected, Is.EqualTo(0));
        }

        [Test]
        public void TheStateKeepsItsRowsWhenTheGivenListChanges()
        {
            var rows = new List<ListMenuRow> { new ListMenuRow("a"), new ListMenuRow("b", "3", false) };

            var state = new ListMenuState("Items", rows, 1, "Saved.", "Heals a little.");
            rows.Clear();

            Assert.That(state.Title, Is.EqualTo("Items"));
            Assert.That(state.Rows, Has.Count.EqualTo(2));
            Assert.That(state.Rows[1].Label, Is.EqualTo("b"));
            Assert.That(state.Rows[1].Value, Is.EqualTo("3"));
            Assert.That(state.Rows[1].Enabled, Is.False);
            Assert.That(state.Selected, Is.EqualTo(1));
            Assert.That(state.Message, Is.EqualTo("Saved."));
            Assert.That(state.Detail, Is.EqualTo("Heals a little."));
        }

        [Test]
        public void LookLooksTheKeysUpAndLeavesEmptyKeysEmpty()
        {
            var text = Table(("menu.title", "Title"), ("menu.saved", "Saved."), ("menu.detail", "Detail"));

            var state = ListMenuState.Look(text, "menu.title", new[] { new ListMenuRow("1: -") }, 0, "menu.saved", "menu.detail");
            var bare = ListMenuState.Look(text, string.Empty, Array.Empty<ListMenuRow>(), -1);

            Assert.That(state.Title, Is.EqualTo("Title"));
            Assert.That(state.Message, Is.EqualTo("Saved."));
            Assert.That(state.Detail, Is.EqualTo("Detail"));
            Assert.That(state.Rows[0].Label, Is.EqualTo("1: -"), "the rows are taken as they are");
            Assert.That(bare.Title, Is.Empty);
            Assert.That(bare.Message, Is.Empty);
            Assert.That(bare.Detail, Is.Empty);
            Assert.That(bare.Selected, Is.EqualTo(-1));
        }

        [Test]
        public void WithoutATableLookShowsTheKeys()
        {
            var state = ListMenuState.Look(new TextLookup(null), "menu.title", null, 0, "menu.saved");

            Assert.That(state.Title, Is.EqualTo("menu.title"));
            Assert.That(state.Message, Is.EqualTo("menu.saved"));
        }

        [Test]
        public void LabelRowsLooksUpEveryKey()
        {
            var rows = ListMenuState.LabelRows(Table(("row.load", "Load"), ("row.new", "New game")), new[] { "row.load", "row.new", string.Empty });

            Assert.That(rows, Has.Length.EqualTo(3));
            Assert.That(rows[0].Label, Is.EqualTo("Load"));
            Assert.That(rows[1].Label, Is.EqualTo("New game"));
            Assert.That(rows[2].Label, Is.Empty);
            Assert.That(rows[0].Enabled, Is.True);
        }

        [Test]
        public void LookAndLabelRowsRefuseMissingArguments()
        {
            Assert.Throws<ArgumentNullException>(() => ListMenuState.Look(null, "t", null, 0));
            Assert.Throws<ArgumentNullException>(() => ListMenuState.LabelRows(null, new[] { "a" }));
            Assert.Throws<ArgumentNullException>(() => ListMenuState.LabelRows(new TextLookup(null), null));
        }

        [Test]
        public void TheStandInKeepsWhatItShowsUntilHidden()
        {
            var view = _host.AddComponent<StandInListMenuView>();
            Assert.That(view.IsVisible, Is.False);
            Assert.That(view.Current, Is.Null);
            Assert.That(view.Title, Is.Empty);
            Assert.That(view.Labels, Is.Empty);
            Assert.That(view.Selected, Is.EqualTo(-1));

            view.Show(new ListMenuState("Save", new[] { new ListMenuRow("1: -"), new ListMenuRow("2: Cave", "3", false) }, 1, "Could not save.", "Slot 2"));

            Assert.That(view.IsVisible, Is.True);
            Assert.That(view.Title, Is.EqualTo("Save"));
            Assert.That(view.Labels, Is.EqualTo(new[] { "1: -", "2: Cave" }));
            Assert.That(view.Selected, Is.EqualTo(1));
            Assert.That(view.Message, Is.EqualTo("Could not save."));
            Assert.That(view.Detail, Is.EqualTo("Slot 2"));
            Assert.That(view.Current.Rows[1].Value, Is.EqualTo("3"));

            view.Hide();

            Assert.That(view.IsVisible, Is.False);
            Assert.That(view.Title, Is.EqualTo("Save"), "hiding keeps the last state");
            Assert.Throws<ArgumentNullException>(() => view.Show(null));
        }

        [Test]
        public void TheStandInStartsWithTheListLayout()
        {
            var view = _host.AddComponent<StandInListMenuView>();

            Assert.That(view.Covers, Is.False);
            Assert.That(view.WidthFraction, Is.EqualTo(0.5f));
            Assert.That(view.TopFraction, Is.EqualTo(0.1f));
            Assert.That(view.DrawDepth, Is.EqualTo(-5));
            Assert.That(view.MessageHeightPixels, Is.EqualTo(48f));
            Assert.That(view.DetailHeightPixels, Is.EqualTo(60f));
            Assert.That(view.ShadeAlpha, Is.EqualTo(0.6f));
            Assert.That(view.Drawer, Is.Not.Null);
        }

        [Test]
        public void AListShowsNamesWithoutTheirRuby()
        {
            var state = new ListMenuState("｜月村《つきむら》先生", new[] { new ListMenuRow("｜水城《みずき》", "｜書庫《しょこ》") }, 0, "｜日向《ひなた》", "｜鍵《かぎ》");

            Assert.That(state.Title, Is.EqualTo("月村先生"));
            Assert.That(state.Rows[0].Label, Is.EqualTo("水城"));
            Assert.That(state.Rows[0].Value, Is.EqualTo("書庫"));
            Assert.That(state.Message, Is.EqualTo("日向"));
            Assert.That(state.Detail, Is.EqualTo("鍵"));
        }

        [Test]
        public void TheDrawerStartsCenteredRowsWithALeftTitle()
        {
            var drawer = new StandInListDrawer();

            Assert.That(drawer.TitleHeightPixels, Is.EqualTo(28f));
            Assert.That(drawer.RowHeightPixels, Is.EqualTo(34f));
            Assert.That(drawer.GapPixels, Is.EqualTo(6f));
            Assert.That(drawer.MarkSizePixels, Is.EqualTo(10f));
            Assert.That(drawer.DisabledAlpha, Is.EqualTo(0.4f));
            Assert.That(drawer.TitleFontSize, Is.EqualTo(0));
            Assert.That(drawer.CenterTitle, Is.False);
            Assert.That(drawer.LabelsLeft, Is.False);

            drawer.TitleFontSize = -3;
            Assert.That(drawer.TitleFontSize, Is.EqualTo(0), "a negative size falls back to the skin's");
            drawer.TitleFontSize = 28;
            Assert.That(drawer.TitleFontSize, Is.EqualTo(28));
        }

        [Test]
        public void TheDrawerSkipsAnEmptyTitleAndNoRows()
        {
            var drawer = new StandInListDrawer();

            Assert.That(drawer.DrawTitle(0f, 12f, 100f, string.Empty), Is.EqualTo(12f));
            Assert.That(drawer.DrawTitle(0f, 12f, 100f, null), Is.EqualTo(12f));
            Assert.That(drawer.DrawRows(0f, 12f, 100f, null, 0), Is.EqualTo(12f));
        }

        private static TextLookup Table(params (string Key, string Text)[] entries)
        {
            var map = new Dictionary<string, string>();
            foreach (var (key, text) in entries)
            {
                map[key] = text;
            }

            var table = new StringTable(map);
            return new TextLookup(() => table);
        }
    }
}
