using System;
using GameKit.Navigation;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed class CellGridTests
    {
        private static readonly int[] _sixCells = { 0, 1, 2, 10, 11, 12 };
        private static readonly int[] _twoCells = { 1, 2 };
        private static readonly int[] _threeCells = { 1, 2, 3 };
        private static readonly bool[] _openAndShut = { true, false };
        private static readonly string[] _oneRow = { "ab" };
        private static readonly string[] _twoRows = { "ab", "cd" };
        private static readonly string[] _fourValues = { "a", "b", "c", "d" };

        [Test]
        public void CellsAreStoredRowByRow()
        {
            var grid = new CellGrid<int>(3, 2, null, _sixCells);

            Assert.That(grid.Width, Is.EqualTo(3));
            Assert.That(grid.Height, Is.EqualTo(2));
            Assert.That(grid.At(new Cell(2, 0)), Is.EqualTo(2));
            Assert.That(grid.At(new Cell(1, 1)), Is.EqualTo(11));
            Assert.That(grid.Rows, Is.Empty);
        }

        [Test]
        public void TheGridKeepsItsOwnCopies()
        {
            var cells = new[] { 1, 2 };
            var rows = new[] { "ab" };
            var grid = new CellGrid<int>(2, 1, rows, cells);

            cells[0] = 9;
            rows[0] = "zz";

            Assert.That(grid.At(new Cell(0, 0)), Is.EqualTo(1));
            Assert.That(grid.Rows, Is.EqualTo(_oneRow));
        }

        [TestCase(-1, 0)]
        [TestCase(0, -1)]
        [TestCase(2, 0)]
        [TestCase(0, 1)]
        public void ContainsOnlyCellsOnTheGrid(int x, int y)
        {
            var grid = new CellGrid<int>(2, 1, null, _twoCells);

            Assert.That(grid.Contains(new Cell(x, y)), Is.False);
            Assert.Throws<ArgumentOutOfRangeException>(() => grid.At(new Cell(x, y)));
            Assert.That(grid.Is(new Cell(x, y), _ => true), Is.False, "a cell off the grid never matches");
        }

        [Test]
        public void IsAsksThePredicateAboutTheCell()
        {
            var grid = new CellGrid<bool>(2, 1, null, _openAndShut);

            Assert.That(grid.Is(new Cell(0, 0), open => open), Is.True);
            Assert.That(grid.Is(new Cell(1, 0), open => open), Is.False);
        }

        [Test]
        public void SelectMapsEveryCellAndKeepsTheRows()
        {
            var grid = new CellGrid<string>(2, 2, _twoRows, _fourValues);

            var mapped = grid.Select((value, cell) => value + cell.X + cell.Y);

            Assert.That(mapped.At(new Cell(0, 0)), Is.EqualTo("a00"));
            Assert.That(mapped.At(new Cell(1, 0)), Is.EqualTo("b10"));
            Assert.That(mapped.At(new Cell(0, 1)), Is.EqualTo("c01"));
            Assert.That(mapped.At(new Cell(1, 1)), Is.EqualTo("d11"));
            Assert.That(mapped.Rows, Is.EqualTo(_twoRows));
        }

        [Test]
        public void RejectsASizeThatDoesNotMatchTheCells()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new CellGrid<int>(0, 1, null, Array.Empty<int>()));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CellGrid<int>(1, 0, null, Array.Empty<int>()));
            Assert.Throws<ArgumentNullException>(() => new CellGrid<int>(1, 1, null, null));
            Assert.Throws<ArgumentException>(() => new CellGrid<int>(2, 2, null, _threeCells));
        }
    }
}
