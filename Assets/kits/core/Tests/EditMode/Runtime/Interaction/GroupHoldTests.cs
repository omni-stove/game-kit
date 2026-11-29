using System;
using NUnit.Framework;

namespace GameKit.Runtime.Tests
{
    public sealed class GroupHoldTests
    {
        [Test]
        public void TheSpecRejectsBadValuesAndKeepsTheDefaults()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new GroupHoldSpec(0, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new GroupHoldSpec(1, -0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new GroupHoldSpec(1, float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new GroupHoldSpec(1, float.PositiveInfinity));
            Assert.Throws<ArgumentNullException>(() => new GroupHold(null));

            Assert.That(GroupHoldSpec.Default.RequiredCount, Is.EqualTo(2));
            Assert.That(GroupHoldSpec.Default.HoldSeconds, Is.EqualTo(3f));
            Assert.That(GroupHoldSpec.Default.ResetOnInterrupt, Is.False);
        }

        [Test]
        public void TooFewHoldersDoNotStart()
        {
            var hold = new GroupHold(new GroupHoldSpec(3, 2f));

            Assert.That(hold.Tick(2, 5f), Is.EqualTo(GroupHoldStep.None));
            Assert.That(hold.HoldingCount, Is.EqualTo(2));
            Assert.That(hold.ElapsedSeconds, Is.Zero);
            Assert.That(hold.IsRunning, Is.False);
            Assert.That(hold.Progress, Is.Zero);
        }

        [Test]
        public void EnoughHoldersStartAndCompleteWhenTheSecondsAreFull()
        {
            var hold = new GroupHold(new GroupHoldSpec(2, 2f));

            Assert.That(hold.Tick(2, 0.5f), Is.EqualTo(GroupHoldStep.Started));
            Assert.That(hold.IsRunning, Is.True);
            Assert.That(hold.ElapsedSeconds, Is.EqualTo(0.5f));
            Assert.That(hold.Progress, Is.EqualTo(0.25f));

            Assert.That(hold.Tick(3, 1f), Is.EqualTo(GroupHoldStep.None), "more than required also counts");
            Assert.That(hold.ElapsedSeconds, Is.EqualTo(1.5f));

            Assert.That(hold.Tick(2, 1f), Is.EqualTo(GroupHoldStep.Completed));
            Assert.That(hold.ElapsedSeconds, Is.EqualTo(2f), "elapsed stops at the hold seconds");
            Assert.That(hold.IsCompleted, Is.True);
            Assert.That(hold.IsRunning, Is.False);
            Assert.That(hold.Progress, Is.EqualTo(1f));

            Assert.That(hold.Tick(2, 1f), Is.EqualTo(GroupHoldStep.None), "it completes only once");
            Assert.That(hold.Tick(0, 1f), Is.EqualTo(GroupHoldStep.None), "losing holders after completion does not interrupt");
        }

        [Test]
        public void LosingAHolderKeepsTheElapsedByDefault()
        {
            var hold = new GroupHold(new GroupHoldSpec(2, 2f, resetOnInterrupt: false));
            hold.Tick(2, 1f);

            Assert.That(hold.Tick(1, 1f), Is.EqualTo(GroupHoldStep.Interrupted));
            Assert.That(hold.IsRunning, Is.False);
            Assert.That(hold.ElapsedSeconds, Is.EqualTo(1f));
            Assert.That(hold.Tick(1, 1f), Is.EqualTo(GroupHoldStep.None), "it interrupts once");

            Assert.That(hold.Tick(2, 0.5f), Is.EqualTo(GroupHoldStep.Started));
            Assert.That(hold.ElapsedSeconds, Is.EqualTo(1.5f));
            Assert.That(hold.Tick(2, 0.5f), Is.EqualTo(GroupHoldStep.Completed));
        }

        [Test]
        public void LosingAHolderResetsTheElapsedWhenTheSpecSaysSo()
        {
            var hold = new GroupHold(new GroupHoldSpec(2, 2f, resetOnInterrupt: true));
            hold.Tick(2, 1.5f);

            Assert.That(hold.Tick(1, 0f), Is.EqualTo(GroupHoldStep.Interrupted));
            Assert.That(hold.ElapsedSeconds, Is.Zero);
            Assert.That(hold.Progress, Is.Zero);

            Assert.That(hold.Tick(2, 1.5f), Is.EqualTo(GroupHoldStep.Started));
            Assert.That(hold.IsCompleted, Is.False);
            Assert.That(hold.Tick(2, 0.5f), Is.EqualTo(GroupHoldStep.Completed));
        }

        [Test]
        public void ZeroSecondsCompletesOnTheFirstFullTick()
        {
            var hold = new GroupHold(new GroupHoldSpec(1, 0f));

            Assert.That(hold.Progress, Is.Zero);
            Assert.That(hold.Tick(1, 0f), Is.EqualTo(GroupHoldStep.Completed));
            Assert.That(hold.Progress, Is.EqualTo(1f));
        }

        [Test]
        public void TickRejectsBadInput()
        {
            var hold = new GroupHold(GroupHoldSpec.Default);

            Assert.Throws<ArgumentOutOfRangeException>(() => hold.Tick(-1, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => hold.Tick(0, -0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => hold.Tick(0, float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => hold.Tick(0, float.PositiveInfinity));
        }

        [Test]
        public void ResetAllowsAnotherCompletion()
        {
            var hold = new GroupHold(new GroupHoldSpec(1, 1f));
            hold.Tick(1, 1f);

            hold.Reset();

            Assert.That(hold.IsCompleted, Is.False);
            Assert.That(hold.HoldingCount, Is.Zero);
            Assert.That(hold.ElapsedSeconds, Is.Zero);
            Assert.That(hold.Tick(1, 1f), Is.EqualTo(GroupHoldStep.Completed));
        }

        [Test]
        public void TheLogDescribesTheCountAndTheSeconds()
        {
            var hold = new GroupHold(new GroupHoldSpec(2, 3f));
            hold.Tick(2, 1.25f);

            Assert.That(GroupHoldLog.Describe(hold), Is.EqualTo("holding=2/2 elapsed=1.25/3.00"));
            Assert.Throws<ArgumentNullException>(() => GroupHoldLog.Describe(null));
        }
    }
}
