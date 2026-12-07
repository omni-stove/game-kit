using System;
using GameKit.World;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class JumpArcTests
    {
        [Test]
        public void TheGravityAndTheTakeOffSpeedComeFromTheHeightAndTheApexTime()
        {
            var arc = new JumpArc(3f, 0.4f);

            // 3 の高さへ 0.4 秒で着く: 重力 2·3/0.4² = 37.5、踏み切り 2·3/0.4 = 15。
            Assert.That(arc.JumpHeight, Is.EqualTo(3f));
            Assert.That(arc.JumpApexSeconds, Is.EqualTo(0.4f));
            Assert.That(arc.Gravity, Is.EqualTo(37.5f).Within(1e-4f));
            Assert.That(arc.JumpSpeed, Is.EqualTo(15f).Within(1e-4f));
        }

        [Test]
        public void TheDefaultIsThreeHighInFourTenthsOfASecond()
        {
            Assert.That(JumpArc.Default.JumpHeight, Is.EqualTo(JumpArc.DefaultJumpHeight));
            Assert.That(JumpArc.Default.JumpApexSeconds, Is.EqualTo(JumpArc.DefaultJumpApexSeconds));
            Assert.That(JumpArc.DefaultJumpHeight, Is.EqualTo(3f));
            Assert.That(JumpArc.DefaultJumpApexSeconds, Is.EqualTo(0.4f));
        }

        [Test]
        public void SpeedForGivesTheSpeedThatRisesToTheHeightUnderTheSameGravity()
        {
            var arc = new JumpArc(3f, 0.4f);

            // 重力 37.5 で 2 の高さまで上がる速さは √(2·37.5·2) = √150。
            Assert.That(arc.SpeedFor(2f, "doubleJumpHeight"), Is.EqualTo((float)Math.Sqrt(150.0)).Within(1e-4f));
            Assert.That(arc.SpeedFor(arc.JumpHeight, "jumpHeight"), Is.EqualTo(arc.JumpSpeed).Within(1e-4f));
            Assert.That(arc.SpeedFor(0f, "knockbackHeight"), Is.Zero);
        }

        [TestCase(0f, 0.4f, "jumpHeight")]
        [TestCase(-1f, 0.4f, "jumpHeight")]
        [TestCase(float.NaN, 0.4f, "jumpHeight")]
        [TestCase(3f, 0f, "jumpApexSeconds")]
        [TestCase(3f, float.PositiveInfinity, "jumpApexSeconds")]
        public void ABadValueIsRefusedByItsName(float height, float apexSeconds, string name)
        {
            var e = Assert.Throws<ArgumentOutOfRangeException>(() => _ = new JumpArc(height, apexSeconds));

            Assert.That(e.ParamName, Is.EqualTo(name));
        }

        [Test]
        public void AnApexTimeTooShortForTheHeightIsRefusedAtTheApexTime()
        {
            var e = Assert.Throws<ArgumentOutOfRangeException>(() => _ = new JumpArc(1e30f, 1e-10f));

            Assert.That(e.ParamName, Is.EqualTo("jumpApexSeconds"));
        }

        [Test]
        public void AHeightTooLargeForSpeedForIsRefusedByTheCallersName()
        {
            // 重力 2e38 で float の最大の高さへ上がる速さは √(2·2e38·3.4e38) ≈ 3.7e38 で、float に収まらない。
            var arc = new JumpArc(1e38f, 1f);

            var tooLarge = Assert.Throws<ArgumentOutOfRangeException>(() => arc.SpeedFor(float.MaxValue, "wallJumpHeight"));
            var negative = Assert.Throws<ArgumentOutOfRangeException>(() => arc.SpeedFor(-1f, "knockbackHeight"));

            Assert.That(tooLarge.ParamName, Is.EqualTo("wallJumpHeight"));
            Assert.That(negative.ParamName, Is.EqualTo("knockbackHeight"));
        }
    }
}
