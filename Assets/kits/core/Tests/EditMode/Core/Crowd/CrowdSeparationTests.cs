using System;
using System.Numerics;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class CrowdSeparationTests
    {
        private static readonly CrowdSpec _spec = new CrowdSpec(separationRadius: 1f, separationStrength: 2f);

        [Test]
        public void CloseUnitsPushEachOtherApart()
        {
            var neighbors = new ProximityGrid(_spec);
            neighbors.Add(1, new Vector3(10f, 0f, 10f));
            neighbors.Add(2, new Vector3(10.5f, 0f, 10f));
            var separation = new CrowdSeparation(_spec);

            var first = separation.Push(neighbors, 1, new Vector3(10f, 0f, 10f));
            var second = separation.Push(neighbors, 2, new Vector3(10.5f, 0f, 10f));

            Assert.That(first.X, Is.EqualTo(-1f).Within(1e-5f));
            Assert.That(first.Y, Is.EqualTo(0f).Within(1e-5f));
            Assert.That(second.X, Is.EqualTo(1f).Within(1e-5f));
        }

        [Test]
        public void TheCloserTheStrongerThePush()
        {
            var near = PushFrom(new Vector3(10.2f, 0f, 10f));
            var far = PushFrom(new Vector3(10.8f, 0f, 10f));

            Assert.That(near.Length(), Is.GreaterThan(far.Length()));
        }

        [Test]
        public void AUnitBeyondTheRadiusDoesNotPush()
        {
            Assert.That(PushFrom(new Vector3(12f, 0f, 10f)), Is.EqualTo(Vector2.Zero));
        }

        [Test]
        public void UnitsOnTheSameSpotPartInOppositeWays()
        {
            var neighbors = new ProximityGrid(_spec);
            neighbors.Add(1, new Vector3(10f, 0f, 10f));
            neighbors.Add(2, new Vector3(10f, 0f, 10f));
            var separation = new CrowdSeparation(_spec);

            var first = separation.Push(neighbors, 1, new Vector3(10f, 0f, 10f));
            var second = separation.Push(neighbors, 2, new Vector3(10f, 0f, 10f));

            Assert.That(first, Is.EqualTo(new Vector2(-2f, 0f)));
            Assert.That(second, Is.EqualTo(new Vector2(2f, 0f)));
        }

        [Test]
        public void AFullNeighborListStillCountsTheUnitRightBeside()
        {
            var spec = new CrowdSpec(separationRadius: 1f, separationStrength: 2f, maxNeighbors: 1);
            var neighbors = new ProximityGrid(spec);
            neighbors.Add(1, new Vector3(10f, 0f, 10f));
            // 2 は先に走査する手前の行のマスに置き、真横に重なる 3 を後の行のマスに置く。
            neighbors.Add(2, new Vector3(10f, 0f, 9.5f));
            neighbors.Add(3, new Vector3(10.1f, 0f, 10f));

            var push = new CrowdSeparation(spec).Push(neighbors, 1, new Vector3(10f, 0f, 10f));

            Assert.That(push.X, Is.EqualTo(-1.8f).Within(1e-4f));
            Assert.That(push.Y, Is.EqualTo(0f).Within(1e-5f));
        }

        [Test]
        public void NoStrengthMeansNoPush()
        {
            var spec = new CrowdSpec(separationRadius: 1f, separationStrength: 0f);
            var neighbors = new ProximityGrid(spec);
            neighbors.Add(1, new Vector3(10f, 0f, 10f));
            neighbors.Add(2, new Vector3(10.5f, 0f, 10f));

            Assert.That(new CrowdSeparation(spec).Push(neighbors, 1, new Vector3(10f, 0f, 10f)), Is.EqualTo(Vector2.Zero));
        }

        [Test]
        public void NoNeighborGridIsRefused()
        {
            Assert.Throws<ArgumentNullException>(() => new CrowdSeparation(_spec).Push(null, 1, Vector3.Zero));
        }

        private static Vector2 PushFrom(Vector3 other)
        {
            var neighbors = new ProximityGrid(_spec);
            neighbors.Add(1, new Vector3(10f, 0f, 10f));
            neighbors.Add(2, other);
            return new CrowdSeparation(_spec).Push(neighbors, 1, new Vector3(10f, 0f, 10f));
        }
    }
}
