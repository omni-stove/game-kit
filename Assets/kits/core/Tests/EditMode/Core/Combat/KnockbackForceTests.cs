using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class KnockbackForceTests
    {
        [Test]
        public void KeepsTheGivenValues()
        {
            var force = new KnockbackForce(12f, 0.5f, 0.8f);

            Assert.That(force.Speed, Is.EqualTo(12f));
            Assert.That(force.UpwardRatio, Is.EqualTo(0.5f));
            Assert.That(force.WeightFactor, Is.EqualTo(0.8f));
        }

        [Test]
        public void AcceptsTheEndsOfEachRange()
        {
            var still = new KnockbackForce(0f, 0f, 0f);
            var straightUp = new KnockbackForce(1f, 1f, 1f);

            Assert.That(still.Speed, Is.Zero);
            Assert.That(still.UpwardRatio, Is.Zero);
            Assert.That(still.WeightFactor, Is.Zero);
            Assert.That(straightUp.UpwardRatio, Is.EqualTo(1f));
        }

        [Test]
        public void NoneDoesNotPush()
        {
            Assert.That(KnockbackForce.None.Speed, Is.Zero);
            Assert.That(KnockbackForce.None.UpwardRatio, Is.Zero);
            Assert.That(KnockbackForce.None.WeightFactor, Is.Zero);
        }

        [Test]
        public void RejectsInvalidForces()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new KnockbackForce(-1f, 0f, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new KnockbackForce(float.PositiveInfinity, 0f, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new KnockbackForce(float.NaN, 0f, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new KnockbackForce(1f, 1.1f, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new KnockbackForce(1f, -0.1f, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new KnockbackForce(1f, float.NaN, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new KnockbackForce(1f, 0f, -0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new KnockbackForce(1f, 0f, float.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => new KnockbackForce(1f, 0f, float.NaN));
        }
    }
}
