using System;
using NUnit.Framework;

namespace Tactics.Core.Tests
{
    public sealed class TacticsBoardTests
    {
        private static readonly string[] _rows = { ".f#", "..." };

        [Test]
        public void TheBoardAnswersTheTerrainOfEachCell()
        {
            var board = Board();

            Assert.That(board.Width, Is.EqualTo(3));
            Assert.That(board.Height, Is.EqualTo(2));
            Assert.That(board.TerrainAt(new TacticsCell(1, 0)).Id, Is.EqualTo(TacticsTestContent.ForestId));
            Assert.That(board.MoveCost(new TacticsCell(0, 0)), Is.EqualTo(1));
            Assert.That(board.MoveCost(new TacticsCell(1, 0)), Is.EqualTo(2));
            Assert.That(board.IsPassable(new TacticsCell(1, 0)), Is.True);
            Assert.That(board.IsPassable(new TacticsCell(2, 0)), Is.False, "a wall cannot be passed");
        }

        [TestCase(-1, 0)]
        [TestCase(3, 0)]
        [TestCase(0, -1)]
        [TestCase(0, 2)]
        public void ACellOutsideTheBoardCannotBePassed(int x, int y)
        {
            var board = Board();
            var cell = new TacticsCell(x, y);

            Assert.That(board.Contains(cell), Is.False);
            Assert.That(board.IsPassable(cell), Is.False);
            Assert.Throws<ArgumentOutOfRangeException>(() => board.TerrainAt(cell));
            Assert.Throws<ArgumentOutOfRangeException>(() => board.MoveCost(cell));
        }

        [Test]
        public void TheBoardRefusesTerrainMissingFromTheCatalog()
        {
            var map = new TacticsMapSpec(_rows, TacticsTestContent.Legend, Array.Empty<TacticsPlacement>());
            var plainOnly = new TacticsTerrainCatalog(new[] { new TacticsTerrainSpec(TacticsTestContent.PlainId) });

            Assert.Throws<ArgumentException>(() => new TacticsBoard(map, plainOnly));
        }

        private static TacticsBoard Board()
        {
            var map = new TacticsMapSpec(_rows, TacticsTestContent.Legend, Array.Empty<TacticsPlacement>());
            return new TacticsBoard(map, TacticsTestContent.Terrain);
        }
    }
}
