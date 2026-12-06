using System;
using System.Numerics;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class VisionGridTests
    {
        private const int _blue = 0;
        private const int _red = 1;

        private static readonly string[] _factions = { "blue", "red" };

        [Test]
        public void ThePlaceBehindTheWallIsNotSeen()
        {
            var grid = Grid();
            for (var row = 3; row <= 5; row++)
            {
                grid.SetWall(3, row, true);
            }

            var vision = new VisionGrid(grid, _factions);

            vision.Look(_blue, At(1, 4));

            Assert.That(vision.VisibilityAt(_blue, 2, 4), Is.EqualTo(CrowdVisibility.Visible));
            Assert.That(vision.VisibilityAt(_blue, 3, 4), Is.EqualTo(CrowdVisibility.Visible));
            Assert.That(vision.VisibilityAt(_blue, 4, 4), Is.EqualTo(CrowdVisibility.Unseen));
            Assert.That(vision.VisibilityAt(_blue, 5, 4), Is.EqualTo(CrowdVisibility.Unseen));
            Assert.That(vision.VisibilityAt(_blue, 1, 1), Is.EqualTo(CrowdVisibility.Visible));
        }

        [Test]
        public void OnlyCellsWithinTheRadiusAreSeen()
        {
            var vision = new VisionGrid(Grid(), _factions);

            vision.Look(_blue, At(1, 4));

            Assert.That(vision.VisibilityAt(_blue, 5, 4), Is.EqualTo(CrowdVisibility.Visible));
            Assert.That(vision.VisibilityAt(_blue, 6, 4), Is.EqualTo(CrowdVisibility.Unseen));
            Assert.That(vision.VisibilityAt(_blue, 4, 7), Is.EqualTo(CrowdVisibility.Unseen));
        }

        [Test]
        public void AUnitSeesItsOwnCellEvenWithNoRadius()
        {
            var vision = new VisionGrid(Grid(), _factions);

            Assert.That(vision.Look(_blue, At(4, 4), 0f), Is.EqualTo(1));
            Assert.That(vision.VisibilityAt(_blue, 4, 4), Is.EqualTo(CrowdVisibility.Visible));
            Assert.That(vision.VisibilityAt(_blue, 4, 5), Is.EqualTo(CrowdVisibility.Unseen));
        }

        [Test]
        public void CellsLeftBehindBecomeSeen()
        {
            var vision = new VisionGrid(Grid(), _factions);
            vision.Look(_blue, At(1, 4));

            vision.BeginSight(_blue);
            vision.Look(_blue, At(7, 4));

            Assert.That(vision.VisibilityAt(_blue, 1, 4), Is.EqualTo(CrowdVisibility.Seen));
            Assert.That(vision.VisibilityAt(_blue, 7, 4), Is.EqualTo(CrowdVisibility.Visible));
            Assert.That(vision.VisibilityAt(_blue, 8, 0), Is.EqualTo(CrowdVisibility.Unseen));
        }

        [Test]
        public void EachFactionHasItsOwnSight()
        {
            var vision = new VisionGrid(Grid(), _factions);

            vision.Look(_blue, At(1, 4));

            Assert.That(vision.VisibilityAt(_red, 1, 4), Is.EqualTo(CrowdVisibility.Unseen));
            Assert.That(vision.FactionIndexOf("red"), Is.EqualTo(_red));
            Assert.That(vision.FactionIndexOf(" blue "), Is.EqualTo(_blue));
            Assert.That(vision.FactionIndexOf("green"), Is.EqualTo(-1));
        }

        [Test]
        public void HigherGroundBlocksTheView()
        {
            var grid = Grid();
            grid.SetHeight(3, 4, 3f);
            var vision = new VisionGrid(grid, _factions);

            vision.Look(_blue, At(1, 4));

            Assert.That(vision.VisibilityAt(_blue, 3, 4), Is.EqualTo(CrowdVisibility.Visible));
            Assert.That(vision.VisibilityAt(_blue, 4, 4), Is.EqualTo(CrowdVisibility.Unseen));
        }

        [Test]
        public void AStepBelowTheEyeDoesNotBlockTheView()
        {
            var grid = Grid();
            grid.SetHeight(3, 4, 1f);
            var vision = new VisionGrid(grid, _factions);

            vision.Look(_blue, At(1, 4));

            Assert.That(vision.VisibilityAt(_blue, 4, 4), Is.EqualTo(CrowdVisibility.Visible));
        }

        [Test]
        public void StandingHighSeesOverALowerRidge()
        {
            var grid = Grid();
            grid.SetHeight(1, 4, 4f);
            grid.SetHeight(2, 4, 4f);
            grid.SetHeight(3, 4, 2f);
            var vision = new VisionGrid(grid, _factions);

            vision.Look(_blue, At(1, 4));

            Assert.That(vision.VisibilityAt(_blue, 4, 4), Is.EqualTo(CrowdVisibility.Visible));
        }

        [Test]
        public void TheSameRidgeBlocksTheViewFromTheGround()
        {
            var grid = Grid();
            grid.SetHeight(3, 4, 2f);
            var vision = new VisionGrid(grid, _factions);

            vision.Look(_blue, At(1, 4));

            Assert.That(vision.VisibilityAt(_blue, 4, 4), Is.EqualTo(CrowdVisibility.Unseen));
        }

        [Test]
        public void TheViewDoesNotSlipBetweenTwoWallCorners()
        {
            var grid = Grid();
            grid.SetWall(2, 3, true);
            grid.SetWall(3, 4, true);
            var vision = new VisionGrid(grid, _factions);

            vision.Look(_blue, At(2, 4));

            Assert.That(vision.VisibilityAt(_blue, 3, 3), Is.EqualTo(CrowdVisibility.Unseen));
            Assert.That(vision.VisibilityAt(_blue, 4, 2), Is.EqualTo(CrowdVisibility.Unseen));
        }

        [Test]
        public void ForgetClearsWhatAFactionSaw()
        {
            var vision = new VisionGrid(Grid(), _factions);
            vision.Look(_blue, At(1, 4));

            vision.Forget(_blue);

            Assert.That(vision.VisibilityAt(_blue, 1, 4), Is.EqualTo(CrowdVisibility.Unseen));
        }

        [Test]
        public void LookingFromOutsideTheGridSeesNothing()
        {
            var vision = new VisionGrid(Grid(), _factions);

            Assert.That(vision.Look(_blue, new Vector3(-2f, 0f, 4.5f)), Is.EqualTo(0));
            Assert.That(vision.VisibilityAt(_blue, 0, 4), Is.EqualTo(CrowdVisibility.Unseen));
            Assert.That(vision.VisibilityAt(_blue, new Vector3(-2f, 0f, 4.5f)), Is.EqualTo(CrowdVisibility.Unseen));
        }

        [Test]
        public void BadFactionsAreRefused()
        {
            var grid = Grid();

            Refuse<ArgumentNullException>(() => new VisionGrid(grid, null));
            Refuse<ArgumentNullException>(() => new VisionGrid(null, _factions));
            Refuse<ArgumentException>(() => new VisionGrid(grid, Array.Empty<string>()));
            Refuse<ArgumentException>(() => new VisionGrid(grid, _duplicateFactions));
            Refuse<ArgumentException>(() => new VisionGrid(grid, _blankFactions));
            Assert.Throws<ArgumentOutOfRangeException>(() => new VisionGrid(grid, _factions).BeginSight(2));
        }

        private static readonly string[] _duplicateFactions = { "blue", " blue" };
        private static readonly string[] _blankFactions = { " " };

        private static void Refuse<T>(Func<object> build)
            where T : Exception
        {
            Assert.Throws<T>(() => build());
        }

        // 9x9 の格子で、見える半径を 4 マスにする。
        private static CrowdGrid Grid()
        {
            return new CrowdGrid(new CrowdSpec(columns: 9, rows: 9, sightRadius: 4f));
        }

        private static Vector3 At(int column, int row)
        {
            return new Vector3(column + 0.5f, 0f, row + 0.5f);
        }
    }
}
