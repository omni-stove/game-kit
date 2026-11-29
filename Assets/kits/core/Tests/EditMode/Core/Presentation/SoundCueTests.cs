using System;
using System.Numerics;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class SoundCueTests
    {
        private const string _gunshot = "gunshot";

        [TestCase(0f, SoundCueDirection.Front)]
        [TestCase(22.4f, SoundCueDirection.Front)]
        [TestCase(22.5f, SoundCueDirection.FrontRight)]
        [TestCase(45f, SoundCueDirection.FrontRight)]
        [TestCase(90f, SoundCueDirection.Right)]
        [TestCase(135f, SoundCueDirection.BackRight)]
        [TestCase(180f, SoundCueDirection.Back)]
        [TestCase(225f, SoundCueDirection.BackLeft)]
        [TestCase(270f, SoundCueDirection.Left)]
        [TestCase(315f, SoundCueDirection.FrontLeft)]
        [TestCase(337.4f, SoundCueDirection.FrontLeft)]
        [TestCase(337.5f, SoundCueDirection.Front)]
        [TestCase(359.9f, SoundCueDirection.Front)]
        [TestCase(-90f, SoundCueDirection.Left)]
        [TestCase(-0.1f, SoundCueDirection.Front)]
        [TestCase(720f + 180f, SoundCueDirection.Back)]
        public void TheScreenAngleIsSplitIntoEightDirections(float degrees, SoundCueDirection expected)
        {
            Assert.That(SoundCue.DirectionOf(degrees), Is.EqualTo(expected));
        }

        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        [TestCase(float.NegativeInfinity)]
        public void ANonFiniteAngleHasNoDirection(float degrees)
        {
            Assert.That(SoundCue.DirectionOf(degrees), Is.EqualTo(SoundCueDirection.None));
        }

        [Test]
        public void ASoundAheadIsInFrontAtItsDistance()
        {
            Assert.That(SoundCue.TryLocate(_gunshot, Vector3.Zero, 0f, new Vector3(0f, 0f, 10f), 100f, out var cue), Is.True);

            Assert.That(cue.KindId, Is.EqualTo("gunshot"));
            Assert.That(cue.Direction, Is.EqualTo(SoundCueDirection.Front));
            Assert.That(cue.HasDistance, Is.True);
            Assert.That(cue.Distance, Is.EqualTo(10f).Within(1e-4f));
        }

        // 3-4-5 の直角三角形で、高さの差も距離に入る
        [Test]
        public void TheDistanceCountsTheHeightButTheDirectionDoesNot()
        {
            SoundCue.TryLocate(_gunshot, Vector3.Zero, 0f, new Vector3(3f, 4f, 0f), 100f, out var cue);

            Assert.That(cue.Distance, Is.EqualTo(5f).Within(1e-4f));
            Assert.That(cue.Direction, Is.EqualTo(SoundCueDirection.Right));
        }

        // +Z を向いて -X・-Z の方 (左後ろ) で鳴る
        [Test]
        public void ASoundFromBehindOnTheLeftIsBackLeft()
        {
            SoundCue.TryLocate(_gunshot, Vector3.Zero, 0f, new Vector3(-5f, 1f, -5f), 100f, out var cue);

            Assert.That(cue.Direction, Is.EqualTo(SoundCueDirection.BackLeft));
        }

        // 向きは聞いている人の向きで決まる。+X を向けば -X の音は後ろ、+Z の音は左
        [Test]
        public void TheDirectionFollowsTheListenerYaw()
        {
            SoundCue.TryLocate("footstep", Vector3.Zero, 90f, new Vector3(-8f, 0f, 0f), 30f, out var behind);
            SoundCue.TryLocate("footstep", Vector3.Zero, 90f, new Vector3(0f, 0f, 8f), 30f, out var left);
            SoundCue.TryLocate("footstep", Vector3.Zero, -270f, new Vector3(0f, 0f, 8f), 30f, out var wrappedLeft);

            Assert.That(behind.Direction, Is.EqualTo(SoundCueDirection.Back));
            Assert.That(left.Direction, Is.EqualTo(SoundCueDirection.Left));
            Assert.That(wrappedLeft.Direction, Is.EqualTo(SoundCueDirection.Left));
        }

        // 聞いている人が (10, 0, 10) にいても、向きと距離は聞いている人から見て決まる
        [Test]
        public void TheDirectionAndDistanceAreFromTheListener()
        {
            SoundCue.TryLocate(_gunshot, new Vector3(10f, 0f, 10f), 0f, new Vector3(16f, 0f, 18f), 100f, out var cue);

            Assert.That(cue.Distance, Is.EqualTo(10f).Within(1e-4f));
            Assert.That(cue.Direction, Is.EqualTo(SoundCueDirection.FrontRight));
        }

        [Test]
        public void ASoundBeyondItsAudibleDistanceIsNotHeard()
        {
            Assert.That(SoundCue.TryLocate("footstep", Vector3.Zero, 0f, new Vector3(0f, 0f, 30.5f), 30f, out var missed), Is.False);
            Assert.That(missed.KindId, Is.Null);
            Assert.That(SoundCue.TryLocate("footstep", Vector3.Zero, 0f, new Vector3(0f, 0f, 30f), 30f, out _), Is.True, "the edge is still heard");
            Assert.That(SoundCue.TryLocate("footstep", Vector3.Zero, 0f, new Vector3(0f, 0f, 1f), float.NaN, out _), Is.False);
        }

        [Test]
        public void AnUnlocatedSoundHasNoDirectionOrDistance()
        {
            Assert.That(SoundCue.TryLocate("reload", Vector3.Zero, 0f, null, 0f, out var cue), Is.True);

            Assert.That(cue.KindId, Is.EqualTo("reload"));
            Assert.That(cue.Direction, Is.EqualTo(SoundCueDirection.None));
            Assert.That(cue.HasDistance, Is.False);
            Assert.That(float.IsNaN(cue.Distance), Is.True);
            Assert.That(cue.IsFarAt(0.001f), Is.False);
        }

        [Test]
        public void ASoundStraightAboveHasNoDirection()
        {
            SoundCue.TryLocate("explosion", Vector3.Zero, 0f, new Vector3(0f, 5f, 0f), 100f, out var cue);

            Assert.That(cue.Direction, Is.EqualTo(SoundCueDirection.None));
            Assert.That(cue.Distance, Is.EqualTo(5f).Within(1e-4f));
        }

        [Test]
        public void ANonFiniteListenerYawGivesNoDirectionButKeepsTheDistance()
        {
            SoundCue.TryLocate(_gunshot, Vector3.Zero, float.NaN, new Vector3(0f, 0f, 7f), 100f, out var cue);

            Assert.That(cue.Direction, Is.EqualTo(SoundCueDirection.None));
            Assert.That(cue.Distance, Is.EqualTo(7f).Within(1e-4f));
        }

        [Test]
        public void ANonFiniteSourceIsNotHeard()
        {
            Assert.That(SoundCue.TryLocate(_gunshot, Vector3.Zero, 0f, new Vector3(float.NaN, 0f, 0f), 100f, out _), Is.False);
            Assert.That(SoundCue.TryLocate(_gunshot, Vector3.Zero, 0f, new Vector3(float.PositiveInfinity, 0f, 0f), 100f, out _), Is.False);
        }

        [Test]
        public void ASoundIsFarFromTheGivenDistanceOn()
        {
            SoundCue.TryLocate(_gunshot, Vector3.Zero, 0f, new Vector3(0f, 0f, 40f), 120f, out var edge);
            SoundCue.TryLocate(_gunshot, Vector3.Zero, 0f, new Vector3(0f, 0f, 39f), 120f, out var near);

            Assert.That(edge.IsFarAt(40f), Is.True);
            Assert.That(near.IsFarAt(40f), Is.False);
            Assert.That(near.IsFarAt(20f), Is.True);
        }

        [Test]
        public void TheKindIdIsTrimmed()
        {
            SoundCue.TryLocate(" gunshot ", Vector3.Zero, 0f, new Vector3(0f, 0f, 1f), 10f, out var cue);

            Assert.That(cue.KindId, Is.EqualTo("gunshot"));
        }

        [Test]
        public void AMissingKindIdIsRefusedEvenWhenTheSoundIsNotHeard()
        {
            Assert.Throws<ArgumentException>(() => SoundCue.TryLocate(null, Vector3.Zero, 0f, null, 10f, out _));
            Assert.Throws<ArgumentException>(() => SoundCue.TryLocate(" ", Vector3.Zero, 0f, new Vector3(0f, 0f, 1f), 10f, out _));
            Assert.Throws<ArgumentException>(() => SoundCue.TryLocate(string.Empty, Vector3.Zero, 0f, new Vector3(0f, 0f, 99f), 10f, out _));
        }

        [Test]
        public void TheConstructorRefusesBadValues()
        {
            Assert.Throws<ArgumentException>(() => new SoundCue(null, SoundCueDirection.Front, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SoundCue(_gunshot, (SoundCueDirection)99, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SoundCue(_gunshot, SoundCueDirection.Front, -1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SoundCue(_gunshot, SoundCueDirection.Front, float.PositiveInfinity));
            Assert.DoesNotThrow(() => new SoundCue(_gunshot, SoundCueDirection.None, float.NaN));
            Assert.DoesNotThrow(() => new SoundCue(_gunshot, SoundCueDirection.Front, 0f));
        }
    }
}
