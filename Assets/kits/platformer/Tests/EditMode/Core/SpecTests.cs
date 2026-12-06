using System;
using NUnit.Framework;

namespace Platformer.Core.Tests
{
    public sealed class SpecTests
    {
        [Test]
        public void GravityAndTheTakeOffSpeedFollowFromTheJumpHeightAndTime()
        {
            var spec = new Spec(jumpHeight: 4f, jumpApexSeconds: 0.5f, wallJumpHeight: 2f, doubleJumpHeight: 1f);

            // 高さ h に t 秒で着くには、重力 2h/t² と踏み切り 2h/t が要る。
            Assert.That(spec.Gravity, Is.EqualTo(32f).Within(1e-4f));
            Assert.That(spec.JumpSpeed, Is.EqualTo(16f).Within(1e-4f));

            // 同じ重力で高さ h に上がるには √(2gh) が要る。
            Assert.That(spec.WallJumpVerticalSpeed, Is.EqualTo(8f * (float)Math.Sqrt(2.0)).Within(1e-4f));
            Assert.That(spec.DoubleJumpSpeed, Is.EqualTo(8f).Within(1e-4f));
        }

        [Test]
        public void TheStepIsOneOverTheStepsPerSecond()
        {
            Assert.That(new Spec(stepsPerSecond: 50).StepSeconds, Is.EqualTo(0.02f));
        }

        [Test]
        public void TheDefaultsAreTheDeclaredConstants()
        {
            var spec = Spec.Default;

            Assert.That(spec.StepsPerSecond, Is.EqualTo(Spec.DefaultStepsPerSecond));
            Assert.That(spec.JumpHeight, Is.EqualTo(Spec.DefaultJumpHeight));
            Assert.That(spec.AirJumps, Is.EqualTo(Spec.DefaultAirJumps));
            Assert.That(spec.DashSpeed, Is.EqualTo(Spec.DefaultDashSpeed));
        }

        [Test]
        public void AJumpHeightTooLargeForItsTimeIsRefused()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new Spec(jumpHeight: float.MaxValue, jumpApexSeconds: 1e-10f));
        }
    }
}
