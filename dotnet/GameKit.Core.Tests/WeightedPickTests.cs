using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed class WeightedPickTests
    {
        // 定数配列を直接渡すと CA1861 になるので params で受ける
        private static double[] Weights(params double[] weights) => weights;

        [TestCase(0.0, 0)]
        [TestCase(0.999, 0)]
        [TestCase(1.0, 1)]
        [TestCase(2.999, 1)]
        [TestCase(3.0, 2)]
        [TestCase(5.999, 2)]
        public void PicksTheIndexWhoseRunningTotalFirstExceedsThePoint(double point, int expected)
        {
            Assert.That(WeightedPick.Index(Weights(1.0, 2.0, 3.0), point), Is.EqualTo(expected));
        }

        [Test]
        public void IntegerRollsLandOnTheSameIndexAsSubtractingEachWeight()
        {
            var weights = Weights(3.0, 1.0, 5.0);
            for (var roll = 0; roll < 9; roll++)
            {
                var expected = roll < 3 ? 0 : roll < 4 ? 1 : 2;
                Assert.That(WeightedPick.Index(weights, roll), Is.EqualTo(expected), $"roll {roll}");
            }
        }

        [Test]
        public void SkipsZeroWeights()
        {
            var weights = Weights(0.0, 2.0, 0.0, 1.0, 0.0);

            Assert.That(WeightedPick.Index(weights, 0.0), Is.EqualTo(1));
            Assert.That(WeightedPick.Index(weights, 2.0), Is.EqualTo(3));
        }

        [TestCase(3.0)]
        [TestCase(3.0000001)]
        [TestCase(1e9)]
        public void APointPastTheTotalFallsOnTheLastPositiveWeight(double point)
        {
            Assert.That(WeightedPick.Index(Weights(1.0, 2.0, 0.0), point), Is.EqualTo(1));
        }

        [Test]
        public void TakesTheWeightFromEachItem()
        {
            var items = new List<string> { "a", "bbb", "cc" };

            Assert.That(WeightedPick.Index(items, item => item.Length, 0.5), Is.EqualTo(0));
            Assert.That(WeightedPick.Index(items, item => item.Length, 3.5), Is.EqualTo(1));
            Assert.That(WeightedPick.Index(items, item => item.Length, 4.5), Is.EqualTo(2));
        }

        [Test]
        public void FloatWeightsSummedInFloatStillPickTheLastEntryAtTheTopOfTheRange()
        {
            var weights = new[] { 0.1f, 0.2f, 0.7f };
            var total = 0f;
            foreach (var weight in weights)
            {
                total += weight;
            }

            var point = Math.BitDecrement(1.0) * total;

            Assert.That(WeightedPick.Index(weights, weight => weight, point), Is.EqualTo(2));
        }

        [Test]
        public void RejectsMissingArguments()
        {
            Assert.Throws<ArgumentNullException>(() => WeightedPick.Index(null, 0.0));
            Assert.Throws<ArgumentNullException>(() => WeightedPick.Index(Weights(1.0), (Func<double, double>)null, 0.0));
        }

        [TestCase(-0.5)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void RejectsAPointOutsideTheRange(double point)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => WeightedPick.Index(Weights(1.0), point));
        }

        [TestCase(-1.0)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void RejectsABadWeightEvenAfterThePickedIndex(double bad)
        {
            Assert.Throws<ArgumentException>(() => WeightedPick.Index(Weights(1.0, bad), 0.0));
        }

        [Test]
        public void RejectsListsWithoutAPositiveWeight()
        {
            Assert.Throws<ArgumentException>(() => WeightedPick.Index(Weights(), 0.0));
            Assert.Throws<ArgumentException>(() => WeightedPick.Index(Weights(0.0, 0.0), 0.0));
        }
    }
}
