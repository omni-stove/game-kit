using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class BoomRecoveryTests
    {
        [Test]
        public void UnblockedLengthFollowsDesiredAtOnce()
        {
            var recovery = new BoomRecovery();

            Assert.That(recovery.Step(1f, 1f, 0f), Is.EqualTo(1f));
            Assert.That(recovery.Step(3f, 3f, 0f), Is.EqualTo(3f));
            Assert.That(recovery.IsRecovering, Is.False);
        }

        [Test]
        public void ShrinksAtOnce()
        {
            var recovery = new BoomRecovery();
            recovery.Step(3f, 3f, 0f);

            Assert.That(recovery.Step(3f, 1f, 0f), Is.EqualTo(1f));
        }

        [Test]
        public void ReturnsByTheTimeConstantAndThenSettles()
        {
            var recovery = new BoomRecovery { Seconds = 0.2f };
            recovery.Step(3f, 1f, 0f);

            // 3 - 2 * e^-1
            Assert.That(recovery.Step(3f, 3f, 0.2f), Is.EqualTo(2.264241f).Within(1e-4f));
            Assert.That(recovery.IsRecovering, Is.True);
            Assert.That(recovery.Step(3f, 3f, 10f), Is.EqualTo(3f));
            Assert.That(recovery.IsRecovering, Is.False);
        }

        [Test]
        public void SplitStepsReachTheSameLength()
        {
            var once = new BoomRecovery { Seconds = 0.2f };
            var split = new BoomRecovery { Seconds = 0.2f };
            once.Step(3f, 1f, 0f);
            split.Step(3f, 1f, 0f);

            var expected = once.Step(3f, 3f, 0.1f);
            split.Step(3f, 3f, 0.05f);

            Assert.That(split.Step(3f, 3f, 0.05f), Is.EqualTo(expected).Within(1e-4f));
        }

        [Test]
        public void ZeroDeltaDoesNotAdvance()
        {
            var recovery = new BoomRecovery();
            recovery.Step(3f, 1f, 0f);

            Assert.That(recovery.Step(3f, 3f, 0f), Is.EqualTo(1f).Within(1e-6f));
            Assert.That(recovery.Step(3f, 3f, 0f), Is.EqualTo(1f).Within(1e-6f));
        }

        [Test]
        public void ResetAndZeroSecondsReturnAtOnce()
        {
            var recovery = new BoomRecovery();
            recovery.Step(3f, 1f, 0f);
            recovery.Reset();
            Assert.That(recovery.Step(3f, 3f, 0f), Is.EqualTo(3f));

            recovery.Seconds = 0f;
            recovery.Step(3f, 1f, 0f);
            Assert.That(recovery.Step(3f, 3f, 0f), Is.EqualTo(3f));
        }

        [Test]
        public void ADesiredLengthInsideTheLimitEndsTheRecovery()
        {
            var recovery = new BoomRecovery();
            recovery.Step(3f, 1f, 0f);

            Assert.That(recovery.Step(0.5f, 0.5f, 0f), Is.EqualTo(0.5f));
            Assert.That(recovery.Step(3f, 3f, 0f), Is.EqualTo(3f));
        }

        [TestCase(-1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void RejectsUnusableValues(float value)
        {
            var recovery = new BoomRecovery();

            Assert.Throws<ArgumentOutOfRangeException>(() => recovery.Seconds = value);
            Assert.Throws<ArgumentOutOfRangeException>(() => recovery.Step(value, 1f, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => recovery.Step(1f, value, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => recovery.Step(1f, 1f, value));
        }
    }
}
