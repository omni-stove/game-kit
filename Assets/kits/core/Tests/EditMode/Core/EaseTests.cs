using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class EaseTests
    {
        private const float _tolerance = 1e-5f;

        // 0.5 の値は式から手で出したもの。
        // EaseOutBack: 1 + (1.70158 + 1)(-0.5)^3 + 1.70158(-0.5)^2 = 1 - 0.3376975 + 0.425395 = 1.0876975。
        // EaseOutElastic: 2^-5 sin((0.5 - 0.075) 2π / 0.3) + 1 = sin(17π / 6) / 32 + 1 = 0.5 / 32 + 1 = 1.015625。
        // EaseOutBounce: 0.5 は 2 区間目なので 7.5625 (0.5 - 1.5 / 2.75)^2 + 0.75 = 7.5625 / 484 + 0.75 = 0.765625。
        [TestCase(EaseKind.Linear, 0.5f)]
        [TestCase(EaseKind.EaseInQuad, 0.25f)]
        [TestCase(EaseKind.EaseOutQuad, 0.75f)]
        [TestCase(EaseKind.EaseInOutQuad, 0.5f)]
        [TestCase(EaseKind.EaseInCubic, 0.125f)]
        [TestCase(EaseKind.EaseOutCubic, 0.875f)]
        [TestCase(EaseKind.EaseInOutCubic, 0.5f)]
        [TestCase(EaseKind.EaseOutBack, 1.0876975f)]
        [TestCase(EaseKind.EaseOutElastic, 1.015625f)]
        [TestCase(EaseKind.EaseOutBounce, 0.765625f)]
        public void EachCurveStartsAtZeroPassesItsMidpointAndEndsAtOne(EaseKind kind, float half)
        {
            Assert.That(Ease.Evaluate(kind, 0f), Is.EqualTo(0f));
            Assert.That(Ease.Evaluate(kind, 0.5f), Is.EqualTo(half).Within(_tolerance));
            Assert.That(Ease.Evaluate(kind, 1f), Is.EqualTo(1f));
        }

        [TestCase(EaseKind.EaseInQuad, 0.1f, 0.01f)]
        [TestCase(EaseKind.EaseInOutQuad, 0.25f, 0.125f)]
        [TestCase(EaseKind.EaseInOutQuad, 0.75f, 0.875f)]
        [TestCase(EaseKind.EaseInOutCubic, 0.25f, 0.0625f)]
        [TestCase(EaseKind.EaseInOutCubic, 0.75f, 0.9375f)]
        [TestCase(EaseKind.EaseOutBounce, 0.2f, 0.3025f)]
        [TestCase(EaseKind.EaseOutBounce, 0.8f, 0.94f)]
        [TestCase(EaseKind.EaseOutBounce, 0.95f, 0.98453125f)]
        public void CurvesFollowTheirFormulaBetweenTheEnds(EaseKind kind, float progress, float expected)
        {
            Assert.That(Ease.Evaluate(kind, progress), Is.EqualTo(expected).Within(_tolerance));
        }

        [Test]
        public void ProgressOutsideZeroToOneIsHeldAtTheEnds()
        {
            Assert.That(Ease.Evaluate(EaseKind.EaseOutBack, -0.5f), Is.EqualTo(0f));
            Assert.That(Ease.Evaluate(EaseKind.EaseOutBack, 1.5f), Is.EqualTo(1f));
            Assert.That(Ease.Evaluate(EaseKind.Linear, float.NegativeInfinity), Is.EqualTo(0f));
            Assert.That(Ease.Evaluate(EaseKind.Linear, float.PositiveInfinity), Is.EqualTo(1f));
        }

        [Test]
        public void TheSpecTunesTheBackAndElasticCurves()
        {
            // 行き過ぎ 0 なら 1 + (-0.5)^3 = 0.875。周期 0.5 なら sin((0.5 - 0.125) 4π) = sin(1.5π) = -1 で 1 - 1/32 = 0.96875。
            var spec = new EaseSpec(backOvershoot: 0f, elasticPeriod: 0.5f);

            Assert.That(Ease.Evaluate(EaseKind.EaseOutBack, 0.5f, spec), Is.EqualTo(0.875f).Within(_tolerance));
            Assert.That(Ease.Evaluate(EaseKind.EaseOutElastic, 0.5f, spec), Is.EqualTo(0.96875f).Within(_tolerance));
            Assert.That(Ease.Evaluate(EaseKind.EaseOutQuad, 0.5f, spec), Is.EqualTo(0.75f).Within(_tolerance));
        }

        [Test]
        public void TheDefaultsAreTheUsualCurveConstants()
        {
            Assert.That(EaseSpec.DefaultBackOvershoot, Is.EqualTo(1.70158f));
            Assert.That(EaseSpec.DefaultElasticPeriod, Is.EqualTo(0.3f));
            Assert.That(EaseSpec.Default.BackOvershoot, Is.EqualTo(1.70158f));
            Assert.That(EaseSpec.Default.ElasticPeriod, Is.EqualTo(0.3f));
        }

        [Test]
        public void BadArgumentsAreRefused()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Ease.Evaluate(EaseKind.Linear, float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => Ease.Evaluate((EaseKind)99, 0.5f));
            Assert.Throws<ArgumentNullException>(() => Ease.Evaluate(EaseKind.Linear, 0.5f, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => new EaseSpec(backOvershoot: -0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new EaseSpec(backOvershoot: float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new EaseSpec(elasticPeriod: 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new EaseSpec(elasticPeriod: float.PositiveInfinity));
        }
    }
}
