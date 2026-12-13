using System;
using System.Numerics;
using GameKit.Core;
using NUnit.Framework;

namespace TopDown.Core.Tests
{
    // Unity の EditMode テストと dotnet/TopDown.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class PosesTests
    {
        private static readonly Vector3 _defaultScreenUp = Poses.ScreenUp(Spec.DefaultCameraOffset);

        [TestCase(false, false, false, false, Pose.Idle)]
        [TestCase(false, false, false, true, Pose.Walk)]
        [TestCase(false, false, true, true, Pose.Attack)]
        [TestCase(false, true, true, true, Pose.Hurt)]
        [TestCase(true, true, true, true, Pose.Dead)]
        [TestCase(true, false, false, false, Pose.Dead)]
        [TestCase(false, true, false, false, Pose.Hurt)]
        [TestCase(false, false, true, false, Pose.Attack)]
        public void TheStrongestStateWins(bool dead, bool hurt, bool attacking, bool moving, Pose expected)
        {
            Assert.That(Poses.Of(dead, hurt, attacking, moving), Is.EqualTo(expected));
        }

        [TestCase(Pose.Idle, Heading.Down, "idle.down")]
        [TestCase(Pose.Walk, Heading.Left, "walk.left")]
        [TestCase(Pose.Attack, Heading.Right, "attack.right")]
        [TestCase(Pose.Hurt, Heading.Up, "hurt.up")]
        [TestCase(Pose.Dead, Heading.Down, "dead.down")]
        public void TheStateKeyJoinsThePoseAndTheHeading(Pose pose, Heading heading, string expected)
        {
            Assert.That(Poses.StateKey(pose, heading), Is.EqualTo(expected));
        }

        [Test]
        public void UnknownPosesAndHeadingsAreRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Poses.Key((Pose)99));
            Assert.Throws<ArgumentOutOfRangeException>(() => Poses.Key((Heading)99));
        }

        [TestCase(0f, 1f, Heading.Up)]
        [TestCase(0f, -1f, Heading.Down)]
        [TestCase(1f, 0f, Heading.Right)]
        [TestCase(-1f, 0f, Heading.Left)]
        [TestCase(0.8f, 0.6f, Heading.Right)]
        [TestCase(-0.6f, -0.8f, Heading.Down)]
        [TestCase(1f, 1f, Heading.Up)]
        [TestCase(-1f, -1f, Heading.Down)]
        public void WithTheDefaultCameraTheFarSideOfTheRoomIsUp(float x, float z, Heading expected)
        {
            Assert.That(Poses.HeadingOf(new Vector3(x, 0f, z), _defaultScreenUp), Is.EqualTo(expected));
        }

        [Test]
        public void TheHeadingFollowsWhereTheCameraStands()
        {
            // カメラが +x 側から -x の方を見下ろすと、画面の上は -x、右は +z になる。
            var screenUp = Poses.ScreenUp(new Vector3(7f, 14f, 0f));

            Assert.That(Poses.HeadingOf(new Vector3(-1f, 0f, 0f), screenUp), Is.EqualTo(Heading.Up));
            Assert.That(Poses.HeadingOf(new Vector3(1f, 0f, 0f), screenUp), Is.EqualTo(Heading.Down));
            Assert.That(Poses.HeadingOf(new Vector3(0f, 0f, 1f), screenUp), Is.EqualTo(Heading.Right));
            Assert.That(Poses.HeadingOf(new Vector3(0f, 0f, -1f), screenUp), Is.EqualTo(Heading.Left));
        }

        [Test]
        public void ACameraStraightAboveTreatsPlusZAsUp()
        {
            var screenUp = Poses.ScreenUp(new Vector3(0f, 10f, 0f));

            Assert.That(Poses.HeadingOf(new Vector3(0f, 0f, 1f), screenUp), Is.EqualTo(Heading.Up));
            Assert.That(Poses.HeadingOf(new Vector3(1f, 0f, 0f), screenUp), Is.EqualTo(Heading.Right));
        }

        [Test]
        public void AFacingWithoutAHorizontalDirectionLooksDown()
        {
            Assert.That(Poses.HeadingOf(Vector3.Zero, _defaultScreenUp), Is.EqualTo(Heading.Down));
            Assert.That(Poses.HeadingOf(new Vector3(0f, 1f, 0f), _defaultScreenUp), Is.EqualTo(Heading.Down));
        }

        [Test]
        public void TheClipWithTheHeadingIsPickedFirstThenThePoseThenTheFallback()
        {
            var map = new FlipbookStateMap(
                new[]
                {
                    new FlipbookStateClip("walk.left", "walk-side"),
                    new FlipbookStateClip("walk", "walk-front"),
                    new FlipbookStateClip("attack", "slash"),
                },
                "stand");

            Assert.That(Poses.ClipFor(map, Pose.Walk, Heading.Left), Is.EqualTo("walk-side"));
            Assert.That(Poses.ClipFor(map, Pose.Walk, Heading.Down), Is.EqualTo("walk-front"));
            Assert.That(Poses.ClipFor(map, Pose.Attack, Heading.Up), Is.EqualTo("slash"));
            Assert.That(Poses.ClipFor(map, Pose.Hurt, Heading.Right), Is.EqualTo("stand"));
            Assert.That(Poses.ClipFor(map, Pose.Idle, Heading.Down), Is.EqualTo("stand"));
        }

        [Test]
        public void WithoutAFallbackAnUnlistedPoseGivesNoClip()
        {
            var map = new FlipbookStateMap(new[] { new FlipbookStateClip("walk", "walk") });

            Assert.That(Poses.ClipFor(map, Pose.Idle, Heading.Down), Is.Empty);
            Assert.That(Poses.ClipFor(FlipbookStateMap.Empty, Pose.Walk, Heading.Left), Is.Empty);
        }

        [Test]
        public void TheDefaultTableNamesEachPoseByItsKey()
        {
            // Unity の .NET には Enum.GetValues<TEnum>() が無いので、dotnet でだけ出る CA2263 を止める
#pragma warning disable CA2263
            foreach (Pose pose in Enum.GetValues(typeof(Pose)))
#pragma warning restore CA2263
            {
                Assert.That(Poses.ClipFor(Spec.DefaultFlipbookStates, pose, Heading.Left), Is.EqualTo(Poses.Key(pose)), pose.ToString());
            }
        }

        [Test]
        public void TheTableIsRequired()
        {
            Assert.Throws<ArgumentNullException>(() => Poses.ClipFor(null, Pose.Idle, Heading.Down));
            Assert.Throws<ArgumentNullException>(() => Poses.Of((Player)null));
            Assert.Throws<ArgumentNullException>(() => Poses.Of((Enemy)null));
        }
    }
}
