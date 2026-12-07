using System;
using GameKit.World;
using NUnit.Framework;

namespace Action3D.Core.Tests
{
    public sealed class SpecTests
    {
        [Test]
        public void TheGravityAndTheTakeOffSpeedsComeFromTheHeightsAndTheApexTime()
        {
            var spec = new Spec(jump: new JumpArc(3f, 0.4f), doubleJumpHeight: 2f, wallJumpHeight: 2.5f);

            // 3 の高さへ 0.4 秒で着く: 重力 2·3/0.4² = 37.5、踏み切り 2·3/0.4 = 15。
            Assert.That(spec.Gravity, Is.EqualTo(37.5f).Within(1e-4f));
            Assert.That(spec.JumpSpeed, Is.EqualTo(15f).Within(1e-4f));

            // 重力 37.5 で 2 と 2.5 の高さまで上がる速さ。
            Assert.That(spec.DoubleJumpSpeed, Is.EqualTo((float)Math.Sqrt(150.0)).Within(1e-4f));
            Assert.That(spec.WallJumpVerticalSpeed, Is.EqualTo((float)Math.Sqrt(187.5)).Within(1e-4f));
        }

        [TestCase(0.15f, 60, 9)]
        [TestCase(0f, 60, 0)]
        [TestCase(0.1f, 30, 3)]
        [TestCase(0.11f, 60, 7)]
        public void TheGroundPoundHangIsCountedInWholeSteps(float seconds, int stepsPerSecond, int expected)
        {
            var spec = new Spec(stepsPerSecond: stepsPerSecond, groundPoundHangSeconds: seconds);

            Assert.That(spec.GroundPoundHangSteps, Is.EqualTo(expected));
        }

        [Test]
        public void TheDefaultJumpIsTheKitsOwnHeightAndApexTime()
        {
            Assert.That(Spec.Default.Jump, Is.SameAs(Spec.DefaultJump));
            Assert.That(Spec.Default.JumpHeight, Is.EqualTo(Spec.DefaultJumpHeight));
            Assert.That(Spec.Default.JumpApexSeconds, Is.EqualTo(Spec.DefaultJumpApexSeconds));
            Assert.That(Spec.Default.Gravity, Is.EqualTo(Spec.DefaultJump.Gravity));
            Assert.That(Spec.Default.JumpSpeed, Is.EqualTo(Spec.DefaultJump.JumpSpeed));
        }

        [Test]
        public void AHeightTooLargeForTheGravityIsRefusedByItsItem()
        {
            // 重力 2e38 で 3e38 の高さへ上がる速さは √(1.2e77) ≈ 3.5e38 で、float に収まらない。
            var e = Assert.Throws<ArgumentOutOfRangeException>(() => _ = new Spec(jump: new JumpArc(1e38f, 1f), stompBounceHeight: 3e38f));

            Assert.That(e.ParamName, Is.EqualTo("stompBounceHeight"));
        }
    }
}
