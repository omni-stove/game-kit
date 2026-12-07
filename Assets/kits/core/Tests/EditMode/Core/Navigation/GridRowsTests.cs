using System;
using System.Collections.Generic;
using GameKit.Navigation;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed class GridRowsTests
    {
        private static readonly string[] _oneRow = { "a" };
        private static readonly string[] _okAndUnknown = { "ab", "ac" };
        private static readonly string[] _unevenRows = { "abab", "ab" };
        private static readonly string[] _okRow = { "ab" };
        private static readonly string[] _twoRows = { "abb", "baa" };
        private static readonly string[] _emptyRow = { "" };
        private static readonly string[] _shortSecondRow = { "ab", "a" };
        private static readonly IReadOnlyDictionary<char, int> _legend = new Dictionary<char, int> { { 'a', 1 }, { 'b', 2 } };

        [Test]
        public void ReadsEachCharacterThroughTheLegend()
        {
            var grid = GridRows.Read(_twoRows, _legend, "rows");

            Assert.That(grid.Width, Is.EqualTo(3));
            Assert.That(grid.Height, Is.EqualTo(2));
            Assert.That(grid.At(new Cell(0, 0)), Is.EqualTo(1));
            Assert.That(grid.At(new Cell(2, 0)), Is.EqualTo(2));
            Assert.That(grid.At(new Cell(0, 1)), Is.EqualTo(2));
            Assert.That(grid.At(new Cell(2, 1)), Is.EqualTo(1));
            Assert.That(grid.Rows, Is.EqualTo(_twoRows));
        }

        [Test]
        public void RejectsANullRowAtItsIndex()
        {
            AssertRejected(new[] { "ab", null }, "rows must not contain null", "rows[1]");
        }

        [Test]
        public void RejectsNoRows()
        {
            AssertRejected(Array.Empty<string>(), "rows must list at least one row", "rows");
        }

        [Test]
        public void RejectsAnEmptyFirstRow()
        {
            AssertRejected(_emptyRow, "rows[0] must not be empty", "rows[0]");
        }

        [Test]
        public void RejectsARowOfAnotherWidth()
        {
            AssertRejected(_shortSecondRow, "rows[1] is 1 cells wide, but rows[0] is 2; every row must be as wide", "rows[1]");
        }

        [Test]
        public void RejectsACharacterMissingFromTheLegend()
        {
            AssertRejected(_okAndUnknown, "rows[1] has 'c' at x 1, which is not in the legend (a, b)", "rows[1]");
        }

        [Test]
        public void NamesTheRowsAsTheCallerDoes()
        {
            var e = Assert.Throws<ArgumentException>(() => GridRows.Read(_shortSecondRow, _legend, "maps[2].rows"));

            Assert.That(e.ParamName, Is.EqualTo("maps[2].rows[1]"));
            Assert.That(e.Message, Does.StartWith("maps[2].rows[1] is 1 cells wide, but maps[2].rows[0] is 2"));
        }

        [Test]
        public void TryReadDescribesTheProblemWithoutText()
        {
            var read = GridRows.TryRead(_okAndUnknown, _legend, out var grid, out var problem);

            Assert.That(read, Is.False);
            Assert.That(grid, Is.Null);
            Assert.That(problem.Kind, Is.EqualTo(GridRowsProblemKind.UnknownSymbol));
            Assert.That(problem.Row, Is.EqualTo(1));
            Assert.That(problem.Column, Is.EqualTo(1));
            Assert.That(problem.Width, Is.EqualTo(2));
            Assert.That(problem.Symbol, Is.EqualTo('c'));
            Assert.That(problem.Symbols, Is.EqualTo("a, b"));
        }

        [Test]
        public void TryReadGivesTheWidthsOfAnUnevenRow()
        {
            GridRows.TryRead(_unevenRows, _legend, out _, out var problem);

            Assert.That(problem.Kind, Is.EqualTo(GridRowsProblemKind.UnevenRow));
            Assert.That(problem.Row, Is.EqualTo(1));
            Assert.That(problem.Width, Is.EqualTo(4));
            Assert.That(problem.RowWidth, Is.EqualTo(2));
        }

        [Test]
        public void TryReadGivesTheFirstWidthWithANullRow()
        {
            GridRows.TryRead(new[] { "abb", null }, _legend, out _, out var problem);

            Assert.That(problem.Kind, Is.EqualTo(GridRowsProblemKind.NullRow));
            Assert.That(problem.Row, Is.EqualTo(1));
            Assert.That(problem.Width, Is.EqualTo(3));
        }

        [Test]
        public void TryReadTakesNullRowsAsNoRows()
        {
            GridRows.TryRead(null, _legend, out _, out var problem);

            Assert.That(problem.Kind, Is.EqualTo(GridRowsProblemKind.NoRows));
        }

        [Test]
        public void TryReadSucceedsWithNoProblem()
        {
            var read = GridRows.TryRead(_okRow, _legend, out var grid, out var problem);

            Assert.That(read, Is.True);
            Assert.That(grid.Width, Is.EqualTo(2));
            Assert.That(problem.Kind, Is.EqualTo(GridRowsProblemKind.None));
            Assert.Throws<InvalidOperationException>(() => problem.ToException("rows"));
        }

        [Test]
        public void RejectsANullLegend()
        {
            Assert.Throws<ArgumentNullException>(() => GridRows.Read<int>(_oneRow, null, "rows"));
        }

        [Test]
        public void ReadIdLegendTrimsTheIds()
        {
            var legend = GridRows.ReadIdLegend(new Dictionary<char, string> { { '.', " ground " }, { '#', "rock" } }, "legend", "terrain id");

            Assert.That(legend['.'], Is.EqualTo("ground"));
            Assert.That(legend['#'], Is.EqualTo("rock"));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        public void ReadIdLegendRejectsABlankId(string id)
        {
            var e = Assert.Throws<ArgumentException>(
                () => GridRows.ReadIdLegend(new Dictionary<char, string> { { 'x', id } }, "legend", "terrain id"));

            Assert.That(e.ParamName, Is.EqualTo("legend.x"));
            Assert.That(e.Message, Does.StartWith("legend 'x' must name a terrain id"));
        }

        [Test]
        public void PathsNameTheItem()
        {
            Assert.That(GridRows.ElementPath("units", 2), Is.EqualTo("units[2]"));
            Assert.That(GridRows.LegendPath("legend", '#'), Is.EqualTo("legend.#"));
        }

        private static void AssertRejected(string[] rows, string message, string paramName)
        {
            var e = Assert.Throws<ArgumentException>(() => GridRows.Read(rows, _legend, "rows"));

            Assert.That(e.ParamName, Is.EqualTo(paramName));
            Assert.That(e.Message, Does.StartWith(message));
        }
    }
}
