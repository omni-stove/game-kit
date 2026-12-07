using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class SpecGuardScalarTests
    {
        [TestCase(0f)]
        [TestCase(-3.5f)]
        [TestCase(float.MaxValue)]
        public void FiniteReturnsAFiniteNumber(float value)
        {
            Assert.That(SpecGuard.Finite(value, "offset"), Is.EqualTo(value));
        }

        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        [TestCase(float.NegativeInfinity)]
        public void FiniteRejectsANonFiniteNumber(float value)
        {
            var e = Assert.Throws<ArgumentOutOfRangeException>(() => SpecGuard.Finite(value, "offset"));

            Assert.That(e.ParamName, Is.EqualTo("offset"));
            Assert.That(e.Message, Does.StartWith("offset must be finite"));
        }
    }
}
