using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed class BehaviorSpecTests
    {
        private static readonly int[] _seedOneFirstRolls = { 1, 5 };
        private static readonly BehaviorNodeSpec[] _nullChild = { null };

        [Test]
        public void TheKitDefaultsAreTenTicksASecondAndFiveTicksAnAdvance()
        {
            var spec = new BehaviorTreeSpec("t", BehaviorNodeSpec.Wait(0f));

            Assert.That(BehaviorTreeSpec.DefaultTicksPerSecond, Is.EqualTo(10));
            Assert.That(BehaviorTreeSpec.DefaultMaxTicksPerAdvance, Is.EqualTo(5));
            Assert.That(spec.TicksPerSecond, Is.EqualTo(BehaviorTreeSpec.DefaultTicksPerSecond));
            Assert.That(spec.MaxTicksPerAdvance, Is.EqualTo(BehaviorTreeSpec.DefaultMaxTicksPerAdvance));
        }

        [TestCase(10, 0f, 0)]
        [TestCase(10, 0.1f, 1)]
        [TestCase(10, 0.3f, 3)]
        [TestCase(10, 0.25f, 3)]
        [TestCase(10, 0.01f, 1)]
        [TestCase(60, 0.5f, 30)]
        [TestCase(30, 0.1f, 3)]
        public void SecondsRoundUpToWholeTicks(int ticksPerSecond, float seconds, int ticks)
        {
            var spec = new BehaviorTreeSpec("t", BehaviorNodeSpec.Wait(0f), ticksPerSecond, 1);

            Assert.That(spec.TicksFor(seconds), Is.EqualTo(ticks));
        }

        [Test]
        public void TheIdIsTrimmedAndMustNotBeBlank()
        {
            Assert.That(new BehaviorTreeSpec(" guard ", BehaviorNodeSpec.Wait(0f)).Id, Is.EqualTo("guard"));
            Assert.Throws<ArgumentException>(() => _ = new BehaviorTreeSpec(" ", BehaviorNodeSpec.Wait(0f)));
            Assert.Throws<ArgumentNullException>(() => _ = new BehaviorTreeSpec("t", null));
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new BehaviorTreeSpec("t", BehaviorNodeSpec.Wait(0f), 0, 1));
        }

        [Test]
        public void NodesRejectBrokenValues()
        {
            Assert.Throws<ArgumentException>(() => BehaviorNodeSpec.Sequence(Array.Empty<BehaviorNodeSpec>()));
            Assert.Throws<ArgumentException>(() => BehaviorNodeSpec.Selector(_nullChild));
            Assert.Throws<ArgumentOutOfRangeException>(() => BehaviorNodeSpec.Wait(-1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => BehaviorNodeSpec.Wait(float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => BehaviorNodeSpec.Wait(1f, float.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => BehaviorNodeSpec.Repeat(BehaviorNodeSpec.Wait(0f), 0));
            Assert.Throws<ArgumentException>(() => BehaviorNodeSpec.Action(" "));
            Assert.Throws<ArgumentNullException>(() => BehaviorNodeSpec.Invert(null));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => BehaviorNodeSpec.Parallel(new[] { BehaviorNodeSpec.Wait(0f) }, (BehaviorParallelPolicy)9, BehaviorParallelPolicy.One));
        }

        [Test]
        public void TheSameSeedRollsTheSameNumbers()
        {
            var first = new BehaviorRandom(42);
            var second = new BehaviorRandom(42);

            for (var i = 0; i < 100; i++)
            {
                Assert.That(second.NextInt(1000), Is.EqualTo(first.NextInt(1000)), "roll " + i);
            }
        }

        [Test]
        public void TheRollsAreFixedAcrossRuntimes()
        {
            var random = new BehaviorRandom(1);

            Assert.That(new[] { random.NextInt(6), random.NextInt(6) }, Is.EqualTo(_seedOneFirstRolls));
            Assert.That(new BehaviorRandom(0).NextInt(6), Is.EqualTo(0));
        }

        [Test]
        public void RollsStayInTheirRange()
        {
            var random = new BehaviorRandom(-7);

            for (var i = 0; i < 1000; i++)
            {
                Assert.That(random.NextInt(3), Is.InRange(0, 2));
                Assert.That(random.NextInt(-2, 2), Is.InRange(-2, 1));
                Assert.That(random.NextFloat(), Is.GreaterThanOrEqualTo(0f).And.LessThan(1f));
            }

            Assert.Throws<ArgumentOutOfRangeException>(() => random.NextInt(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => random.NextInt(3, 3));
        }
    }
}
