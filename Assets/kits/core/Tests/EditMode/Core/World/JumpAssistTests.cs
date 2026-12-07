using System;
using GameKit.World;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class JumpAssistTests
    {
        private const float _tolerance = 1e-6f;

        [TestCase(true, 0.1f, false)]
        [TestCase(false, 0.1f, true)]
        [TestCase(false, 0f, false)]
        public void TheGraceIsOpenOnlyInTheAirWithTimeLeft(bool grounded, float left, bool open)
        {
            Assert.That(JumpGrace.IsOpen(grounded, left), Is.EqualTo(open));
        }

        [TestCase(true, 0f, true)]
        [TestCase(false, 0.05f, true)]
        [TestCase(false, 0f, false)]
        public void AGroundJumpWorksOnTheGroundOrWithinTheGrace(bool grounded, float left, bool can)
        {
            Assert.That(JumpGrace.CanGroundJump(grounded, left), Is.EqualTo(can));
        }

        [Test]
        public void TickingOnTheGroundRefillsTheGrace()
        {
            Assert.That(JumpGrace.Tick(0f, true, 0.1f, 0.02f), Is.EqualTo(0.1f));
        }

        [Test]
        public void TickingInTheAirCountsDownAndStopsAtZero()
        {
            Assert.That(JumpGrace.Tick(0.1f, false, 0.1f, 0.04f), Is.EqualTo(0.06f).Within(_tolerance));
            Assert.That(JumpGrace.Tick(0.03f, false, 0.1f, 0.04f), Is.Zero);
        }

        [Test]
        public void SteppingWithAPressClosesTheGrace()
        {
            Assert.That(JumpGrace.Step(0.08f, false, true, 0.1f, 0.02f), Is.Zero);
            Assert.That(JumpGrace.Step(0.08f, true, true, 0.1f, 0.02f), Is.Zero);
        }

        [Test]
        public void SteppingFromTheGroundKeepsTheWholeGraceForTheTickItLeft()
        {
            Assert.That(JumpGrace.Step(0f, true, false, 0.1f, 0.02f), Is.EqualTo(0.1f));
        }

        [Test]
        public void SteppingInTheAirCountsDown()
        {
            Assert.That(JumpGrace.Step(0.25f, false, false, 0.3f, 0.1f), Is.EqualTo(0.15f).Within(_tolerance));
            Assert.That(JumpGrace.Step(0.05f, false, false, 0.3f, 0.1f), Is.Zero);
        }

        [Test]
        public void ANoGraceSettingNeverOpens()
        {
            var left = JumpGrace.Step(0f, true, false, 0f, 0.02f);

            Assert.That(left, Is.Zero);
            Assert.That(JumpGrace.IsOpen(false, left), Is.False);
        }

        [Test]
        public void TheGraceRefusesNegativeOrNonFiniteTimes()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => JumpGrace.Step(-0.1f, false, false, 0.1f, 0.02f));
            Assert.Throws<ArgumentOutOfRangeException>(() => JumpGrace.Step(float.NaN, false, false, 0.1f, 0.02f));
            Assert.Throws<ArgumentOutOfRangeException>(() => JumpGrace.Step(0f, false, false, -0.1f, 0.02f));
            Assert.Throws<ArgumentOutOfRangeException>(() => JumpGrace.Step(0f, false, false, 0.1f, -0.02f));
            Assert.Throws<ArgumentOutOfRangeException>(() => JumpGrace.Tick(0f, false, float.PositiveInfinity, 0.02f));
            Assert.Throws<ArgumentOutOfRangeException>(() => JumpGrace.Tick(0f, false, 0.1f, float.NaN));
        }

        [TestCase(true, 0f, true)]
        [TestCase(false, 0.05f, true)]
        [TestCase(false, 0f, false)]
        public void AJumpIsWantedWhenPressedOrStillBuffered(bool pressed, float left, bool wants)
        {
            Assert.That(JumpBuffer.Wants(pressed, left), Is.EqualTo(wants));
        }

        [Test]
        public void AJumpThatFailedIsBufferedForTheConfiguredTime()
        {
            Assert.That(JumpBuffer.Step(0f, true, false, 0.12f, 0.02f), Is.EqualTo(0.12f));
        }

        [Test]
        public void JumpingDropsTheBuffer()
        {
            Assert.That(JumpBuffer.Step(0.1f, true, true, 0.12f, 0.02f), Is.Zero);
            Assert.That(JumpBuffer.Step(0.1f, false, true, 0.12f, 0.02f), Is.Zero);
        }

        [Test]
        public void TheBufferCountsDownAndStopsAtZero()
        {
            Assert.That(JumpBuffer.Step(0.12f, false, false, 0.12f, 0.02f), Is.EqualTo(0.1f).Within(_tolerance));
            Assert.That(JumpBuffer.Step(0.01f, false, false, 0.12f, 0.02f), Is.Zero);
        }

        [Test]
        public void TheBufferRefusesNegativeOrNonFiniteTimes()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => JumpBuffer.Step(-0.1f, false, false, 0.12f, 0.02f));
            Assert.Throws<ArgumentOutOfRangeException>(() => JumpBuffer.Step(0f, true, false, float.NaN, 0.02f));
            Assert.Throws<ArgumentOutOfRangeException>(() => JumpBuffer.Step(0f, false, false, 0.12f, float.PositiveInfinity));
        }

        [Test]
        public void AirJumpsAreUsedUpToTheLimit()
        {
            var first = AirJump.TryUse(0, 2, out var firstJumped);
            var second = AirJump.TryUse(first, 2, out var secondJumped);
            var third = AirJump.TryUse(second, 2, out var thirdJumped);

            Assert.That(first, Is.EqualTo(1));
            Assert.That(firstJumped, Is.True);
            Assert.That(second, Is.EqualTo(2));
            Assert.That(secondJumped, Is.True);
            Assert.That(third, Is.EqualTo(2));
            Assert.That(thirdJumped, Is.False);
            Assert.That(AirJump.Left(second, 2), Is.Zero);
        }

        [Test]
        public void TheLeftAirJumpsFollowALoweredLimit()
        {
            Assert.That(AirJump.Left(0, 1), Is.EqualTo(1));
            Assert.That(AirJump.Left(2, 1), Is.Zero);
        }

        [Test]
        public void ANoAirJumpSettingNeverJumpsInTheAir()
        {
            var used = AirJump.Step(0, false, false, true, 0, out var jumped);

            Assert.That(used, Is.Zero);
            Assert.That(jumped, Is.False);
        }

        [Test]
        public void SteppingInTheAirWithAPressUsesOneAirJump()
        {
            var used = AirJump.Step(0, false, false, true, 1, out var jumped);

            Assert.That(used, Is.EqualTo(1));
            Assert.That(jumped, Is.True);
        }

        [Test]
        public void APressWithinTheGraceIsNotAnAirJump()
        {
            var used = AirJump.Step(0, false, true, true, 1, out var jumped);

            Assert.That(used, Is.Zero);
            Assert.That(jumped, Is.False);
        }

        [Test]
        public void NoPressKeepsTheCount()
        {
            var used = AirJump.Step(1, false, false, false, 2, out var jumped);

            Assert.That(used, Is.EqualTo(1));
            Assert.That(jumped, Is.False);
        }

        [Test]
        public void TouchingTheGroundResetsTheCountWithoutJumping()
        {
            var used = AirJump.Step(2, true, false, true, 2, out var jumped);

            Assert.That(used, Is.Zero);
            Assert.That(jumped, Is.False);
        }

        [Test]
        public void AirJumpsRefuseNegativeCounts()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => AirJump.Step(-1, false, false, true, 1, out _));
            Assert.Throws<ArgumentOutOfRangeException>(() => AirJump.TryUse(0, -1, out _));
            Assert.Throws<ArgumentOutOfRangeException>(() => AirJump.Left(-1, 1));
        }
    }
}
