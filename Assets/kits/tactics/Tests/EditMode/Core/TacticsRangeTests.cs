using System;
using System.Collections.Generic;
using NUnit.Framework;
using static Tactics.Core.Tests.TacticsTestContent;

namespace Tactics.Core.Tests
{
    public sealed class TacticsRangeTests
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

        private static readonly TacticsCell _start = new TacticsCell(0, 1);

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

            Assert.That(range.CanStop(new TacticsCell(1, 1)), Is.True);
            Assert.That(range.CanStop(new TacticsCell(2, 1)), Is.False, "the forest costs 3 in total");
            Assert.That(range.Steps.ContainsKey(new TacticsCell(2, 1)), Is.False);
            Assert.That(range.PathTo(new TacticsCell(2, 1)), Is.Null);
        }

        [Test]
        public void CellsOutsideTheBoardOrOnAWallAreNotStops()
        {
            var range = Search(_corridor, _start, 99);

            Assert.That(range.CanStop(new TacticsCell(-1, 1)), Is.False);
            Assert.That(range.CanStop(new TacticsCell(6, 1)), Is.False);
            Assert.That(range.CanStop(new TacticsCell(0, 0)), Is.False);
            Assert.That(range.PathTo(new TacticsCell(0, 0)), Is.Null);
        }

        [Test]
        public void StopsAreListedRowByRowFromTheLeft()
        {
            var range = Search(_square, new TacticsCell(1, 1), 1);

            Assert.That(
                range.Stops,
                Is.EqualTo(new[] { new TacticsCell(1, 0), new TacticsCell(0, 1), new TacticsCell(1, 1), new TacticsCell(2, 1), new TacticsCell(1, 2) }));
            Assert.That(range.Count, Is.EqualTo(range.Stops.Count));
        }

        [Test]
        public void AFriendsCellIsAStepButNotAStop()
        {
            var occupied = new Dictionary<TacticsCell, TacticsTeam> { { new TacticsCell(1, 1), TacticsTeam.Player } };

            var range = Search(_corridor, _start, 4, occupied);

            Assert.That(range.Steps.ContainsKey(new TacticsCell(1, 1)), Is.True);
            Assert.That(range.CanStop(new TacticsCell(1, 1)), Is.False);
            Assert.That(range.PathTo(new TacticsCell(1, 1)), Is.Null);
            Assert.That(
                range.PathTo(new TacticsCell(3, 1)),
                Is.EqualTo(new[] { _start, new TacticsCell(1, 1), new TacticsCell(2, 1), new TacticsCell(3, 1) }));
            Assert.That(range.Count, Is.EqualTo(3), "(0,1), (2,1) and (3,1); the friend's cell is passed through");
        }

        [Test]
        public void AFoeOfTheMoverBlocksTheCellAndEverythingBehindIt()
        {
            var occupied = new Dictionary<TacticsCell, TacticsTeam> { { new TacticsCell(1, 1), TacticsTeam.Player } };

            var range = Search(_corridor, _start, 99, occupied, TacticsTeam.Enemy);

            Assert.That(range.Steps.ContainsKey(new TacticsCell(1, 1)), Is.False);
            Assert.That(range.Stops, Is.EqualTo(new[] { _start }));
        }

        [Test]
        public void ThePathRunsFromTheOriginToTheCellIncludingBoth()
        {
            var range = Search(_corridor, _start, 99);

            var path = range.PathTo(new TacticsCell(5, 1));

            Assert.That(path, Has.Count.EqualTo(6));
            Assert.That(path[0], Is.EqualTo(_start));
            Assert.That(path[path.Count - 1], Is.EqualTo(new TacticsCell(5, 1)));
            Assert.That(range.Steps[new TacticsCell(5, 1)].Cost, Is.EqualTo(6), "1 + 2 + 1 + 1 + 1");
        }

        [Test]
        public void TheRangeCannotBeChangedByItsReaders()
        {
            var range = Search(_corridor, _start, 1);

            Assert.Throws<NotSupportedException>(() => ((IDictionary<TacticsCell, TacticsStep>)range.Steps).Remove(_start));
            Assert.Throws<NotSupportedException>(() => ((IList<TacticsCell>)range.Stops).Add(new TacticsCell(5, 1)));
        }

        [Test]
        public void TheSearchRefusesAWrongStart()
        {
            var board = Board(_corridor);
            var none = new Dictionary<TacticsCell, TacticsTeam>();

            Assert.Throws<ArgumentOutOfRangeException>(() => TacticsPathing.Reachable(board, _start, -1, TacticsTeam.Player, none));
            Assert.Throws<ArgumentOutOfRangeException>(() => TacticsPathing.Reachable(board, new TacticsCell(6, 1), 1, TacticsTeam.Player, none));
            Assert.Throws<ArgumentNullException>(() => TacticsPathing.Reachable(null, _start, 1, TacticsTeam.Player, none));
            Assert.Throws<ArgumentNullException>(() => TacticsPathing.Reachable(board, _start, 1, TacticsTeam.Player, null));
        }

        private static TacticsRange Search(
            string[] rows,
            TacticsCell origin,
            int move,
            IReadOnlyDictionary<TacticsCell, TacticsTeam> occupied = null,
            TacticsTeam team = TacticsTeam.Player)
        {
            return TacticsPathing.Reachable(Board(rows), origin, move, team, occupied ?? new Dictionary<TacticsCell, TacticsTeam>());
        }

        private static TacticsBoard Board(string[] rows)
        {
            return new TacticsBoard(new TacticsMapSpec(rows, Legend, Array.Empty<TacticsPlacement>()), Terrain);
        }
    }
}
