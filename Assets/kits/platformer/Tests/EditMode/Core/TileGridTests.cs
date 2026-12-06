using System;
using NUnit.Framework;

namespace Platformer.Core.Tests
{
    public sealed class TileGridTests
    {
        [Test]
        public void AFreshGridIsEmpty()
        {
            var grid = new TileGrid(3, 2);

            Assert.That(grid[0, 0], Is.EqualTo(Tile.Empty));
            Assert.That(grid[2, 1], Is.EqualTo(Tile.Empty));
            Assert.That(grid.Width, Is.EqualTo(3f));
            Assert.That(grid.Height, Is.EqualTo(2f));
        }

        [Test]
        public void RowsCountUpFromTheBottom()
        {
            var grid = Grids.From(
                "..^",
                "#--");

            Assert.That(grid[0, 0], Is.EqualTo(Tile.Solid));
            Assert.That(grid[1, 0], Is.EqualTo(Tile.Platform));
            Assert.That(grid[2, 1], Is.EqualTo(Tile.Spike));
            Assert.That(grid[0, 1], Is.EqualTo(Tile.Empty));
        }

        [Test]
        public void OutsideTheGridIsEmpty()
        {
            var grid = Grids.From("###");

            Assert.That(grid[-1, 0], Is.EqualTo(Tile.Empty));
            Assert.That(grid[3, 0], Is.EqualTo(Tile.Empty));
            Assert.That(grid[0, 1], Is.EqualTo(Tile.Empty));
            Assert.That(grid[0, -1], Is.EqualTo(Tile.Empty));
        }

        [Test]
        public void SettingOutsideTheGridIsRefused()
        {
            var grid = new TileGrid(2, 2);

            Assert.Throws<ArgumentOutOfRangeException>(() => grid[2, 0] = Tile.Solid);
            Assert.Throws<ArgumentOutOfRangeException>(() => grid[0, -1] = Tile.Solid);
            Assert.Throws<ArgumentOutOfRangeException>(() => grid[0, 0] = (Tile)99);
        }

        [Test]
        public void FillCoversTheRectangle()
        {
            var grid = new TileGrid(4, 3);

            grid.Fill(1, 1, 2, 2, Tile.Solid);

            Assert.That(grid[1, 1], Is.EqualTo(Tile.Solid));
            Assert.That(grid[2, 2], Is.EqualTo(Tile.Solid));
            Assert.That(grid[0, 1], Is.EqualTo(Tile.Empty));
            Assert.That(grid[3, 2], Is.EqualTo(Tile.Empty));
            Assert.That(grid[1, 0], Is.EqualTo(Tile.Empty));
        }

        [Test]
        public void ACoordinateOnABorderBelongsToTheTileAboveIt()
        {
            var grid = new TileGrid(4, 4, 0.5f);

            Assert.That(grid.IndexOf(0f), Is.Zero);
            Assert.That(grid.IndexOf(0.49f), Is.Zero);
            Assert.That(grid.IndexOf(0.5f), Is.EqualTo(1));
            Assert.That(grid.IndexOf(-0.01f), Is.EqualTo(-1));
        }

        [TestCase(0, 1, 1f)]
        [TestCase(1, 0, 1f)]
        [TestCase(1, 1, 0f)]
        [TestCase(1, 1, -1f)]
        [TestCase(1, 1, float.NaN)]
        public void ASizeThatCannotHoldTilesIsRefused(int columns, int rows, float tileSize)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new TileGrid(columns, rows, tileSize));
        }
    }
}
