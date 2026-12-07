using System;
using System.Collections.Generic;
using GameKit.Navigation;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed class CellRouteTests
    {
        private static readonly string[] _wallAcross = { ".#.", ".#.", ".#." };
        private static readonly string[] _oneRow = { "..." };
        private static readonly string[] _open = { "...", "...", "..." };
        private static readonly string[] _cornerWall = { ".#", ".." };
        private static readonly string[] _wallWithGap = { ".#.", ".#.", "..." };

        [Test]
        public void AnOpenDiagonalIsTakenInOneStep()
        {
            var path = Find(_open, new Cell(0, 0), new Cell(2, 2));

            Assert.That(path, Is.EqualTo(new[] { new Cell(1, 1), new Cell(2, 2) }));
        }

        [Test]
        public void TheWayDoesNotCutACorner()
        {
            var path = Find(_cornerWall, new Cell(0, 0), new Cell(1, 1));

            Assert.That(path, Is.EqualTo(new[] { new Cell(0, 1), new Cell(1, 1) }));
        }

        [Test]
        public void TheWayGoesAroundAWall()
        {
            var path = Find(_wallWithGap, new Cell(0, 0), new Cell(2, 0));

            Assert.That(path, Is.EqualTo(new[]
            {
                new Cell(0, 1), new Cell(0, 2), new Cell(1, 2), new Cell(2, 2), new Cell(2, 1), new Cell(2, 0),
            }));
        }

        [Test]
        public void AWallAcrossTheGridLeavesNoWay()
        {
            Assert.That(Find(_wallAcross, new Cell(0, 0), new Cell(2, 0)), Is.Null);
        }

        [Test]
        public void StartingOnTheGoalNeedsNoStep()
        {
            var path = Find(_oneRow, new Cell(1, 0), new Cell(1, 0));

            Assert.That(path, Is.Empty);
        }

        [Test]
        public void AStartOffTheGridHasNoWay()
        {
            Assert.That(Find(_oneRow, new Cell(-1, 0), new Cell(1, 0)), Is.Null);
        }

        [Test]
        public void TheNearestGoalIsReachedFirst()
        {
            var goals = new HashSet<Cell> { new Cell(4, 0), new Cell(1, 0) };

            var path = CellRoute.Find(5, 1, new Cell(0, 0), _ => true, goals.Contains);

            Assert.That(path, Is.EqualTo(new[] { new Cell(1, 0) }));
        }

        [Test]
        public void BesideIsTheOpenRingAroundTheRectangle()
        {
            var shut = new Cell(1, 1);
            var beside = CellRoute.Beside(new Cell(2, 2), 2, 1, cell => cell != shut);

            Assert.That(beside(new Cell(2, 1)), Is.True, "the edge above");
            Assert.That(beside(new Cell(4, 3)), Is.True, "the corner below right");
            Assert.That(beside(new Cell(1, 2)), Is.True, "the edge on the left");
            Assert.That(beside(shut), Is.False, "a closed cell");
            Assert.That(beside(new Cell(2, 2)), Is.False, "a cell of the rectangle");
            Assert.That(beside(new Cell(3, 2)), Is.False, "a cell of the rectangle");
            Assert.That(beside(new Cell(5, 2)), Is.False, "two cells away");
            Assert.That(beside(new Cell(0, 2)), Is.False, "two cells away");
        }

        [Test]
        public void TheWayEndsBesideABuilding()
        {
            // B の 2x1 の隣まで、B を通らずに歩く。
            var rows = new[] { ".....", "..BB.", "....." };
            bool Open(Cell cell) => rows[cell.Y][cell.X] == '.';

            var path = CellRoute.Find(5, 3, new Cell(0, 1), Open, CellRoute.Beside(new Cell(2, 1), 2, 1, Open));

            Assert.That(path, Is.EqualTo(new[] { new Cell(1, 1) }));
        }

        [Test]
        public void RejectsBadArguments()
        {
            Func<Cell, bool> yes = _ => true;

            Assert.Throws<ArgumentOutOfRangeException>(() => CellRoute.Find(0, 1, new Cell(0, 0), yes, yes));
            Assert.Throws<ArgumentOutOfRangeException>(() => CellRoute.Find(1, 0, new Cell(0, 0), yes, yes));
            Assert.Throws<ArgumentNullException>(() => CellRoute.Find(1, 1, new Cell(0, 0), null, yes));
            Assert.Throws<ArgumentNullException>(() => CellRoute.Find(1, 1, new Cell(0, 0), yes, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => CellRoute.Beside(new Cell(0, 0), 0, 1, yes));
            Assert.Throws<ArgumentOutOfRangeException>(() => CellRoute.Beside(new Cell(0, 0), 1, 0, yes));
            Assert.Throws<ArgumentNullException>(() => CellRoute.Beside(new Cell(0, 0), 1, 1, null));
        }

        // '#' は通れないマス。
        private static List<Cell> Find(string[] rows, Cell start, Cell goal)
        {
            return CellRoute.Find(rows[0].Length, rows.Length, start, cell => rows[cell.Y][cell.X] != '#', cell => cell == goal);
        }
    }
}
