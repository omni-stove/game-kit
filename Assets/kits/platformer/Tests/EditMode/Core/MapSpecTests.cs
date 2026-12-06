using System;
using NUnit.Framework;

namespace Platformer.Core.Tests
{
    public sealed class MapSpecTests
    {
        [Test]
        public void TheDefaultMapLinksEveryExitBothWays()
        {
            var map = MapSpec.Default;

            foreach (var room in map.Rooms)
            {
                foreach (var exit in room.Exits)
                {
                    var arrival = map.Find(exit.To).FindExit(exit.ToExit);
                    Assert.That(arrival.To, Is.EqualTo(room.Id), room.Id + "." + exit.Id);
                    Assert.That(arrival.ToExit, Is.EqualTo(exit.Id), room.Id + "." + exit.Id);
                }
            }
        }

        [Test]
        public void RoomsAndPickupsAreFoundById()
        {
            var map = MapSpec.Default;

            Assert.That(map.Find(MapSpec.PitId).Id, Is.EqualTo(MapSpec.PitId));
            Assert.That(map.Find("nowhere"), Is.Null);
            Assert.That(map.Find(null), Is.Null);
            Assert.That(map.FindPickup("dash-orb").Ability, Is.EqualTo(AbilityCatalog.DashId));
            Assert.That(map.FindPickup("nothing"), Is.Null);
        }

        [Test]
        public void AnExitToAMissingRoomOrExitIsRefused()
        {
            var a = TestContent.PitRoom("a", "nowhere", "west");
            var e = Assert.Throws<ArgumentException>(() => TestContent.Map("a", new Spot(2, 1), TestContent.GoalId, a, TestContent.ClosedGoal()));
            Assert.That(e.Message, Does.Contain("'nowhere'"));

            a = TestContent.PitRoom("a", "b", "north");
            e = Assert.Throws<ArgumentException>(() => TestContent.Map("a", new Spot(2, 1), "b", a, TestContent.WestDoorRoom("b", "a", "east")));
            Assert.That(e.Message, Does.Contain("'north'"));
        }

        [Test]
        public void AnExitMustArriveOnTheOppositeSide()
        {
            var a = TestContent.PitRoom("a", "b", "east");
            var b = new RoomSpec(
                "b",
                TestContent.Of(
                    "########",
                    "#......#",
                    "#......#",
                    "#.......",
                    "#.......",
                    "#.......",
                    "#.......",
                    "########"),
                exits: new[] { new ExitSpec("east", ExitSide.Right, 1, 4, "a", "east") });

            var e = Assert.Throws<ArgumentException>(() => TestContent.Map("a", new Spot(2, 1), "b", a, b));

            Assert.That(e.Message, Does.Contain("must be on the Left edge"));
        }

        [Test]
        public void PickupIdsAreOnePerMap()
        {
            var one = TestContent.Arena("a", pickups: new[] { new PickupSpec("orb", "dash", new Spot(3, 1)) });
            var two = new RoomSpec("g", TestContent.Of("####", "#..#", "#..#", "####"), pickups: new[] { new PickupSpec("orb", "dash", new Spot(1, 1)) });

            var e = Assert.Throws<ArgumentException>(() => TestContent.Map("a", new Spot(2, 1), "g", one, two));

            Assert.That(e.Message, Does.Contain("pickup id 'orb'"));
        }

        [Test]
        public void TheStartAndTheGoalMustBeUsable()
        {
            var a = TestContent.Arena("a");
            var g = TestContent.ClosedGoal();

            Assert.Throws<ArgumentException>(() => TestContent.Map("x", new Spot(2, 1), TestContent.GoalId, a, g));
            Assert.Throws<ArgumentException>(() => TestContent.Map("a", new Spot(2, 0), TestContent.GoalId, a, g));
            Assert.Throws<ArgumentException>(() => TestContent.Map("a", new Spot(40, 1), TestContent.GoalId, a, g));
            Assert.Throws<ArgumentException>(() => TestContent.Map("a", new Spot(2, 1), "x", a, g));
            Assert.Throws<ArgumentException>(() => TestContent.Map("a", new Spot(2, 1), "a", a, g));
            Assert.Throws<ArgumentException>(() => TestContent.Map("a", new Spot(2, 1), TestContent.GoalId, a, g, TestContent.Arena("a")));
            Assert.Throws<ArgumentException>(() => _ = new MapSpec(Array.Empty<RoomSpec>(), "a", new Spot(0, 0), "g"));
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new MapSpec(new[] { a, g }, "a", new Spot(2, 1), TestContent.GoalId, 0f));
        }

        [Test]
        public void ASpotStandsOnTheBottomOfItsCell()
        {
            var spot = new Spot(3, 2);

            Assert.That(spot.Feet(2f), Is.EqualTo(new System.Numerics.Vector2(7f, 4f)));
            var cell = spot.Cell(2f);
            Assert.That(cell.Left, Is.EqualTo(6f));
            Assert.That(cell.Bottom, Is.EqualTo(4f));
            Assert.That(cell.Width, Is.EqualTo(2f));
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new Spot(-1, 0));
        }
    }
}
