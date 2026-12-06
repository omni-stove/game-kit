using System;
using System.Numerics;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class FlowFieldTests
    {
        [Test]
        public void TheDirectionGoesAroundTheWall()
        {
            var grid = WalledGrid();
            var field = new FlowField(grid);

            field.Build(4, 0);

            Assert.That(field.DirectionAt(1, 0), Is.EqualTo(new Vector2(0f, 1f)));
            Assert.That(field.DirectionAt(1, 4), Is.EqualTo(new Vector2(1f, 0f)));
            Assert.That(field.DirectionAt(4, 0), Is.EqualTo(Vector2.Zero));
        }

        [Test]
        public void FollowingTheDirectionsReachesTheGoalThroughTheGap()
        {
            var grid = WalledGrid();
            var field = new FlowField(grid);
            field.Build(4, 0);
            var column = 0;
            var row = 0;
            var passedGap = false;

            for (var steps = 0; steps < grid.Spec.CellCount && field.TryNextCell(column, row, out var nextColumn, out var nextRow); steps++)
            {
                column = nextColumn;
                row = nextRow;
                Assert.That(grid.IsPassable(column, row), Is.True, column + "," + row);
                passedGap |= column == 2 && row == 4;
            }

            Assert.That(column, Is.EqualTo(4));
            Assert.That(row, Is.EqualTo(0));
            Assert.That(passedGap, Is.True);
        }

        [Test]
        public void TheDirectionAtAPositionReadsItsCell()
        {
            var field = new FlowField(WalledGrid());
            field.Build(4, 0);

            Assert.That(field.DirectionAt(new Vector3(1.5f, 0f, 0.5f)), Is.EqualTo(new Vector2(0f, 1f)));
            Assert.That(field.DirectionAt(new Vector3(-3f, 0f, 0.5f)), Is.EqualTo(Vector2.Zero));
        }

        [Test]
        public void ADiagonalDirectionHasLengthOne()
        {
            var grid = new CrowdGrid(new CrowdSpec(columns: 5, rows: 5));
            var field = new FlowField(grid);

            field.Build(4, 4);

            var direction = field.DirectionAt(0, 0);
            Assert.That(direction.X, Is.EqualTo(direction.Y).Within(1e-6f));
            Assert.That(direction.Length(), Is.EqualTo(1f).Within(1e-6f));
            Assert.That(field.DistanceAt(0, 0), Is.EqualTo(4f * (float)Math.Sqrt(2.0)).Within(1e-4f));
        }

        [Test]
        public void ADiagonalStepDoesNotCutAWallCorner()
        {
            var grid = new CrowdGrid(new CrowdSpec(columns: 3, rows: 3));
            grid.SetWall(1, 0, true);
            var field = new FlowField(grid);

            field.Build(2, 1);

            Assert.That(field.DirectionAt(0, 0), Is.EqualTo(new Vector2(0f, 1f)));
        }

        [Test]
        public void ChangingTheGridMakesTheFieldStaleAndRefreshBuildsItAgain()
        {
            var grid = WalledGrid();
            var field = new FlowField(grid);
            field.Build(4, 0);

            grid.SetWall(2, 0, false);

            Assert.That(field.IsStale, Is.True);
            Assert.That(field.Refresh(), Is.True);
            Assert.That(field.IsStale, Is.False);
            Assert.That(field.DirectionAt(1, 0), Is.EqualTo(new Vector2(1f, 0f)));
            Assert.That(field.Refresh(), Is.False);
        }

        [Test]
        public void HeightAndSightDoNotMakeTheFieldStale()
        {
            var grid = WalledGrid();
            var field = new FlowField(grid);
            field.Build(4, 0);

            grid.SetHeight(0, 0, 3f);
            grid.SetBlocksSight(0, 1, true);

            Assert.That(field.IsStale, Is.False);
        }

        [Test]
        public void ACostlyStripIsWalkedAround()
        {
            var grid = new CrowdGrid(new CrowdSpec(columns: 5, rows: 3));
            for (var column = 1; column <= 3; column++)
            {
                grid.SetCost(column, 1, 10f);
            }

            var field = new FlowField(grid);
            field.Build(4, 1);

            Assert.That(Math.Abs(field.DirectionAt(0, 1).Y), Is.GreaterThan(0f));
        }

        [Test]
        public void AClosedOffCellHasNoDirection()
        {
            var grid = new CrowdGrid(new CrowdSpec(columns: 4, rows: 4));
            grid.SetWall(1, 0, true);
            grid.SetWall(0, 1, true);
            var field = new FlowField(grid);

            field.Build(3, 3);

            Assert.That(field.IsReachable(0, 0), Is.False);
            Assert.That(float.IsPositiveInfinity(field.DistanceAt(0, 0)), Is.True);
            Assert.That(field.DirectionAt(0, 0), Is.EqualTo(Vector2.Zero));
            Assert.That(field.ReachableCount, Is.EqualTo(13));
        }

        [Test]
        public void ABlockedGoalReachesNothing()
        {
            var grid = new CrowdGrid(new CrowdSpec(columns: 3, rows: 3));
            grid.SetWall(2, 2, true);
            var field = new FlowField(grid);

            field.Build(2, 2);

            Assert.That(field.ReachableCount, Is.EqualTo(0));
            Assert.That(field.DirectionAt(0, 0), Is.EqualTo(Vector2.Zero));
        }

        [Test]
        public void AUnitInsideAWallIsPointedOut()
        {
            var grid = new CrowdGrid(new CrowdSpec(columns: 5, rows: 5));
            grid.SetWall(2, 2, true);
            var field = new FlowField(grid);

            field.Build(4, 2);

            Assert.That(field.IsReachable(2, 2), Is.False);
            Assert.That(field.DirectionAt(2, 2), Is.EqualTo(new Vector2(1f, 0f)));
        }

        [Test]
        public void AGoalOutsideTheGridIsRefused()
        {
            var field = new FlowField(new CrowdGrid(new CrowdSpec(columns: 3, rows: 3)));

            Assert.Throws<ArgumentOutOfRangeException>(() => field.Build(3, 0));
            Assert.That(field.HasGoal, Is.False);
            Assert.Throws<ArgumentNullException>(() => new FlowField(null).Build(0, 0));
        }

        [Test]
        public void ACostBelowOneIsRefused()
        {
            var grid = new CrowdGrid(new CrowdSpec(columns: 3, rows: 3));

            Assert.Throws<ArgumentOutOfRangeException>(() => grid.SetCost(0, 0, 0.5f));
            Assert.Throws<ArgumentOutOfRangeException>(() => grid.SetCost(0, 0, float.NaN));
            Assert.That(grid.CostOf(0, 0), Is.EqualTo(CrowdGrid.DefaultCost));
        }

        // 5x5 の格子で、列 2 の行 0 から 3 を壁にし、行 4 だけを通り道に残す。
        private static CrowdGrid WalledGrid()
        {
            var grid = new CrowdGrid(new CrowdSpec(columns: 5, rows: 5));
            for (var row = 0; row <= 3; row++)
            {
                grid.SetWall(2, row, true);
            }

            return grid;
        }
    }
}
