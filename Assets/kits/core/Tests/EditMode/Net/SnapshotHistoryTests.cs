using System;
using NUnit.Framework;

namespace GameKit.Net.Tests
{
    public sealed class SnapshotHistoryTests
    {
        [Test]
        public void AnEmptyHistoryHasNoLatest()
        {
            var history = new SnapshotHistory<TestSnapshot>();

            Assert.That(history.Capacity, Is.EqualTo(SnapshotHistory<TestSnapshot>.DefaultCapacity));
            Assert.That(history.Latest, Is.Null);
            Assert.That(history.LatestTick, Is.EqualTo(SnapshotHistory<TestSnapshot>.NoTick));
            Assert.That(history.TryGet(-1, out _), Is.False);
            Assert.That(history.TryGet(0, out _), Is.False);
            Assert.Throws<ArgumentOutOfRangeException>(() => new SnapshotHistory<TestSnapshot>(0));
            Assert.Throws<ArgumentNullException>(() => history.Add(null));
        }

        [Test]
        public void ANewerSnapshotBecomesTheLatestAsACopy()
        {
            var history = new SnapshotHistory<TestSnapshot>(4);
            var received = DeltaSnapshotTests.Read(FullBytes(8));

            var latest = history.Add(received);

            Assert.That(latest, Is.Not.Null);
            Assert.That(latest, Is.Not.SameAs(received));
            Assert.That(history.Latest, Is.SameAs(latest));
            Assert.That(history.LatestTick, Is.EqualTo(8));
            received.Rows[0].X = 99f;
            Assert.That(latest.Rows[0].X, Is.EqualTo(1f));
        }

        [Test]
        public void HistoryKeepsAnOlderSnapshotAsABaselineWithoutMakingItTheLatest()
        {
            var history = new SnapshotHistory<TestSnapshot>(4);
            Assert.That(history.Add(new TestSnapshot { Tick = 8 }), Is.Not.Null);
            Assert.That(history.Add(new TestSnapshot { Tick = 7 }), Is.Null);
            Assert.That(history.TryGet(7, out _), Is.True);
            Assert.That(history.Add(new TestSnapshot { Tick = 4 }), Is.Null);
            Assert.That(history.TryGet(8, out _), Is.True, "a snapshot as old as the history is long must not replace a newer one");
            Assert.That(history.LatestTick, Is.EqualTo(8));
        }

        [Test]
        public void ADeltaIsResolvedAgainstTheKeptBaseline()
        {
            var history = new SnapshotHistory<TestSnapshot>(4);
            history.Add(DeltaSnapshotTests.Read(FullBytes(5)));

            var latest = history.Add(DeltaSnapshotTests.Read(DeltaBytes(6, 5, 2f)));

            Assert.That(latest, Is.Not.Null);
            Assert.That(latest.IsComplete, Is.True);
            Assert.That(latest.Rows[0].X, Is.EqualTo(2f));
            Assert.That(latest.Rows[0].Name, Is.EqualTo("ab"));
            Assert.That(latest.Score, Is.EqualTo(9));
            Assert.That(history.Unresolved, Is.Zero);
        }

        [Test]
        public void ADeltaWithoutItsBaselineIsCountedAndDropped()
        {
            var history = new SnapshotHistory<TestSnapshot>(4);
            history.Add(DeltaSnapshotTests.Read(FullBytes(5)));

            Assert.That(history.Add(DeltaSnapshotTests.Read(DeltaBytes(7, 4, 2f))), Is.Null);
            Assert.That(history.Unresolved, Is.EqualTo(1));
            Assert.That(history.LatestTick, Is.EqualTo(5));
            Assert.That(history.TryGet(7, out _), Is.False);
        }

        [Test]
        public void TheSameTickTwiceIsKeptButNotReturnedAgain()
        {
            var history = new SnapshotHistory<TestSnapshot>(4);
            history.Add(new TestSnapshot { Tick = 3 });

            Assert.That(history.Add(new TestSnapshot { Tick = 3 }), Is.Null);
            Assert.That(history.TryGet(3, out var kept), Is.True);
            Assert.That(kept.Tick, Is.EqualTo(3));
        }

        [Test]
        public void ATickReusingASlotForgetsTheOlderOne()
        {
            var history = new SnapshotHistory<TestSnapshot>(4);
            history.Add(new TestSnapshot { Tick = 2 });
            history.Add(new TestSnapshot { Tick = 6 });

            Assert.That(history.TryGet(2, out _), Is.False);
            Assert.That(history.TryGet(6, out _), Is.True);
        }

        private static byte[] FullBytes(int tick)
        {
            var writer = new MessageWriter();
            DeltaSnapshotTests.Build(tick, 1f).Write(writer);
            return writer.ToArray();
        }

        private static byte[] DeltaBytes(int tick, int baselineTick, float x)
        {
            var current = DeltaSnapshotTests.Build(tick, x);
            current.Baseline = DeltaSnapshotTests.Build(baselineTick, 1f);
            var writer = new MessageWriter();
            current.Write(writer);
            return writer.ToArray();
        }
    }
}
