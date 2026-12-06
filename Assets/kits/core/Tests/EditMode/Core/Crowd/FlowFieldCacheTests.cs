using System;
using System.Numerics;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class FlowFieldCacheTests
    {
        [Test]
        public void UnitsHeadingToTheSameGoalShareOneField()
        {
            var cache = new FlowFieldCache(new CrowdGrid(new CrowdSpec(columns: 5, rows: 5)));

            var first = cache.For(4, 4);
            var second = cache.For(4, 4);

            Assert.That(second, Is.SameAs(first));
            Assert.That(cache.Count, Is.EqualTo(1));
            Assert.That(cache.BuildCount, Is.EqualTo(1));
        }

        [Test]
        public void AChangedGridRebuildsTheSharedFieldOnTheNextAsk()
        {
            var grid = new CrowdGrid(new CrowdSpec(columns: 5, rows: 5));
            var cache = new FlowFieldCache(grid);
            var field = cache.For(4, 0);

            grid.SetWall(3, 0, true);
            var again = cache.For(4, 0);

            Assert.That(again, Is.SameAs(field));
            Assert.That(cache.BuildCount, Is.EqualTo(2));
            Assert.That(field.IsStale, Is.False);
            Assert.That(field.DirectionAt(2, 0), Is.Not.EqualTo(new Vector2(1f, 0f)));
        }

        [Test]
        public void TheLeastRecentlyUsedGoalIsDroppedPastTheLimit()
        {
            var cache = new FlowFieldCache(new CrowdGrid(new CrowdSpec(columns: 5, rows: 5, maxFlowFields: 2)));
            var a = cache.For(0, 0);
            var b = cache.For(1, 1);
            cache.For(0, 0);

            cache.For(2, 2);
            var b2 = cache.For(1, 1);

            Assert.That(cache.Count, Is.EqualTo(2));
            Assert.That(b2, Is.Not.SameAs(b));
            Assert.That(b.GoalColumn, Is.EqualTo(1));
            Assert.That(b.GoalRow, Is.EqualTo(1));
            Assert.That(cache.For(1, 1), Is.SameAs(b2));
            Assert.That(cache.For(0, 0), Is.Not.SameAs(a));
        }

        [Test]
        public void AGoalPositionOutsideTheGridHasNoField()
        {
            var cache = new FlowFieldCache(new CrowdGrid(new CrowdSpec(columns: 5, rows: 5)));

            Assert.That(cache.TryFor(new Vector3(9f, 0f, 1f), out var outside), Is.False);
            Assert.That(outside, Is.Null);
            Assert.That(cache.TryFor(new Vector3(3.5f, 0f, 1.5f), out var inside), Is.True);
            Assert.That(inside.GoalColumn, Is.EqualTo(3));
            Assert.That(inside.GoalRow, Is.EqualTo(1));
            Assert.Throws<ArgumentOutOfRangeException>(() => cache.For(-1, 0));
        }
    }
}
