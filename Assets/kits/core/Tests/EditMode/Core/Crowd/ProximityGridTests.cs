using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class ProximityGridTests
    {
        private static readonly int[] _firstTwoIds = { 1, 2 };
        private static readonly int[] _closeIds = { 3, 4 };

        [Test]
        public void OnlyUnitsWithinTheRadiusAreReturned()
        {
            var grid = Filled();
            var results = new ProximityHit[8];

            var count = grid.Query(new Vector3(10f, 0f, 10f), 2f, results);

            Assert.That(count, Is.EqualTo(2));
            Assert.That(results.Take(count).Select(hit => hit.Id).OrderBy(id => id).ToArray(), Is.EqualTo(_firstTwoIds));
            var second = results.Take(count).Single(hit => hit.Id == 2);
            Assert.That(second.Position, Is.EqualTo(new Vector3(11f, 0f, 10f)));
            Assert.That(second.DistanceSquared, Is.EqualTo(1f));
        }

        [Test]
        public void TheAskingUnitCanBeLeftOut()
        {
            var grid = Filled();
            var results = new ProximityHit[8];

            var count = grid.Query(new Vector3(10f, 0f, 10f), 2f, results, 1);

            Assert.That(count, Is.EqualTo(1));
            Assert.That(results[0].Id, Is.EqualTo(2));
        }

        [Test]
        public void AUnitAcrossACellBorderIsFound()
        {
            var grid = new ProximityGrid();
            grid.Add(7, new Vector3(1.9f, 0f, 1.9f));
            var results = new ProximityHit[4];

            Assert.That(grid.Query(new Vector3(2.1f, 0f, 2.1f), 0.5f, results), Is.EqualTo(1));
            Assert.That(results[0].Id, Is.EqualTo(7));
        }

        [Test]
        public void HeightIsLeftOutOfTheDistance()
        {
            var grid = new ProximityGrid();
            grid.Add(3, new Vector3(10f, 50f, 10f));
            var results = new ProximityHit[4];

            Assert.That(grid.Query(new Vector3(10f, 0f, 10.5f), 1f, results), Is.EqualTo(1));
        }

        [Test]
        public void TheResultsStopAtTheBufferLength()
        {
            var grid = Filled();
            var results = new ProximityHit[1];

            Assert.That(grid.Query(new Vector3(10f, 0f, 10f), 2f, results), Is.EqualTo(1));
            Assert.That(grid.Query(new Vector3(10f, 0f, 10f), 2f, Array.Empty<ProximityHit>()), Is.EqualTo(0));
        }

        [Test]
        public void AFullBufferKeepsTheClosestUnits()
        {
            var grid = new ProximityGrid();
            // 1 と 2 は先に走査する手前の行のマスに置き、近い 3 と 4 を後の行のマスに置く。
            grid.Add(1, new Vector3(10f, 0f, 8.5f));
            grid.Add(2, new Vector3(10.5f, 0f, 8.5f));
            grid.Add(3, new Vector3(10.2f, 0f, 10f));
            grid.Add(4, new Vector3(10f, 0f, 10.5f));
            var results = new ProximityHit[2];

            var count = grid.Query(new Vector3(10f, 0f, 10f), 2f, results);

            Assert.That(count, Is.EqualTo(2));
            Assert.That(results.Select(hit => hit.Id).OrderBy(id => id).ToArray(), Is.EqualTo(_closeIds));
        }

        [Test]
        public void UnitsOutsideTheGridAreStillFound()
        {
            var grid = new ProximityGrid();
            grid.Add(1, new Vector3(-5f, 0f, -5f));
            grid.Add(2, new Vector3(0.5f, 0f, 0.5f));
            var results = new ProximityHit[4];

            var count = grid.Query(new Vector3(-5f, 0f, -5f), 1f, results);

            Assert.That(count, Is.EqualTo(1));
            Assert.That(results[0].Id, Is.EqualTo(1));
        }

        [Test]
        public void AddingPastTheLimitIsRefused()
        {
            var grid = new ProximityGrid(new CrowdSpec(maxUnits: 2));

            Assert.That(grid.Add(1, Vector3.Zero), Is.True);
            Assert.That(grid.Add(2, Vector3.Zero), Is.True);
            Assert.That(grid.Add(3, Vector3.Zero), Is.False);
            Assert.That(grid.Count, Is.EqualTo(2));
            Assert.That(grid.Capacity, Is.EqualTo(2));
        }

        [Test]
        public void ClearEmptiesTheGridForTheNextFrame()
        {
            var grid = Filled();
            var results = new ProximityHit[8];

            grid.Clear();

            Assert.That(grid.Count, Is.EqualTo(0));
            Assert.That(grid.Query(new Vector3(10f, 0f, 10f), 2f, results), Is.EqualTo(0));

            grid.Add(9, new Vector3(10.5f, 0f, 10f));
            Assert.That(grid.Query(new Vector3(10f, 0f, 10f), 2f, results), Is.EqualTo(1));
            Assert.That(results[0].Id, Is.EqualTo(9));
        }

        [Test]
        public void BadQueriesAreRefused()
        {
            var grid = Filled();

            Assert.Throws<ArgumentNullException>(() => grid.Query(Vector3.Zero, 1f, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => grid.Query(Vector3.Zero, -1f, new ProximityHit[1]));
            Assert.Throws<ArgumentOutOfRangeException>(() => grid.Query(new Vector3(float.NaN, 0f, 0f), 1f, new ProximityHit[1]));
            Assert.Throws<ArgumentOutOfRangeException>(() => grid.Add(4, new Vector3(0f, float.PositiveInfinity, 0f)));
        }

        // 1 と 2 は (10, 10) から 2 の内、3 と 4 は外に置く。
        private static ProximityGrid Filled()
        {
            var grid = new ProximityGrid();
            grid.Add(1, new Vector3(10f, 0f, 10f));
            grid.Add(2, new Vector3(11f, 0f, 10f));
            grid.Add(3, new Vector3(13f, 0f, 10f));
            grid.Add(4, new Vector3(10f, 0f, 12.5f));
            return grid;
        }
    }
}
