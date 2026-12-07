using System;
using NUnit.Framework;

namespace Rpg.Core.Tests
{
    public sealed class FieldMapSpecTests
    {
        private static readonly FieldTileSpec[] _legend = { new FieldTileSpec("#", false), new FieldTileSpec(".") };

        [Test]
        public void ReadsTheRowsThroughTheLegend()
        {
            var map = new FieldMapSpec("cave", new[] { "#..", "..#" }, _legend);

            Assert.That(map.Width, Is.EqualTo(3));
            Assert.That(map.Height, Is.EqualTo(2));
            Assert.That(map.TileAt(0, 0).Passable, Is.False);
            Assert.That(map.TileAt(1, 0).Passable, Is.True);
            Assert.That(map.TileAt(2, 1).Symbol, Is.EqualTo('#'));
            Assert.That(map.TileAt(3, 0), Is.Null);
            Assert.That(map.Rows, Is.EqualTo(new[] { "#..", "..#" }));
        }

        [Test]
        public void RejectsNoRows()
        {
            AssertRejected(Array.Empty<string>(), "rows must have at least one row");
            AssertRejected(null, "rows must have at least one row");
        }

        [Test]
        public void RejectsAnEmptyFirstRow()
        {
            AssertRejected(new[] { "" }, "rows must not have an empty row");
            AssertRejected(new string[] { null }, "rows must not have an empty row");
        }

        [Test]
        public void RejectsARowOfAnotherWidth()
        {
            AssertRejected(new[] { "#.", "#" }, "rows row 1 has 1 characters, but the first row has 2");
            AssertRejected(new[] { "#.", null }, "rows row 1 has 0 characters, but the first row has 2");
        }

        [Test]
        public void RejectsASymbolMissingFromTheLegend()
        {
            AssertRejected(new[] { "#.", "#?" }, "rows row 1 column 1 uses the symbol '?', which is not in the legend");
        }

        private static void AssertRejected(string[] rows, string message)
        {
            var e = Assert.Throws<ArgumentException>(() => new FieldMapSpec("cave", rows, _legend));

            Assert.That(e.ParamName, Is.EqualTo("rows"));
            Assert.That(e.Message, Does.StartWith(message));
        }
    }
}
