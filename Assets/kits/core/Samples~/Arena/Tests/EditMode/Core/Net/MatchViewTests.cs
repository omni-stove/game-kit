using System.Numerics;
using GameKit.Samples.Arena.Core.Net;
using NUnit.Framework;

namespace GameKit.Samples.Arena.Core.Tests.Net
{
    // Unity の EditMode テストと dotnet/GameKit.Samples.Arena.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class MatchViewTests
    {
        [Test]
        public void TheViewStartsEmpty()
        {
            var view = new MatchView();

            Assert.That(view.HasPose, Is.False);
            Assert.That(view.TryGetRobot(NetSeats.HostRobotId, out _), Is.False);
        }

        [Test]
        public void PositionsAreBlendedBetweenTwoSnapshots()
        {
            var view = new MatchView();
            view.Blend(ArenaSnapshotTests.Build(10, 0f, 0f), ArenaSnapshotTests.Build(11, 2f, 4f), 0.25f);

            Assert.That(view.TryGetRobot(NetSeats.HostRobotId, out var first), Is.True);
            Assert.That(first.Position.X, Is.EqualTo(0.5f).Within(1e-5f));
            Assert.That(view.Shots.Count, Is.EqualTo(1));
            Assert.That(view.Shots[0].Position.Z, Is.EqualTo(1f).Within(1e-5f));
        }

        [Test]
        public void HealthAndDownShowTheOlderSnapshotUntilTheNewerIsReached()
        {
            var from = ArenaSnapshotTests.Build(10, 0f, 0f);
            var to = ArenaSnapshotTests.Build(11, 0f, 0f);
            to.Robots[1].Health = 10;
            var view = new MatchView();

            view.Blend(from, to, 0.9f);
            view.TryGetRobot(NetSeats.GuestRobotId, out var before);
            view.Blend(from, to, 1f);
            view.TryGetRobot(NetSeats.GuestRobotId, out var after);

            Assert.That(before.Health, Is.EqualTo(80));
            Assert.That(after.Health, Is.EqualTo(10));
            Assert.That(after.HealthRatio, Is.EqualTo(10f / 90f));
            Assert.That(before.IsInvulnerable, Is.True);
        }

        [Test]
        public void AShotOnlyInTheNewerSnapshotIsNotShownYet()
        {
            var view = new MatchView();

            view.Blend(ArenaSnapshotTests.Build(10, 0f, 0f, withShot: false), ArenaSnapshotTests.Build(11, 0f, 0f), 0.5f);

            Assert.That(view.Shots.Count, Is.Zero);
        }

        [Test]
        public void TheFacingStaysAUnitVector()
        {
            var from = ArenaSnapshotTests.Build(10, 0f, 0f);
            var to = ArenaSnapshotTests.Build(11, 0f, 0f);
            to.Robots[0].Facing = new Vector3(1f, 0f, 0f);
            var view = new MatchView();

            view.Blend(from, to, 0.5f);
            view.TryGetRobot(NetSeats.HostRobotId, out var first);

            Assert.That(first.Facing.Length(), Is.EqualTo(1f).Within(1e-5f));
        }
    }
}
