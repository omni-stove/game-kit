using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;

namespace Action3D.Core.Tests
{
    public sealed class GameDoorTests
    {
        private static readonly string[] _enteredA = { "a via door.a" };

        private static readonly string[] _openedFinal = { "hub/door.final" };

        private static readonly PickupSpec[] _stars =
        {
            TestWorld.Star("a.1", -5f, 5f),
            TestWorld.Star("a.2", 0f, 5f),
            TestWorld.Star("a.3", 5f, 5f),
        };

        // 扉 0 は星無しで a へ、扉 1 は星 3 個で final へ。
        private static Content ThreeStarDoor()
        {
            return TestWorld.With(
                null,
                TestWorld.Hub(
                    new DoorSpec("door.a", "a", 0, TestWorld.DoorArea(0)),
                    new DoorSpec("door.final", "final", 3, TestWorld.DoorArea(1))),
                TestWorld.Level("a", _stars),
                TestWorld.Level("final", new[] { TestWorld.Star("final.1", 0f, 5f) }));
        }

        [Test]
        public void ADoorNeedingThreeStarsStaysClosedAtTwoAndOpensAtTheThird()
        {
            var lines = new List<string>();
            var game = new Game(ThreeStarDoor(), log: lines.Add);
            var opened = new List<string>();
            game.DoorOpened += (stage, door) => opened.Add(stage.Id + "/" + door.Id);
            var final = game.World.Hub.FindDoor("door.final");

            Assert.That(game.IsOpen(game.World.Hub.FindDoor("door.a")), Is.True);
            Assert.That(game.IsOpen(final), Is.False);

            TestWorld.FetchStar(game, 0, _stars[0]);
            TestWorld.FetchStar(game, 0, _stars[1]);

            Assert.That(game.StarCount, Is.EqualTo(2));
            Assert.That(game.IsOpen(final), Is.False);
            Assert.That(opened, Is.Empty);

            TestWorld.FetchStar(game, 0, _stars[2]);

            Assert.That(game.StarCount, Is.EqualTo(3));
            Assert.That(game.IsOpen(final), Is.True);
            Assert.That(opened, Is.EqualTo(_openedFinal));
            Assert.That(lines, Does.Contain("[Action3D] door 'door.final' in stage 'hub' to stage 'final' opened at 3 stars"));
        }

        [Test]
        public void AClosedDoorIsAWallAndAnOpenDoorLeadsIntoItsStage()
        {
            var game = new Game(ThreeStarDoor());
            var entered = new List<string>();
            game.StageEntered += (stage, door) => entered.Add(stage.Id + (door == null ? string.Empty : " via " + door.Id));

            // 閉じた扉 1 (x 4..6, z 10..11) へ正面から走る。
            game.Player.Place(new Vector3(5f, 0f, 5f));
            TestWorld.Frames(game, PlayerRunTests.Move(0f, 1f), 90);

            Assert.That(game.Current.Id, Is.EqualTo(TestWorld.HubId));
            Assert.That(game.Player.Feet.Z, Is.EqualTo(10f - Spec.Default.BodyRadius).Within(1e-3f));
            Assert.That(entered, Is.Empty);

            // 開いた扉 0 (x 0..2) へ同じように走る。
            game.Player.Place(new Vector3(1f, 0f, 5f));
            TestWorld.Until(game, g => g.Current.Id != TestWorld.HubId, PlayerRunTests.Move(0f, 1f), 120);

            Assert.That(game.Current.Id, Is.EqualTo("a"));
            Assert.That(entered, Is.EqualTo(_enteredA));
            Assert.That(game.Player.Feet, Is.EqualTo(Vector3.Zero));
            Assert.That(game.Player.LastCheckpoint, Is.Null);
        }

        [Test]
        public void ADoorNeedingMoreStarsThanThereAreIsRefused()
        {
            Assert.That(
                () => new WorldSpec(TestWorld.HubId, new[]
                {
                    TestWorld.Hub(new DoorSpec("door.a", "a", 2, TestWorld.DoorArea(0))),
                    TestWorld.Level("a", new[] { TestWorld.Star("a.1", 0f, 5f) }),
                }),
                Throws.ArgumentException.With.Message.Contains("needs 2 stars, but there are only 1"));
        }

        [Test]
        public void ADoorToAMissingStageIsRefused()
        {
            Assert.That(
                () => new WorldSpec(TestWorld.HubId, new[]
                {
                    TestWorld.Hub(new DoorSpec("door.a", "nowhere", 0, TestWorld.DoorArea(0))),
                    TestWorld.Level("a", new[] { TestWorld.Star("a.1", 0f, 5f) }),
                }),
                Throws.ArgumentException.With.Message.Contains("'nowhere', which is not in the stages"));
        }

        [Test]
        public void AStartInsideADoorIsRefused()
        {
            var world = new WorldSpec(TestWorld.HubId, new[]
            {
                TestWorld.Hub(new DoorSpec("door.a", "a", 0, Stages.Box(-1f, 0f, -1f, 1f, 3f, 1f))),
                TestWorld.Level("a", new[] { TestWorld.Star("a.1", 0f, 5f) }),
            });

            Assert.That(
                () => new Content(Spec.Default, TestWorld.Enemies(), world),
                Throws.ArgumentException.With.Message.Contains("starts the player inside door 'door.a'"));
        }
    }
}
