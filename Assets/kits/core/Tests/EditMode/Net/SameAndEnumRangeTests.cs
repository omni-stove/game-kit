using System;
using System.Numerics;
using NUnit.Framework;

namespace GameKit.Net.Tests
{
    public sealed class SameAndEnumRangeTests
    {
        private enum Three : byte
        {
            A,
            B,
            C,
        }

        private enum Gap
        {
            A = 0,
            B = 2,
        }

        [Test]
        public void NaNIsTheSameAsItselfAndTheSignOfZeroCounts()
        {
            Assert.That(Same.Bits(float.NaN, float.NaN), Is.True);
            Assert.That(Same.Bits(double.NaN, double.NaN), Is.True);
            Assert.That(Same.Bits(0f, -0f), Is.False);
            Assert.That(Same.Bits(1.5f, 1.5f), Is.True);
            Assert.That(Same.Bits(new Vector2(1f, float.NaN), new Vector2(1f, float.NaN)), Is.True);
            Assert.That(Same.Bits(new Vector3(1f, 2f, 3f), new Vector3(1f, 2f, 4f)), Is.False);
            Assert.That(Same.Bits(Quaternion.Identity, Quaternion.Identity), Is.True);
            Assert.That(Same.Bits(Quaternion.Identity, new Quaternion(0f, 0f, 0f, -1f)), Is.False);
        }

        [Test]
        public void TheRangeCountsTheValuesOfAnEnumNumberedFromZero()
        {
            Assert.That(EnumRange<Three>.Count, Is.EqualTo(3));
        }

        [Test]
        public void AnEnumWithAGapCannotBeSentAsAByte()
        {
            var error = Assert.Throws<TypeInitializationException>(() => _ = EnumRange<Gap>.Count);

            Assert.That(error.InnerException, Is.TypeOf<InvalidOperationException>());
        }
    }
}
