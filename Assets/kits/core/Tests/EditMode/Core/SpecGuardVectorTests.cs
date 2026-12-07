using System;
using System.Numerics;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class SpecGuardVectorTests
    {
        [Test]
        public void FiniteReturnsAFiniteVector()
        {
            var value = new Vector3(1f, -2f, 0f);

            Assert.That(SpecGuard.Finite(value, "offset"), Is.EqualTo(value));
            Assert.That(SpecGuard.IsFinite(value), Is.True);
        }

        [TestCase(float.NaN, 0f, 0f)]
        [TestCase(0f, float.PositiveInfinity, 0f)]
        [TestCase(0f, 0f, float.NegativeInfinity)]
        public void FiniteRejectsANonFiniteComponent(float x, float y, float z)
        {
            var value = new Vector3(x, y, z);

            var e = Assert.Throws<ArgumentOutOfRangeException>(() => SpecGuard.Finite(value, "offset"));

            Assert.That(e.ParamName, Is.EqualTo("offset"));
            Assert.That(e.Message, Does.StartWith("offset must be finite"));
            Assert.That(SpecGuard.IsFinite(value), Is.False);
        }

        [Test]
        public void FiniteReturnsAFiniteFlatVector()
        {
            var value = new Vector2(-3f, 4.5f);

            Assert.That(SpecGuard.Finite(value, "center"), Is.EqualTo(value));
            Assert.That(SpecGuard.IsFinite(value), Is.True);
        }

        [TestCase(float.NaN, 0f)]
        [TestCase(float.NegativeInfinity, 0f)]
        [TestCase(0f, float.PositiveInfinity)]
        public void FiniteRejectsANonFiniteFlatComponent(float x, float y)
        {
            var value = new Vector2(x, y);

            var e = Assert.Throws<ArgumentOutOfRangeException>(() => SpecGuard.Finite(value, "center"));

            Assert.That(e.ParamName, Is.EqualTo("center"));
            Assert.That(e.Message, Does.StartWith("center must be finite"));
            Assert.That(SpecGuard.IsFinite(value), Is.False);
        }
    }
}
