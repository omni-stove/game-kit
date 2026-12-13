using System;
using System.Numerics;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class FlowFieldCacheTests
    {
        private static readonly int[,] _goals = { { 0, 0 }, { 4, 4 }, { 4, 0 }, { 0, 4 }, { 3, 2 } };
        private static readonly bool[] _builtTwo = { true, true, false, false, false };
        private static readonly bool[] _builtFour = { true, true, true, true, false };
        private static readonly bool[] _builtFive = { true, true, true, true, true };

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

        [Test]
        public void FiveGoalsUnderALimitOfTwoAreAllBuiltWithinThreeUpdates()
        {
            var cache = new FlowFieldCache(new CrowdGrid(new CrowdSpec(columns: 5, rows: 5, maxFlowFieldBuildsPerUpdate: 2)));

            cache.BeginUpdate();
            Assert.That(RequestAll(cache), Is.EqualTo(_builtTwo));
            Assert.That(cache.PendingCount, Is.EqualTo(3));

            cache.BeginUpdate();
            Assert.That(RequestAll(cache), Is.EqualTo(_builtFour));
            Assert.That(cache.PendingCount, Is.EqualTo(1));

            cache.BeginUpdate();
            Assert.That(RequestAll(cache), Is.EqualTo(_builtFive));
            Assert.That(cache.PendingCount, Is.EqualTo(0));
            Assert.That(cache.BuildCount, Is.EqualTo(5));
        }

        [Test]
        public void AGoalLeftForLaterIsQueuedOnceAndGivesNoFieldYet()
        {
            var cache = new FlowFieldCache(new CrowdGrid(new CrowdSpec(columns: 5, rows: 5, maxFlowFieldBuildsPerUpdate: 1)));
            cache.BeginUpdate();
            cache.TryRequest(0, 0, out _);

            Assert.That(cache.TryRequest(4, 4, out var waiting), Is.False);
            Assert.That(cache.TryRequest(4, 4, out _), Is.False);
            Assert.That(waiting, Is.Null);
            Assert.That(cache.PendingCount, Is.EqualTo(1));
            Assert.That(cache.BuildsThisUpdate, Is.EqualTo(1));

            cache.BeginUpdate();
            Assert.That(cache.TryRequest(4, 4, out var built), Is.True);
            Assert.That(built.GoalColumn, Is.EqualTo(4));
            Assert.That(built.GoalRow, Is.EqualTo(4));
            Assert.That(cache.BuildCount, Is.EqualTo(2));
        }

        [Test]
        public void AStaleFieldIsHandedBackUntilItsTurnToBeRebuilt()
        {
            var grid = new CrowdGrid(new CrowdSpec(columns: 5, rows: 5, maxFlowFieldBuildsPerUpdate: 1));
            var cache = new FlowFieldCache(grid);
            cache.BeginUpdate();
            cache.TryRequest(4, 0, out var field);

            grid.SetWall(3, 0, true);
            cache.BeginUpdate();
            cache.TryRequest(0, 4, out _);

            Assert.That(cache.TryRequest(4, 0, out var previous), Is.False);
            Assert.That(previous, Is.SameAs(field));
            Assert.That(previous.IsStale, Is.True);
            Assert.That(previous.DirectionAt(2, 0), Is.EqualTo(new Vector2(1f, 0f)));

            cache.BeginUpdate();
            Assert.That(cache.TryRequest(4, 0, out var rebuilt), Is.True);
            Assert.That(rebuilt, Is.SameAs(field));
            Assert.That(rebuilt.IsStale, Is.False);
            Assert.That(rebuilt.DirectionAt(2, 0), Is.Not.EqualTo(new Vector2(1f, 0f)));
        }

        [Test]
        public void WithoutALimitRequestsBuildTheSameFieldsAsFor()
        {
            var spec = new CrowdSpec(columns: 5, rows: 5);
            var grid = new CrowdGrid(spec);
            grid.SetWall(2, 1, true);
            grid.SetWall(2, 2, true);
            grid.SetWall(2, 3, true);
            var direct = new FlowFieldCache(grid);
            var limited = new FlowFieldCache(grid);

            Assert.That(spec.MaxFlowFieldBuildsPerUpdate, Is.EqualTo(0));
            limited.BeginUpdate();
            for (var i = 0; i < _goals.GetLength(0); i++)
            {
                var expected = direct.For(_goals[i, 0], _goals[i, 1]);
                Assert.That(limited.TryRequest(_goals[i, 0], _goals[i, 1], out var actual), Is.True);
                for (var row = 0; row < 5; row++)
                {
                    for (var column = 0; column < 5; column++)
                    {
                        Assert.That(actual.DirectionAt(column, row), Is.EqualTo(expected.DirectionAt(column, row)));
                        Assert.That(actual.DistanceAt(column, row), Is.EqualTo(expected.DistanceAt(column, row)));
                    }
                }
            }

            Assert.That(limited.PendingCount, Is.EqualTo(0));
            Assert.That(limited.BuildCount, Is.EqualTo(direct.BuildCount));
        }

        [Test]
        public void ANegativeLimitIsRefused()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new CrowdSpec(maxFlowFieldBuildsPerUpdate: -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CrowdSpec(maxSightLooksPerUpdate: -1));
        }

        private static bool[] RequestAll(FlowFieldCache cache)
        {
            var ready = new bool[_goals.GetLength(0)];
            for (var i = 0; i < ready.Length; i++)
            {
                ready[i] = cache.TryRequest(_goals[i, 0], _goals[i, 1], out _);
            }

            return ready;
        }
    }
}
