using System;
using GameKit.Navigation;
using NUnit.Framework;

namespace Tactics.Core.Tests
{
    public sealed class BoardTests
    {
        private static readonly string[] _rows = { ".f#", "..." };

        [Test]
        public void TheBoardAnswersTheTerrainOfEachCell()
        {
            var board = Board();

            Assert.That(board.Width, Is.EqualTo(3));
            Assert.That(board.Height, Is.EqualTo(2));
            Assert.That(board.TerrainAt(new Cell(1, 0)).Id, Is.EqualTo(TestContent.ForestId));
            Assert.That(board.MoveCost(new Cell(0, 0)), Is.EqualTo(1));
            Assert.That(board.MoveCost(new Cell(1, 0)), Is.EqualTo(2));
            Assert.That(board.IsPassable(new Cell(1, 0)), Is.True);
            Assert.That(board.IsPassable(new Cell(2, 0)), Is.False, "a wall cannot be passed");
        }

        [TestCase(-1, 0)]
        [TestCase(3, 0)]
        [TestCase(0, -1)]
        [TestCase(0, 2)]
        public void ACellOutsideTheBoardCannotBePassed(int x, int y)
        {
            var board = Board();
            var cell = new Cell(x, y);

            Assert.That(board.Contains(cell), Is.False);
            Assert.That(board.IsPassable(cell), Is.False);
            Assert.Throws<ArgumentOutOfRangeException>(() => board.TerrainAt(cell));
            Assert.Throws<ArgumentOutOfRangeException>(() => board.MoveCost(cell));
        }

        [Test]
        public void TheBoardRefusesTerrainMissingFromTheCatalog()
        {
            var map = new MapSpec(_rows, TestContent.Legend, Array.Empty<Placement>());
            var plainOnly = new TerrainCatalog(new[] { new TerrainSpec(TestContent.PlainId) });

            Assert.Throws<ArgumentException>(() => new Board(map, plainOnly));
        }

        private static Board Board()
        {
            var map = new MapSpec(_rows, TestContent.Legend, Array.Empty<Placement>());
            return new Board(map, TestContent.Terrain);
        }
    }
}
