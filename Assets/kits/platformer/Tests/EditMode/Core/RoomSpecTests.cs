using System;
using NUnit.Framework;

namespace Platformer.Core.Tests
{
    public sealed class RoomSpecTests
    {
        private static readonly string[] _openRight =
        {
            "######",
            "#.....",
            "#.....",
            "######",
        };

        private static readonly string[] _closed =
        {
            "######",
            "#....#",
            "#....#",
            "######",
        };

        [Test]
        public void AClosedRoomKeepsItsTilesAndSize()
        {
            var room = new RoomSpec("a", _closed, " room.a ", "visual.a");

            Assert.That(room.Columns, Is.EqualTo(6));
            Assert.That(room.Rows, Is.EqualTo(4));
            Assert.That(room.Tiles, Is.EqualTo(_closed));
            Assert.That(room.NameKey, Is.EqualTo("room.a"));
            Assert.That(room.TileAt(0, 0), Is.EqualTo(Tile.Solid));
            Assert.That(room.TileAt(1, 1), Is.EqualTo(Tile.Empty));
            Assert.That(room.TileAt(-1, 0), Is.EqualTo(Tile.Empty));
        }

        [Test]
        public void EachGridIsANewCopy()
        {
            var room = new RoomSpec("a", _closed);
            var grid = room.CreateGrid(1f);

            grid[1, 1] = Tile.Solid;

            Assert.That(room.CreateGrid(1f)[1, 1], Is.EqualTo(Tile.Empty));
        }

        [Test]
        public void AnOpenSideWithoutAnExitIsRefused()
        {
            var e = Assert.Throws<ArgumentException>(() => _ = new RoomSpec("a", _openRight));

            Assert.That(e.ParamName, Is.EqualTo("tiles"));
            Assert.That(e.Message, Does.Contain("Right edge is open at [5, 1]"));
        }

        [Test]
        public void AnExitOpensTheSide()
        {
            var room = new RoomSpec("a", _openRight, exits: new[] { new ExitSpec("east", ExitSide.Right, 1, 2, "b", "west") });

            Assert.That(room.FindExit("east").Side, Is.EqualTo(ExitSide.Right));
            Assert.That(room.FindExit("west"), Is.Null);
        }

        [Test]
        public void TheBottomMayStayOpenAsABottomlessPit()
        {
            Assert.DoesNotThrow(() => _ = new RoomSpec("a", TestContent.Of("####", "#..#", "#..#")));
        }

        [Test]
        public void ABlockedExitIsRefused()
        {
            var e = Assert.Throws<ArgumentException>(() => _ = new RoomSpec("a", _closed, exits: new[] { new ExitSpec("east", ExitSide.Right, 1, 2, "b", "west") }));

            Assert.That(e.ParamName, Is.EqualTo("exits"));
            Assert.That(e.Message, Does.Contain("blocked"));
        }

        [Test]
        public void AnExitPastTheEdgeIsRefused()
        {
            var e = Assert.Throws<ArgumentException>(() => _ = new RoomSpec("a", _openRight, exits: new[] { new ExitSpec("east", ExitSide.Right, 1, 4, "b", "west") }));

            Assert.That(e.ParamName, Is.EqualTo("exits"));
        }

        [Test]
        public void OverlappingExitsAreRefused()
        {
            var exits = new[]
            {
                new ExitSpec("one", ExitSide.Right, 1, 2, "b", "west"),
                new ExitSpec("two", ExitSide.Right, 2, 1, "b", "west2"),
            };

            var e = Assert.Throws<ArgumentException>(() => _ = new RoomSpec("a", _openRight, exits: exits));

            Assert.That(e.Message, Does.Contain("overlap"));
        }

        [Test]
        public void ThingsInsideAWallOrOutsideTheRoomAreRefused()
        {
            Assert.Throws<ArgumentException>(() => _ = new RoomSpec("a", _closed, pickups: new[] { new PickupSpec("p", "dash", new Spot(0, 1)) }));
            Assert.Throws<ArgumentException>(() => _ = new RoomSpec("a", _closed, savePoints: new[] { new SavePointSpec("s", new Spot(9, 1)) }));
            Assert.Throws<ArgumentException>(() => _ = new RoomSpec("a", _closed, enemies: new[] { new RoomEnemySpec("walker", new Spot(1, 0)) }));
        }

        [Test]
        public void SavePointIdsAreOnePerRoom()
        {
            var points = new[] { new SavePointSpec("s", new Spot(1, 1)), new SavePointSpec("s", new Spot(2, 1)) };

            Assert.Throws<ArgumentException>(() => _ = new RoomSpec("a", _closed, savePoints: points));
        }

        [Test]
        public void ExitAtFindsTheExitOnTheSideOrTheNearestOne()
        {
            var room = new RoomSpec(
                "a",
                TestContent.Of(
                    "#####",
                    "#....",
                    "#...#",
                    "#....",
                    "#####"),
                exits: new[] { new ExitSpec("low", ExitSide.Right, 1, 1, "b", "x"), new ExitSpec("high", ExitSide.Right, 3, 1, "b", "y") });

            Assert.That(room.ExitAt(ExitSide.Right, 1.5f).Id, Is.EqualTo("low"));
            Assert.That(room.ExitAt(ExitSide.Right, 3.2f).Id, Is.EqualTo("high"));
            Assert.That(room.ExitAt(ExitSide.Right, 4.5f).Id, Is.EqualTo("high"));
            Assert.That(room.ExitAt(ExitSide.Left, 1.5f), Is.Null);
        }

        [Test]
        public void ADownExitDoesNotPullAFallFromTheOpenPitToIt()
        {
            var room = new RoomSpec(
                "a",
                TestContent.Of(
                    "####################",
                    "#..................#",
                    "#..#######.........#"),
                exits: new[] { new ExitSpec("low", ExitSide.Down, 1, 2, "b", "up") });

            Assert.That(room.ExitAt(ExitSide.Down, 1.5f).Id, Is.EqualTo("low"));
            Assert.That(room.ExitAt(ExitSide.Down, 14.5f), Is.Null);
        }

        [Test]
        public void ExitsNeedTheirParts()
        {
            Assert.Throws<ArgumentException>(() => _ = new ExitSpec(" ", ExitSide.Left, 0, 1, "b", "x"));
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new ExitSpec("a", ExitSide.Left, -1, 1, "b", "x"));
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new ExitSpec("a", ExitSide.Left, 0, 0, "b", "x"));
            Assert.Throws<ArgumentException>(() => _ = new ExitSpec("a", ExitSide.Left, 0, 1, null, "x"));
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new ExitSpec("a", (ExitSide)9, 0, 1, "b", "x"));
        }

        [TestCase(ExitSide.Left, ExitSide.Right)]
        [TestCase(ExitSide.Right, ExitSide.Left)]
        [TestCase(ExitSide.Up, ExitSide.Down)]
        [TestCase(ExitSide.Down, ExitSide.Up)]
        public void OppositeSides(ExitSide side, ExitSide opposite)
        {
            Assert.That(ExitSpec.Opposite(side), Is.EqualTo(opposite));
        }
    }
}
