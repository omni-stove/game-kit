using System;
using NUnit.Framework;

namespace Shooter.Core.Tests
{
    public sealed class EnemyNavigationSpecTests
    {
        [Test]
        public void TheDefaultsAreTheValuesTheEnemyUsedBefore()
        {
            var spec = EnemyNavigationSpec.Default;

            Assert.That(spec.RepathDistance, Is.EqualTo(0.25f));
            Assert.That(spec.StuckSeconds, Is.EqualTo(2f));
            Assert.That(spec.StuckProgressDistance, Is.EqualTo(0.5f));
            Assert.That(spec.StuckGoalChangeDistance, Is.EqualTo(2f));
            Assert.That(spec.SidestepRadius, Is.EqualTo(2f));
            Assert.That(spec.SidestepMinDistance, Is.EqualTo(0.75f));
            Assert.That(spec.SidestepAttempts, Is.EqualTo(6));
            Assert.That(spec.SidestepSeconds, Is.EqualTo(1.5f));
            Assert.That(spec.WarpLookAhead, Is.EqualTo(1.5f));
            Assert.That(spec.OffMeshRetryInterval, Is.EqualTo(1f));
        }

        [Test]
        public void TheGivenValuesAreKept()
        {
            var spec = new EnemyNavigationSpec(0.5f, 3f, 0.8f, 4f, 5f, 1f, 9, 2.5f, 3.5f, 0.5f);

            Assert.That(spec.RepathDistance, Is.EqualTo(0.5f));
            Assert.That(spec.StuckSeconds, Is.EqualTo(3f));
            Assert.That(spec.StuckProgressDistance, Is.EqualTo(0.8f));
            Assert.That(spec.StuckGoalChangeDistance, Is.EqualTo(4f));
            Assert.That(spec.SidestepRadius, Is.EqualTo(5f));
            Assert.That(spec.SidestepMinDistance, Is.EqualTo(1f));
            Assert.That(spec.SidestepAttempts, Is.EqualTo(9));
            Assert.That(spec.SidestepSeconds, Is.EqualTo(2.5f));
            Assert.That(spec.WarpLookAhead, Is.EqualTo(3.5f));
            Assert.That(spec.OffMeshRetryInterval, Is.EqualTo(0.5f));
        }

        [Test]
        public void ZeroIsAllowedWhereItMeansAlwaysOrAnywhere()
        {
            var spec = new EnemyNavigationSpec(repathDistance: 0f, sidestepMinDistance: 0f, warpLookAhead: 0f);

            Assert.That(spec.RepathDistance, Is.Zero);
            Assert.That(spec.SidestepMinDistance, Is.Zero);
            Assert.That(spec.WarpLookAhead, Is.Zero);
        }

        [Test]
        public void InvalidValuesAreRejectedByName()
        {
            AssertRejected("repathDistance", () => new EnemyNavigationSpec(repathDistance: -1f));
            AssertRejected("stuckSeconds", () => new EnemyNavigationSpec(stuckSeconds: 0f));
            AssertRejected("stuckSeconds", () => new EnemyNavigationSpec(stuckSeconds: float.PositiveInfinity));
            AssertRejected("stuckProgressDistance", () => new EnemyNavigationSpec(stuckProgressDistance: 0f));
            AssertRejected("stuckGoalChangeDistance", () => new EnemyNavigationSpec(stuckGoalChangeDistance: float.NaN));
            AssertRejected("sidestepRadius", () => new EnemyNavigationSpec(sidestepRadius: 0f));
            AssertRejected("sidestepMinDistance", () => new EnemyNavigationSpec(sidestepMinDistance: -0.1f));
            AssertRejected("sidestepMinDistance", () => new EnemyNavigationSpec(sidestepRadius: 1f, sidestepMinDistance: 1.5f));
            AssertRejected("sidestepAttempts", () => new EnemyNavigationSpec(sidestepAttempts: 0));
            AssertRejected("sidestepSeconds", () => new EnemyNavigationSpec(sidestepSeconds: 0f));
            AssertRejected("warpLookAhead", () => new EnemyNavigationSpec(warpLookAhead: -1f));
            AssertRejected("offMeshRetryInterval", () => new EnemyNavigationSpec(offMeshRetryInterval: 0f));
        }

        [Test]
        public void AnEnemySpecWithoutThemUsesTheDefaults()
        {
            var spec = new EnemySpec(20f, 10f, 1f, 2f, 0.5f);

            Assert.That(spec.TargetSearchSeconds, Is.EqualTo(1f));
            Assert.That(spec.TargetSearchSeconds, Is.EqualTo(EnemySpec.DefaultTargetSearchSeconds));
            Assert.That(spec.Navigation, Is.SameAs(EnemyNavigationSpec.Default));
            Assert.That(EnemySpec.Default.TargetSearchSeconds, Is.EqualTo(EnemySpec.DefaultTargetSearchSeconds));
            Assert.That(EnemySpec.Default.Navigation, Is.SameAs(EnemyNavigationSpec.Default));
        }

        [Test]
        public void AnEnemySpecKeepsTheGivenSearchIntervalAndNavigation()
        {
            var navigation = new EnemyNavigationSpec(stuckSeconds: 4f);
            var spec = new EnemySpec(20f, 10f, 1f, 2f, 0.5f, targetSearchSeconds: 0.25f, navigation: navigation);

            Assert.That(spec.TargetSearchSeconds, Is.EqualTo(0.25f));
            Assert.That(spec.Navigation, Is.SameAs(navigation));
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void AnEnemySpecRejectsAnInvalidSearchInterval(float seconds)
        {
            AssertRejected("targetSearchSeconds", () => new EnemySpec(20f, 10f, 1f, 2f, 0.5f, targetSearchSeconds: seconds));
        }

        [Test]
        public void WaveStrengthKeepsTheSearchIntervalAndNavigation()
        {
            var navigation = new EnemyNavigationSpec(sidestepRadius: 3f);
            var spec = new EnemySpec(20f, 10f, 1f, 2f, 0.5f, targetSearchSeconds: 0.4f, navigation: navigation);

            var stronger = WaveStrength.Apply(spec, 2f);

            Assert.That(stronger.TargetSearchSeconds, Is.EqualTo(0.4f));
            Assert.That(stronger.Navigation, Is.SameAs(navigation));
        }

        private static void AssertRejected(string paramName, Func<object> create)
        {
            var e = Assert.Throws<ArgumentOutOfRangeException>(() => create());
            Assert.That(e.ParamName, Is.EqualTo(paramName));
        }
    }
}
