using System;
using System.Collections.Generic;
using GameKit.Navigation;
using NUnit.Framework;
using static Tactics.Core.Tests.TestContent;

namespace Tactics.Core.Tests
{
    public sealed class MoveRangeTests
    {
        // 壁に挟まれた 1 本道。(2,1) だけが森 (コスト 2)。
        private static readonly string[] _corridor =
        {
            "######",
            "..f...",
            "######",
        };

        private static readonly string[] _square =
        {
            "...",
            "...",
            "...",
        };

        private static readonly Cell _start = new Cell(0, 1);

        [Test]
        public void TheOriginIsAlwaysAStopReachedAtNoCost()
        {
            var range = Search(_corridor, _start, 0);

            Assert.That(range.Origin, Is.EqualTo(_start));
            Assert.That(range.Count, Is.EqualTo(1), "a move of 0 reaches only the origin");
            Assert.That(range.Stops, Is.EqualTo(new[] { _start }));
            Assert.That(range.CanStop(_start), Is.True);
            Assert.That(range.Steps[_start].Cost, Is.EqualTo(0));
            Assert.That(range.Steps[_start].Previous, Is.EqualTo(_start));
            Assert.That(range.PathTo(_start), Is.EqualTo(new[] { _start }));
        }

        [TestCase(1, 2)]
        [TestCase(2, 2)]
        [TestCase(3, 3)]
        [TestCase(4, 4)]
        [TestCase(6, 6)]
        [TestCase(99, 6)]
        public void TheMoveIsSpentUpToExactlyItsValue(int move, int count)
        {
            // (1,1) に 1、森の (2,1) に 1 + 2 = 3、その先は 1 ずつ。
            var range = Search(_corridor, _start, move);

            Assert.That(range.Count, Is.EqualTo(count));
        }

        [Test]
        public void ACellCostingOneMoreThanTheMoveIsLeftOut()
        {
            var range = Search(_corridor, _start, 2);

            Assert.That(range.CanStop(new Cell(1, 1)), Is.True);
            Assert.That(range.CanStop(new Cell(2, 1)), Is.False, "the forest costs 3 in total");
            Assert.That(range.Steps.ContainsKey(new Cell(2, 1)), Is.False);
            Assert.That(range.PathTo(new Cell(2, 1)), Is.Null);
        }

        [Test]
        public void CellsOutsideTheBoardOrOnAWallAreNotStops()
        {
            var range = Search(_corridor, _start, 99);

            Assert.That(range.CanStop(new Cell(-1, 1)), Is.False);
            Assert.That(range.CanStop(new Cell(6, 1)), Is.False);
            Assert.That(range.CanStop(new Cell(0, 0)), Is.False);
            Assert.That(range.PathTo(new Cell(0, 0)), Is.Null);
        }

        [Test]
        public void StopsAreListedRowByRowFromTheLeft()
        {
            var range = Search(_square, new Cell(1, 1), 1);

            Assert.That(
                range.Stops,
                Is.EqualTo(new[] { new Cell(1, 0), new Cell(0, 1), new Cell(1, 1), new Cell(2, 1), new Cell(1, 2) }));
            Assert.That(range.Count, Is.EqualTo(range.Stops.Count));
        }

        [Test]
        public void AFriendsCellIsAStepButNotAStop()
        {
            var occupied = new Dictionary<Cell, Faction> { { new Cell(1, 1), Faction.Player } };

            var range = Search(_corridor, _start, 4, occupied);

            Assert.That(range.Steps.ContainsKey(new Cell(1, 1)), Is.True);
            Assert.That(range.CanStop(new Cell(1, 1)), Is.False);
            Assert.That(range.PathTo(new Cell(1, 1)), Is.Null);
            Assert.That(
                range.PathTo(new Cell(3, 1)),
                Is.EqualTo(new[] { _start, new Cell(1, 1), new Cell(2, 1), new Cell(3, 1) }));
            Assert.That(range.Count, Is.EqualTo(3), "(0,1), (2,1) and (3,1); the friend's cell is passed through");
        }

        [Test]
        public void AFoeOfTheMoverBlocksTheCellAndEverythingBehindIt()
        {
            var occupied = new Dictionary<Cell, Faction> { { new Cell(1, 1), Faction.Player } };

            var range = Search(_corridor, _start, 99, occupied, Faction.Enemy);

            Assert.That(range.Steps.ContainsKey(new Cell(1, 1)), Is.False);
            Assert.That(range.Stops, Is.EqualTo(new[] { _start }));
        }

        [Test]
        public void ThePathRunsFromTheOriginToTheCellIncludingBoth()
        {
            var range = Search(_corridor, _start, 99);

            var path = range.PathTo(new Cell(5, 1));

            Assert.That(path, Has.Count.EqualTo(6));
            Assert.That(path[0], Is.EqualTo(_start));
            Assert.That(path[path.Count - 1], Is.EqualTo(new Cell(5, 1)));
            Assert.That(range.Steps[new Cell(5, 1)].Cost, Is.EqualTo(6), "1 + 2 + 1 + 1 + 1");
        }

        [Test]
        public void TheRangeCannotBeChangedByItsReaders()
        {
            var range = Search(_corridor, _start, 1);

            Assert.Throws<NotSupportedException>(() => ((IDictionary<Cell, PathStep>)range.Steps).Remove(_start));
            Assert.Throws<NotSupportedException>(() => ((IList<Cell>)range.Stops).Add(new Cell(5, 1)));
        }

        [Test]
        public void TheSearchRefusesAWrongStart()
        {
            var board = Board(_corridor);
            var none = new Dictionary<Cell, Faction>();

            Assert.Throws<ArgumentOutOfRangeException>(() => Pathing.Reachable(board, _start, -1, Faction.Player, none));
            Assert.Throws<ArgumentOutOfRangeException>(() => Pathing.Reachable(board, new Cell(6, 1), 1, Faction.Player, none));
            Assert.Throws<ArgumentNullException>(() => Pathing.Reachable(null, _start, 1, Faction.Player, none));
            Assert.Throws<ArgumentNullException>(() => Pathing.Reachable(board, _start, 1, Faction.Player, null));
        }

        private static MoveRange Search(
            string[] rows,
            Cell origin,
            int move,
            IReadOnlyDictionary<Cell, Faction> occupied = null,
            Faction team = Faction.Player)
        {
            return Pathing.Reachable(Board(rows), origin, move, team, occupied ?? new Dictionary<Cell, Faction>());
        }

        private static Board Board(string[] rows)
        {
            return new Board(new MapSpec(rows, Legend, Array.Empty<Placement>()), Terrain);
        }
    }
}
