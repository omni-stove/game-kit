using System;
using GameKit.Core;
using GameKit.World;
using NUnit.Framework;

namespace Platformer.Core.Tests
{
    public sealed class SpecTests
    {
        [Test]
        public void GravityAndTheTakeOffSpeedFollowFromTheJumpHeightAndTime()
        {
            var spec = new Spec(jump: new JumpArc(4f, 0.5f), wallJumpHeight: 2f, doubleJumpHeight: 1f);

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
            Assert.That(spec.Jump, Is.SameAs(Spec.DefaultJump));
            Assert.That(spec.JumpHeight, Is.EqualTo(Spec.DefaultJumpHeight));
            Assert.That(spec.JumpApexSeconds, Is.EqualTo(Spec.DefaultJumpApexSeconds));
            Assert.That(spec.AirJumps, Is.EqualTo(Spec.DefaultAirJumps));
            Assert.That(spec.DashSpeed, Is.EqualTo(Spec.DefaultDashSpeed));
        }

        [Test]
        public void AWallJumpHeightTooLargeForTheGravityIsRefusedByItsItem()
        {
            // 重力 2e38 で 3e38 の高さへ上がる速さは √(1.2e77) ≈ 3.5e38 で、float に収まらない。
            var e = Assert.Throws<ArgumentOutOfRangeException>(() => _ = new Spec(jump: new JumpArc(1e38f, 1f), wallJumpHeight: 3e38f));

            Assert.That(e.ParamName, Is.EqualTo("wallJumpHeight"));
        }

        // 秒から刻みへの丸めは core の FixedStep.TicksFor にそろえる。ちょうどの秒が浮動小数の誤差で 1 刻み長くならず、0 秒に近くても 1 刻みは続く。
        [TestCase(0.15f, 60, 9)]
        [TestCase(0.1f, 30, 3)]
        [TestCase(0.11f, 60, 7)]
        [TestCase(0.001f, 60, 1)]
        public void TheDashIsCountedInWholeSteps(float seconds, int stepsPerSecond, int expected)
        {
            var spec = new Spec(stepsPerSecond: stepsPerSecond, dashSeconds: seconds);

            Assert.That(spec.DashSteps, Is.EqualTo(expected));
            Assert.That(spec.DashSteps, Is.EqualTo(FixedStep.TicksFor(seconds, stepsPerSecond)));
        }
    }
}
