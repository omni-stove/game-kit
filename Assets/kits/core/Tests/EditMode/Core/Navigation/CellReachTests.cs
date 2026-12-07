using System;
using System.Collections.Generic;
using GameKit.Navigation;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed class CellReachTests
    {
        private static readonly string[] _costRows = { "131", "111" };
        private static readonly string[] _openRow = { "..." };
        private static readonly string[] _openSquare = { "...", "...", "..." };
        private static readonly string[] _detourRows = { ".9.", "..." };
        private static readonly string[] _wallRow = { ".#.." };
        private static readonly string[] _pairRow = { ".." };

        [Test]
        public void TheBudgetLimitsTheRangeByTheEnterCost()
        {
            // 1 は入るのに 1、3 は 3 かかるマス。
            var range = Find(_costRows, new Cell(0, 0), 3);

            Assert.That(range.Stops, Is.EqualTo(new[] { new Cell(0, 0), new Cell(1, 0), new Cell(0, 1), new Cell(1, 1), new Cell(2, 1) }));
            Assert.That(range.Steps[new Cell(1, 0)].Cost, Is.EqualTo(3));
            Assert.That(range.Steps[new Cell(2, 1)].Cost, Is.EqualTo(3));
            Assert.That(range.Steps.ContainsKey(new Cell(2, 0)), Is.False, "(2, 0) costs 4 by either way");
            Assert.That(range.PathTo(new Cell(2, 1)), Is.EqualTo(new[] { new Cell(0, 0), new Cell(0, 1), new Cell(1, 1), new Cell(2, 1) }));
        }

        [Test]
        public void TheOriginCostsNothingAndLeadsToItself()
        {
            var range = Find(_openRow, new Cell(1, 0), 0);

            Assert.That(range.Origin, Is.EqualTo(new Cell(1, 0)));
            Assert.That(range.Count, Is.EqualTo(1));
            Assert.That(range.Steps[new Cell(1, 0)].Cost, Is.EqualTo(0));
            Assert.That(range.Steps[new Cell(1, 0)].Previous, Is.EqualTo(new Cell(1, 0)));
            Assert.That(range.PathTo(new Cell(1, 0)), Is.EqualTo(new[] { new Cell(1, 0) }));
        }

        [Test]
        public void AnEqualCostTieKeepsTheCellTakenFirstInRowOrder()
        {
            var range = Find(_openSquare, new Cell(0, 0), 4);

            Assert.That(range.PathTo(new Cell(1, 1)), Is.EqualTo(new[] { new Cell(0, 0), new Cell(1, 0), new Cell(1, 1) }));
            Assert.That(range.PathTo(new Cell(2, 2)), Is.EqualTo(new[] { new Cell(0, 0), new Cell(1, 0), new Cell(2, 0), new Cell(2, 1), new Cell(2, 2) }));
        }

        [Test]
        public void TheCheapestWayIsKept()
        {
            // (2, 0) へは (1, 0) を抜けると 10、下を回ると 4 で着く。
            var range = Find(_detourRows, new Cell(0, 0), 9);

            Assert.That(range.Steps[new Cell(2, 0)].Cost, Is.EqualTo(4));
            Assert.That(range.PathTo(new Cell(2, 0)), Is.EqualTo(new[] { new Cell(0, 0), new Cell(0, 1), new Cell(1, 1), new Cell(2, 1), new Cell(2, 0) }));
            Assert.That(range.Steps[new Cell(1, 0)].Cost, Is.EqualTo(9));
        }

        [Test]
        public void ABlockedCellStopsTheWay()
        {
            var range = Find(_wallRow, new Cell(0, 0), 5);

            Assert.That(range.Stops, Is.EqualTo(new[] { new Cell(0, 0) }));
            Assert.That(range.PathTo(new Cell(2, 0)), Is.Null);
        }

        [Test]
        public void ACellThatCannotBeStoppedOnCanStillBePassed()
        {
            var range = CellReach.Find(4, 1, new Cell(0, 0), 3, _ => true, _ => 1, cell => cell != new Cell(1, 0));

            Assert.That(range.Stops, Is.EqualTo(new[] { new Cell(0, 0), new Cell(2, 0), new Cell(3, 0) }));
            Assert.That(range.CanStop(new Cell(1, 0)), Is.False);
            Assert.That(range.Steps.ContainsKey(new Cell(1, 0)), Is.True);
            Assert.That(range.PathTo(new Cell(1, 0)), Is.Null);
            Assert.That(range.PathTo(new Cell(2, 0)), Is.EqualTo(new[] { new Cell(0, 0), new Cell(1, 0), new Cell(2, 0) }));
        }

        [Test]
        public void TheOriginIsAlwaysAStop()
        {
            var range = CellReach.Find(2, 1, new Cell(0, 0), 1, _ => true, _ => 1, _ => false);

            Assert.That(range.Stops, Is.EqualTo(new[] { new Cell(0, 0) }));
        }

        [Test]
        public void CellsOffTheGridAreNeverAsked()
        {
            var asked = new List<Cell>();
            CellReach.Find(1, 1, new Cell(0, 0), 5, cell =>
            {
                asked.Add(cell);
                return true;
            }, _ => 1, _ => true);

            Assert.That(asked, Is.Empty);
        }

        [Test]
        public void ANegativeEnterCostIsRefused()
        {
            Assert.Throws<InvalidOperationException>(() => CellReach.Find(2, 1, new Cell(0, 0), 3, _ => true, _ => -1, _ => true));
        }

        [Test]
        public void ACellCostingIntMaxValueIsOutOfReach()
        {
            // (1, 0) に入ったあと (2, 0) の int.MaxValue を足すと溢れる。
            var range = CellReach.Find(3, 1, new Cell(0, 0), 5, _ => true, cell => cell == new Cell(2, 0) ? int.MaxValue : 1, _ => true);

            Assert.That(range.Stops, Is.EqualTo(new[] { new Cell(0, 0), new Cell(1, 0) }));
            Assert.That(range.Steps.ContainsKey(new Cell(2, 0)), Is.False);
        }

        [Test]
        public void RejectsBadArguments()
        {
            Func<Cell, bool> yes = _ => true;
            Func<Cell, int> one = _ => 1;

            Assert.Throws<ArgumentOutOfRangeException>(() => CellReach.Find(0, 1, new Cell(0, 0), 1, yes, one, yes));
            Assert.Throws<ArgumentOutOfRangeException>(() => CellReach.Find(1, 0, new Cell(0, 0), 1, yes, one, yes));
            Assert.Throws<ArgumentOutOfRangeException>(() => CellReach.Find(1, 1, new Cell(0, 0), -1, yes, one, yes));
            Assert.Throws<ArgumentOutOfRangeException>(() => CellReach.Find(1, 1, new Cell(1, 0), 1, yes, one, yes));
            Assert.Throws<ArgumentNullException>(() => CellReach.Find(1, 1, new Cell(0, 0), 1, null, one, yes));
            Assert.Throws<ArgumentNullException>(() => CellReach.Find(1, 1, new Cell(0, 0), 1, yes, null, yes));
            Assert.Throws<ArgumentNullException>(() => CellReach.Find(1, 1, new Cell(0, 0), 1, yes, one, null));
        }

        [Test]
        public void TheRangeCannotBeChangedFromOutside()
        {
            var range = Find(_pairRow, new Cell(0, 0), 1);

            Assert.Throws<NotSupportedException>(() => ((IDictionary<Cell, PathStep>)range.Steps).Remove(new Cell(0, 0)));
            Assert.Throws<NotSupportedException>(() => ((IList<Cell>)range.Stops).Clear());
        }

        // '#' は入れないマス、数字はそのコストのマス、ほかはコスト 1 のマス。
        private static MoveRange Find(string[] rows, Cell origin, int budget)
        {
            char At(Cell cell) => rows[cell.Y][cell.X];
            return CellReach.Find(
                rows[0].Length,
                rows.Length,
                origin,
                budget,
                cell => At(cell) != '#',
                cell => char.IsDigit(At(cell)) ? At(cell) - '0' : 1,
                _ => true);
        }
    }
}
