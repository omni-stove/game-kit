using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed class HealthRegeneratorGuardTests
    {
        [Test]
        public void TickHealsAfterTheDelay()
        {
            var health = new Health(100);
            var regenerator = new HealthRegenerator(health, 2f, 10f);
            health.TakeDamage(50);
            regenerator.NotifyDamaged();

            Assert.That(regenerator.Tick(1f), Is.Zero);
            Assert.That(regenerator.Tick(2f), Is.EqualTo(10));
            Assert.That(health.Current, Is.EqualTo(60));
        }

        // 無限大を通すと、待ちを飛ばして一度で満タンまで戻してしまう。
        [TestCase(-1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void TickRejectsANegativeOrNonFiniteDeltaAndHealsNothing(float deltaSeconds)
        {
            var health = new Health(100);
            var regenerator = new HealthRegenerator(health, 2f, 10f);
            health.TakeDamage(50);
            regenerator.NotifyDamaged();

            Assert.Throws<ArgumentOutOfRangeException>(() => regenerator.Tick(deltaSeconds));
            Assert.That(health.Current, Is.EqualTo(50));
            Assert.That(regenerator.DelayRemainingSeconds, Is.EqualTo(2f));
        }

        [TestCase(-1f, 5f)]
        [TestCase(float.PositiveInfinity, 5f)]
        [TestCase(2f, float.NaN)]
        [TestCase(2f, float.PositiveInfinity)]
        public void RejectsANegativeOrNonFiniteSetting(float regenDelaySeconds, float regenPerSecond)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new HealthRegenerator(new Health(100), regenDelaySeconds, regenPerSecond));
        }
    }
}
