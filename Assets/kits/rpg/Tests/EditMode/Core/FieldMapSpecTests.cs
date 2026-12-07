using System;
using NUnit.Framework;

namespace Rpg.Core.Tests
{
    public sealed class FieldMapSpecTests
    {
        private static readonly FieldTileSpec[] _legend = { new FieldTileSpec("#", false), new FieldTileSpec(".") };

        private static readonly string[] _cave = { "#..", "..#" };
        private static readonly string[] _emptyRow = { "" };
        private static readonly string[] _nullRow = { null };
        private static readonly string[] _narrowSecondRow = { "#.", "#" };
        private static readonly string[] _nullSecondRow = { "#.", null };
        private static readonly string[] _unknownSymbol = { "#.", "#?" };

        [Test]
        public void ReadsTheRowsThroughTheLegend()
        {
            var map = new FieldMapSpec("cave", _cave, _legend);

            Assert.That(map.Width, Is.EqualTo(3));
            Assert.That(map.Height, Is.EqualTo(2));
            Assert.That(map.TileAt(0, 0).Passable, Is.False);
            Assert.That(map.TileAt(1, 0).Passable, Is.True);
            Assert.That(map.TileAt(2, 1).Symbol, Is.EqualTo('#'));
            Assert.That(map.TileAt(3, 0), Is.Null);
            Assert.That(map.Rows, Is.EqualTo(_cave));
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
            AssertRejected(_emptyRow, "rows must not have an empty row");
            AssertRejected(_nullRow, "rows must not have an empty row");
        }

        [Test]
        public void RejectsARowOfAnotherWidth()
        {
            AssertRejected(_narrowSecondRow, "rows row 1 has 1 characters, but the first row has 2");
            AssertRejected(_nullSecondRow, "rows row 1 has 0 characters, but the first row has 2");
        }

        [Test]
        public void RejectsASymbolMissingFromTheLegend()
        {
            AssertRejected(_unknownSymbol, "rows row 1 column 1 uses the symbol '?', which is not in the legend");
        }

        private static void AssertRejected(string[] rows, string message)
        {
            var e = Assert.Throws<ArgumentException>(() => new FieldMapSpec("cave", rows, _legend));

            Assert.That(e.ParamName, Is.EqualTo("rows"));
            Assert.That(e.Message, Does.StartWith(message));
        }
    }
}
