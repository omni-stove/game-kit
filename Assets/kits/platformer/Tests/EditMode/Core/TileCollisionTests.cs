using System;
using GameKit.World;
using NUnit.Framework;

namespace Platformer.Core.Tests
{
    public sealed class TileCollisionTests
    {
        private const float _tolerance = 1e-4f;

        [Test]
        public void AFallingBoxStopsOnTopOfTheFloor()
        {
            var grid = Grids.From(
                "....",
                "....",
                "####");

            var box = TileCollision.Move(grid, new Aabb2(1f, 1.5f, 0.5f, 0.5f), 0f, -1f, out var contacts);

            Assert.That(box.Bottom, Is.EqualTo(1f).Within(_tolerance));
            Assert.That(contacts, Is.EqualTo(BoxContacts.Below));
        }

        [Test]
        public void AMoveThatDoesNotReachTheFloorIsNotStopped()
        {
            var grid = Grids.From(
                "....",
                "....",
                "####");

            var box = TileCollision.Move(grid, new Aabb2(1f, 2f, 0.5f, 0.5f), 0f, -0.5f, out var contacts);

            Assert.That(box.Bottom, Is.EqualTo(1.5f).Within(_tolerance));
            Assert.That(contacts, Is.EqualTo(BoxContacts.None));
        }

        [Test]
        public void ABoxRunningIntoAWallOnTheRightStopsAgainstIt()
        {
            var grid = Grids.From(
                "...#",
                "####");

            var box = TileCollision.Move(grid, new Aabb2(0.2f, 1f, 0.5f, 0.5f), 4f, 0f, out var contacts);

            Assert.That(box.Right, Is.EqualTo(3f).Within(_tolerance));
            Assert.That(contacts, Is.EqualTo(BoxContacts.Right));
        }

        [Test]
        public void ABoxRunningIntoAWallOnTheLeftStopsAgainstIt()
        {
            var grid = Grids.From(
                "#...",
                "####");

            var box = TileCollision.Move(grid, new Aabb2(3f, 1f, 0.5f, 0.5f), -4f, 0f, out var contacts);

            Assert.That(box.Left, Is.EqualTo(1f).Within(_tolerance));
            Assert.That(contacts, Is.EqualTo(BoxContacts.Left));
        }

        [Test]
        public void ARisingBoxStopsUnderTheCeiling()
        {
            var grid = Grids.From(
                "####",
                "....",
                "....",
                "####");

            var box = TileCollision.Move(grid, new Aabb2(1f, 1f, 0.5f, 1f), 0f, 3f, out var contacts);

            Assert.That(box.Top, Is.EqualTo(3f).Within(_tolerance));
            Assert.That(contacts, Is.EqualTo(BoxContacts.Above));
        }

        [Test]
        public void ABoxSlidingAlongTheFloorIsNotStoppedByIt()
        {
            var grid = Grids.From(
                "....",
                "####");

            var box = TileCollision.Move(grid, new Aabb2(0f, 1f, 0.5f, 0.5f), 2f, 0f, out var contacts);

            Assert.That(box.Left, Is.EqualTo(2f).Within(_tolerance));
            Assert.That(contacts, Is.EqualTo(BoxContacts.None));
        }

        [Test]
        public void ABoxTouchingAWallCanMoveAwayFromIt()
        {
            var grid = Grids.From(
                "#...",
                "####");

            var box = TileCollision.Move(grid, new Aabb2(1f, 1f, 0.5f, 0.5f), 1f, 0f, out var contacts);

            Assert.That(box.Left, Is.EqualTo(2f).Within(_tolerance));
            Assert.That(contacts, Is.EqualTo(BoxContacts.None));
        }

        [Test]
        public void AFastFallDoesNotPassThroughAThinFloor()
        {
            var grid = new TileGrid(3, 40);
            grid.Fill(0, 0, 3, 1, Tile.Solid);

            var box = TileCollision.Move(grid, new Aabb2(1f, 35f, 0.5f, 1f), 0f, -60f, out var contacts);

            Assert.That(box.Bottom, Is.EqualTo(1f).Within(_tolerance));
            Assert.That(contacts, Is.EqualTo(BoxContacts.Below));
        }

        [Test]
        public void AFastRunDoesNotPassThroughAThinWall()
        {
            var grid = Grids.From(
                "....#....",
                "#########");

            var box = TileCollision.Move(grid, new Aabb2(0f, 1f, 0.5f, 0.5f), 20f, 0f, out var contacts);

            Assert.That(box.Right, Is.EqualTo(4f).Within(_tolerance));
            Assert.That(contacts, Is.EqualTo(BoxContacts.Right));
        }

        [Test]
        public void AMovingBoxIntoACornerStopsOnBothAxes()
        {
            var grid = Grids.From(
                "...#",
                "...#",
                "####");

            var box = TileCollision.Move(grid, new Aabb2(1.5f, 1.5f, 0.5f, 0.5f), 2f, -1f, out var contacts);

            Assert.That(box.Right, Is.EqualTo(3f).Within(_tolerance));
            Assert.That(box.Bottom, Is.EqualTo(1f).Within(_tolerance));
            Assert.That(contacts, Is.EqualTo(BoxContacts.Right | BoxContacts.Below));
        }

        [Test]
        public void APlatformHoldsABoxFallingOntoIt()
        {
            var grid = Grids.From(
                "....",
                "....",
                ".--.",
                "....");

            var box = TileCollision.Move(grid, new Aabb2(1.2f, 3f, 0.5f, 0.5f), 0f, -2f, out var contacts);

            Assert.That(box.Bottom, Is.EqualTo(2f).Within(_tolerance));
            Assert.That(contacts, Is.EqualTo(BoxContacts.Below));
        }

        [Test]
        public void APlatformLetsABoxJumpUpThroughIt()
        {
            var grid = Grids.From(
                "....",
                "....",
                ".--.",
                "....");

            var box = TileCollision.Move(grid, new Aabb2(1.2f, 0f, 0.5f, 0.5f), 0f, 3f, out var contacts);

            Assert.That(box.Bottom, Is.EqualTo(3f).Within(_tolerance));
            Assert.That(contacts, Is.EqualTo(BoxContacts.None));
        }

        [Test]
        public void APlatformLetsABoxWalkThroughItSideways()
        {
            var grid = Grids.From(
                "....",
                "-...",
                "####");

            var box = TileCollision.Move(grid, new Aabb2(2f, 1f, 0.5f, 1.5f), -2f, 0f, out var contacts);

            Assert.That(box.Left, Is.EqualTo(0f).Within(_tolerance));
            Assert.That(contacts, Is.EqualTo(BoxContacts.None));
        }

        [Test]
        public void ABoxHalfwayThroughAPlatformKeepsFallingThroughIt()
        {
            var grid = Grids.From(
                "....",
                ".--.",
                "....",
                "####");

            var box = TileCollision.Move(grid, new Aabb2(1.2f, 2.5f, 0.5f, 0.5f), 0f, -2f, out var contacts);

            Assert.That(box.Bottom, Is.EqualTo(1f).Within(_tolerance));
            Assert.That(contacts, Is.EqualTo(BoxContacts.Below));
        }

        [Test]
        public void LandingOnSpikesStopsTheBoxAndReportsTheSpikes()
        {
            var grid = Grids.From(
                "....",
                ".^..",
                "####");

            var box = TileCollision.Move(grid, new Aabb2(1.2f, 3f, 0.5f, 0.5f), 0f, -2f, out var contacts, out var spike);

            Assert.That(box.Bottom, Is.EqualTo(2f).Within(_tolerance));
            Assert.That(contacts, Is.EqualTo(BoxContacts.Below));
            Assert.That(spike, Is.True);
        }

        [Test]
        public void RunningIntoSpikesReportsThemAsAWall()
        {
            var grid = Grids.From(
                "..^.",
                "####");

            TileCollision.Move(grid, new Aabb2(0f, 1f, 0.5f, 0.5f), 3f, 0f, out var contacts, out var spike);

            Assert.That(contacts, Is.EqualTo(BoxContacts.Right));
            Assert.That(spike, Is.True);
        }

        [Test]
        public void SpikesBesideSolidTilesInTheSameRowAreStillReported()
        {
            var grid = Grids.From(
                "....",
                "#^..",
                "####");

            TileCollision.Move(grid, new Aabb2(0.5f, 3f, 1f, 0.5f), 0f, -2f, out var contacts, out var spike);

            Assert.That(contacts, Is.EqualTo(BoxContacts.Below));
            Assert.That(spike, Is.True);
        }

        [Test]
        public void StoppingOnPlainTilesReportsNoSpikes()
        {
            var grid = Grids.From(
                "...#",
                "####");

            TileCollision.Move(grid, new Aabb2(0f, 1.5f, 0.5f, 0.5f), 4f, -1f, out var contacts, out var spike);

            Assert.That(contacts, Is.EqualTo(BoxContacts.Right | BoxContacts.Below));
            Assert.That(spike, Is.False);
        }

        [Test]
        public void OutsideTheGridNothingStopsTheBox()
        {
            var grid = Grids.From("##");

            var box = TileCollision.Move(grid, new Aabb2(3f, 0.5f, 0.5f, 0.5f), 0f, -5f, out var contacts);

            Assert.That(box.Bottom, Is.EqualTo(-4.5f).Within(_tolerance));
            Assert.That(contacts, Is.EqualTo(BoxContacts.None));
        }

        [Test]
        public void TheTileSizeScalesWhereTheBoxStops()
        {
            var grid = new TileGrid(4, 4, 0.5f);
            grid.Fill(0, 0, 4, 1, Tile.Solid);

            var box = TileCollision.Move(grid, new Aabb2(0.6f, 1.5f, 0.3f, 0.3f), 0f, -2f, out var contacts);

            Assert.That(box.Bottom, Is.EqualTo(0.5f).Within(_tolerance));
            Assert.That(contacts, Is.EqualTo(BoxContacts.Below));
        }

        [Test]
        public void ProbeReportsTheTouchWithoutMovingTheBox()
        {
            var grid = Grids.From(
                "..#",
                "###");
            var box = new Aabb2(1.5f, 1f, 0.5f, 0.5f);

            Assert.That(TileCollision.Probe(grid, box, 0.01f, 0f), Is.EqualTo(BoxContacts.Right));
            Assert.That(TileCollision.Probe(grid, box, -0.01f, 0f), Is.EqualTo(BoxContacts.None));
            Assert.That(TileCollision.Probe(grid, box, 0f, -0.01f), Is.EqualTo(BoxContacts.Below));
        }

        [Test]
        public void AMoveThatIsNotFiniteIsRefused()
        {
            var grid = Grids.From("##");
            var box = new Aabb2(0f, 1f, 0.5f, 0.5f);

            Assert.Throws<ArgumentOutOfRangeException>(() => TileCollision.Move(grid, box, float.NaN, 0f, out _));
            Assert.Throws<ArgumentOutOfRangeException>(() => TileCollision.Move(grid, box, 0f, float.NegativeInfinity, out _));
            Assert.Throws<ArgumentNullException>(() => TileCollision.Move(null, box, 0f, 0f, out _));
        }
    }
}
