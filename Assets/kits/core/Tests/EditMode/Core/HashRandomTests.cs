using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class HashRandomTests
    {
        [Test]
        public void MixIsTheSplitMix64OutputOfItsState()
        {
            Assert.That(HashRandom.Mix(0UL), Is.EqualTo(0xE220A8397B1DCDAFUL));
        }

        [Test]
        public void NextWalksTheSplitMix64SequenceFromZero()
        {
            var state = 0UL;

            Assert.That(HashRandom.Next(ref state), Is.EqualTo(0xE220A8397B1DCDAFUL));
            Assert.That(HashRandom.Next(ref state), Is.EqualTo(0x6E789E6AA1B965F4UL));
            Assert.That(HashRandom.Next(ref state), Is.EqualTo(0x06C45D188009454FUL));
            Assert.That(state, Is.EqualTo(unchecked(HashRandom.Golden * 3UL)));
        }

        [Test]
        public void HashMixesTheKeyAndIndexBeforeTheStream()
        {
            var packed = (7UL << 32) | 3UL;
            var expected = HashRandom.Mix(HashRandom.Mix(packed) ^ unchecked(2UL * HashRandom.Golden));

            Assert.That(HashRandom.Hash(7, 3, 2UL), Is.EqualTo(expected));
        }

        [Test]
        public void HashKeepsTheSignBitsOfANegativeKey()
        {
            var packed = (0xFFFFFFFDUL << 32) | 4UL;
            var expected = HashRandom.Mix(HashRandom.Mix(packed) ^ unchecked(1UL * HashRandom.Golden));

            Assert.That(HashRandom.Hash(-3, 4, 1UL), Is.EqualTo(expected));
        }

        [Test]
        public void HashWithASubIndexMixesItBetweenTheIndexAndTheStream()
        {
            var packed = (7UL << 32) | 3UL;
            var withSub = HashRandom.Mix(HashRandom.Mix(packed) ^ unchecked(5UL * HashRandom.SubIndexMultiplier));
            var expected = HashRandom.Mix(withSub ^ unchecked(2UL * HashRandom.Golden));

            Assert.That(HashRandom.Hash(7, 3, 5, 2UL), Is.EqualTo(expected));
            Assert.That(HashRandom.Hash(7, 3, 5, 2UL), Is.Not.EqualTo(HashRandom.Hash(7, 3, 2UL)));
        }

        [Test]
        public void UnitKeepsTheTop53BitsInZeroToOne()
        {
            Assert.That(HashRandom.Unit(0UL), Is.EqualTo(0d));
            Assert.That(HashRandom.Unit(1UL << 63), Is.EqualTo(0.5d));
            Assert.That(HashRandom.Unit(ulong.MaxValue), Is.LessThan(1d));
            Assert.That(HashRandom.Unit(ulong.MaxValue), Is.EqualTo(1d - (1d / 9007199254740992d)));
        }

        [Test]
        public void SampleIsTheUnitOfTheHash()
        {
            Assert.That(HashRandom.Sample(11, 22, 3UL), Is.EqualTo(HashRandom.Unit(HashRandom.Hash(11, 22, 3UL))));
            Assert.That(HashRandom.Sample(11, 22, 1, 3UL), Is.EqualTo(HashRandom.Unit(HashRandom.Hash(11, 22, 1, 3UL))));
        }

        [Test]
        public void DifferentStreamsGiveDifferentValuesForTheSameKey()
        {
            Assert.That(HashRandom.Hash(1, 1, 1UL), Is.Not.EqualTo(HashRandom.Hash(1, 1, 2UL)));
            Assert.That(HashRandom.Hash(1, 1, 1UL), Is.Not.EqualTo(HashRandom.Hash(1, 2, 1UL)));
            var first = HashRandom.Hash(1, 1, 1UL);
            var again = HashRandom.Hash(1, 1, 1UL);
            Assert.That(again, Is.EqualTo(first));
        }

        [Test]
        public void SamplesSpreadAcrossTheUnitRange()
        {
            var low = 0;
            for (var i = 0; i < 1000; i++)
            {
                var sample = HashRandom.Sample(0, i, 1UL);
                Assert.That(sample, Is.GreaterThanOrEqualTo(0d).And.LessThan(1d));
                if (sample < 0.5d)
                {
                    low++;
                }
            }

            Assert.That(low, Is.InRange(400, 600));
        }
    }
}
