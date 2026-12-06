using System;
using NUnit.Framework;

namespace Platformer.Core.Tests
{
    public sealed class TileTextTests
    {
        [Test]
        public void TheFirstRowIsTheTopOfTheGrid()
        {
            var grid = TileText.Parse(TestContent.Of("#-", "^."), 2f);

            Assert.That(grid.Columns, Is.EqualTo(2));
            Assert.That(grid.Rows, Is.EqualTo(2));
            Assert.That(grid.TileSize, Is.EqualTo(2f));
            Assert.That(grid[0, 1], Is.EqualTo(Tile.Solid));
            Assert.That(grid[1, 1], Is.EqualTo(Tile.Platform));
            Assert.That(grid[0, 0], Is.EqualTo(Tile.Spike));
            Assert.That(grid[1, 0], Is.EqualTo(Tile.Empty));
        }

        [Test]
        public void RowsOfDifferentWidthsAreRefused()
        {
            var e = Assert.Throws<ArgumentException>(() => TileText.Parse(TestContent.Of("###", "##")));

            Assert.That(e.Message, Does.Contain("row 1"));
        }

        [Test]
        public void AnUnknownTileIsRefusedWithItsPlace()
        {
            var e = Assert.Throws<ArgumentException>(() => TileText.Parse(TestContent.Of("##", "#x")));

            Assert.That(e.Message, Does.Contain("row 1 column 1"));
            Assert.That(e.Message, Does.Contain("'x'"));
        }

        [Test]
        public void EmptyTilesAreRefused()
        {
            Assert.Throws<ArgumentNullException>(() => TileText.Parse(null));
            Assert.Throws<ArgumentException>(() => TileText.Parse(Array.Empty<string>()));
            Assert.Throws<ArgumentException>(() => TileText.Parse(TestContent.Of(string.Empty)));
        }
    }
}
