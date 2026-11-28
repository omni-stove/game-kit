using System;
using NUnit.Framework;

namespace GameKit.Net.Tests
{
    public sealed class SentSnapshotHistoryTests
    {
        [Test]
        public void NothingIsABaselineBeforeTheReceiverAcknowledges()
        {
            var sent = new SentSnapshotHistory<TestSnapshot>();
            Send(sent, 1);

            Assert.That(sent.Length, Is.EqualTo(SentSnapshotHistory<TestSnapshot>.DefaultLength));
            Assert.That(sent.AckedTick, Is.EqualTo(SnapshotHistory<TestSnapshot>.NoTick));
            Assert.That(sent.Baseline(2), Is.Null);
            Assert.Throws<ArgumentOutOfRangeException>(() => new SentSnapshotHistory<TestSnapshot>(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => sent.Next(-1));
        }

        [Test]
        public void NextHandsOutAClearedSnapshotForTheTick()
        {
            var sent = new SentSnapshotHistory<TestSnapshot>(4);
            var first = Send(sent, 1);
            first.Rows.Add();

            var reused = sent.Next(5);

            Assert.That(reused, Is.SameAs(first), "the slot of tick 1 is reused for tick 5");
            Assert.That(reused.Rows.Count, Is.Zero);
            Assert.That(reused.Tick, Is.Zero);
        }

        [Test]
        public void TheAcknowledgedSnapshotIsTheBaselineOfLaterTicks()
        {
            var sent = new SentSnapshotHistory<TestSnapshot>(4);
            var one = Send(sent, 1);
            Send(sent, 2);

            sent.Acknowledge(1);

            Assert.That(sent.AckedTick, Is.EqualTo(1));
            Assert.That(sent.Baseline(3), Is.SameAs(one));
            Assert.That(sent.Baseline(1), Is.Null, "a snapshot is not its own baseline");
            Assert.That(sent.Baseline(0), Is.Null);
        }

        [Test]
        public void AnOlderOrUnsentAcknowledgementDoesNotMoveTheBaseline()
        {
            var sent = new SentSnapshotHistory<TestSnapshot>(4);
            Send(sent, 1);
            var two = Send(sent, 2);
            sent.Acknowledge(2);

            sent.Acknowledge(1);
            sent.Acknowledge(3);
            sent.Acknowledge(-1);

            Assert.That(sent.AckedTick, Is.EqualTo(2));
            Assert.That(sent.Baseline(4), Is.SameAs(two));
        }

        [Test]
        public void ABaselineAsOldAsTheHistoryIsLongIsNotUsed()
        {
            var sent = new SentSnapshotHistory<TestSnapshot>(4);
            Send(sent, 1);
            sent.Acknowledge(1);

            Assert.That(sent.Baseline(4), Is.Not.Null);
            Assert.That(sent.Baseline(5), Is.Null);
        }

        [Test]
        public void AnAcknowledgedSnapshotOverwrittenByALaterTickIsNoLongerABaseline()
        {
            var sent = new SentSnapshotHistory<TestSnapshot>(4);
            Send(sent, 1);
            sent.Acknowledge(1);
            Send(sent, 5);

            Assert.That(sent.Baseline(4), Is.Null);
        }

        [Test]
        public void TheBaselineWrittenWithANewSnapshotResolvesOnTheReceiver()
        {
            var sent = new SentSnapshotHistory<TestSnapshot>(4);
            var received = new SnapshotHistory<TestSnapshot>(8);
            var writer = new MessageWriter();
            var reader = new MessageReader(Array.Empty<byte>());
            var incoming = new TestSnapshot();

            for (var tick = 1; tick <= 6; tick++)
            {
                var snapshot = Send(sent, tick);
                snapshot.Baseline = sent.Baseline(tick);
                writer.Reset();
                snapshot.Write(writer);
                snapshot.Baseline = null;
                reader.Reset(writer.AsSegment());
                incoming.Read(reader);

                var latest = received.Add(incoming);

                Assert.That(latest, Is.Not.Null, "tick " + tick);
                Assert.That(latest.Rows[0].X, Is.EqualTo((float)tick));
                Assert.That(latest.Rows[0].Name, Is.EqualTo("ab"));
                Assert.That(incoming.BaselineTick, Is.EqualTo(tick == 1 ? TestSnapshot.NoBaseline : tick - 1));
                sent.Acknowledge(received.LatestTick);
            }
        }

        private static TestSnapshot Send(SentSnapshotHistory<TestSnapshot> sent, int tick)
        {
            var snapshot = sent.Next(tick);
            snapshot.Tick = tick;
            snapshot.Score = 9;
            ref var row = ref snapshot.Rows.Add();
            row.Id = 7;
            row.X = tick;
            row.Name = "ab";
            return snapshot;
        }
    }
}
