using System;
using NUnit.Framework;

namespace GameKit.Net.Tests
{
    public sealed class DeltaSnapshotTests
    {
        private static readonly byte[] _full =
        {
            0x05, 0x00, 0x00, 0x00, // tick 5
            0xFF, 0xFF, 0xFF, 0xFF, // 基準なし
            0x01,                   // 点が載る
            0x09, 0x00, 0x00, 0x00, // 点 9
            0x01,                   // 行の数
            0x07, 0x00, 0x00, 0x00, // 行の Id 7
            0x03, 0x00,             // 位置と名前 (既定値の Extra は省く)
            0x00, 0x00, 0xC0, 0x3F, // 1.5f
            0x02, 0x00, 0x61, 0x62, // "ab"
        };

        private static readonly byte[] _delta =
        {
            0x06, 0x00, 0x00, 0x00, // tick 6
            0x05, 0x00, 0x00, 0x00, // 基準の tick 5
            0x00,                   // 点は変わっていない
            0x01,                   // 行の数
            0x07, 0x00, 0x00, 0x00, // 行の Id 7
            0x01, 0x00,             // 位置だけ
            0x00, 0x00, 0x00, 0x40, // 2f
        };

        [Test]
        public void AFullSnapshotWritesTheTickNoBaselineAndThenItsParts()
        {
            Assert.That(Bytes(Build(5, 1.5f), null), Is.EqualTo(_full));
        }

        [Test]
        public void ADeltaWritesTheBaselineTickAndOnlyTheChangedParts()
        {
            Assert.That(Bytes(Build(6, 2f), Build(5, 1.5f)), Is.EqualTo(_delta));
        }

        [Test]
        public void AFullSnapshotReadsComplete()
        {
            var got = Read(_full);

            Assert.That(got.Tick, Is.EqualTo(5));
            Assert.That(got.BaselineTick, Is.EqualTo(TestSnapshot.NoBaseline));
            Assert.That(got.IsComplete, Is.True);
            Assert.That(got.Score, Is.EqualTo(9));
            Assert.That(got.Rows[0].Name, Is.EqualTo("ab"));
            Assert.That(got.Rows[0].Extra, Is.Zero);
        }

        [Test]
        public void ADeltaResolvesAgainstItsBaseline()
        {
            var baseline = Read(_full);
            var got = Read(_delta);

            Assert.That(got.IsComplete, Is.False);
            Assert.That(got.BaselineTick, Is.EqualTo(5));
            Assert.That(got.TryResolve(baseline), Is.True);
            Assert.That(got.IsComplete, Is.True);
            Assert.That(got.Score, Is.EqualTo(9));
            Assert.That(got.Rows[0].X, Is.EqualTo(2f));
            Assert.That(got.Rows[0].Name, Is.EqualTo("ab"));
            Assert.That(got.Rows[0].Present, Is.EqualTo(TestRow.All));
        }

        [Test]
        public void ACompleteSnapshotResolvesWithoutABaseline()
        {
            Assert.That(Read(_full).TryResolve(null), Is.True);
        }

        [Test]
        public void ResolveFailsAgainstNoneTheWrongTickItselfOrAnUnresolvedBaselineAndLeavesTheDeltaAsIs()
        {
            var got = Read(_delta);
            var wrongTick = Read(_full);
            wrongTick.Tick = 4;
            var unresolved = Read(_delta);

            Assert.That(got.TryResolve(null), Is.False);
            Assert.That(got.TryResolve(got), Is.False);
            Assert.That(got.TryResolve(wrongTick), Is.False);
            Assert.That(got.TryResolve(unresolved), Is.False);
            Assert.That(got.IsComplete, Is.False);
            Assert.That(got.HasScore, Is.False);
            Assert.That(got.Rows[0].Present, Is.EqualTo(TestRow.PositionBit));
        }

        [Test]
        public void ResolveFailsWhenAPartialRowIsMissingFromTheBaselineAndFillsNothing()
        {
            var baseline = Read(_full);
            baseline.Rows[0].Id = 8;
            var got = Read(_delta);

            Assert.That(got.TryResolve(baseline), Is.False);
            Assert.That(got.HasScore, Is.False, "the score must not be taken from a baseline the rows cannot use");
            Assert.That(got.IsComplete, Is.False);
        }

        [Test]
        public void CopyKeepsTheStateButNotTheBaseline()
        {
            var source = Read(_delta);
            source.Baseline = Build(1, 0f);
            var kept = new TestSnapshot();

            kept.CopyFrom(source);

            Assert.That(kept.Tick, Is.EqualTo(6));
            Assert.That(kept.BaselineTick, Is.EqualTo(5));
            Assert.That(kept.IsComplete, Is.False);
            Assert.That(kept.Baseline, Is.Null);
            Assert.That(kept.TryResolve(Read(_full)), Is.True);
            Assert.That(kept.Rows[0].Name, Is.EqualTo("ab"));
            Assert.Throws<ArgumentNullException>(() => kept.CopyFrom(null));
        }

        [Test]
        public void ClearForgetsTheTickTheBaselineAndTheParts()
        {
            var snapshot = Read(_delta);
            snapshot.Baseline = Build(1, 0f);

            snapshot.Clear();

            Assert.That(snapshot.Tick, Is.Zero);
            Assert.That(snapshot.Baseline, Is.Null);
            Assert.That(snapshot.BaselineTick, Is.EqualTo(TestSnapshot.NoBaseline));
            Assert.That(snapshot.IsComplete, Is.True);
            Assert.That(snapshot.Rows.Count, Is.Zero);
            Assert.That(snapshot.HasScore, Is.True);
        }

        [Test]
        public void ReadingForgetsTheBaselineSetForWriting()
        {
            var snapshot = new TestSnapshot { Baseline = Build(1, 0f) };

            snapshot.Read(new MessageReader(_full));

            Assert.That(snapshot.Baseline, Is.Null);
        }

        [Test]
        public void ABaselineThatIsNotOlderIsNotWritten()
        {
            var current = Build(5, 0f);
            var writer = new MessageWriter();

            current.Baseline = Build(5, 0f);
            Assert.Throws<InvalidOperationException>(() => current.Write(writer));
            current.Baseline = current;
            Assert.Throws<InvalidOperationException>(() => current.Write(writer));
            current.Baseline = null;
            current.Tick = -1;
            Assert.Throws<InvalidOperationException>(() => current.Write(writer));
            Assert.Throws<ArgumentNullException>(() => Build(5, 0f).Write(null));
        }

        [Test]
        public void ADiffAgainstANewerOrTheSameTickIsNotRead()
        {
            var bytes = (byte[])_delta.Clone();
            bytes[4] = 0x06;

            Assert.Throws<MessageReadException>(() => Read(bytes));
        }

        [Test]
        public void ANegativeTickOrABaselineBelowNoneIsNotRead()
        {
            var negativeTick = (byte[])_full.Clone();
            negativeTick[3] = 0xFF;
            var belowNone = (byte[])_delta.Clone();
            belowNone[4] = 0xFE;
            belowNone[5] = 0xFF;
            belowNone[6] = 0xFF;
            belowNone[7] = 0xFF;

            Assert.Throws<MessageReadException>(() => Read(negativeTick));
            Assert.Throws<MessageReadException>(() => Read(belowNone));
        }

        [Test]
        public void ASnapshotThatFailsToReadIsNotTakenAsComplete()
        {
            var snapshot = Read(_full);
            var cut = new byte[_full.Length - 2];
            Array.Copy(_full, cut, cut.Length);

            Assert.Throws<MessageReadException>(() => snapshot.Read(new MessageReader(cut)));
            Assert.That(snapshot.IsComplete, Is.False);
        }

        [Test]
        public void EachTickResolvesAgainstTheSnapshotSentBefore()
        {
            var writer = new MessageWriter();
            var reader = new MessageReader(Array.Empty<byte>());
            var sent = Build(0, 0f);
            var received = new TestSnapshot();
            var baseline = new TestSnapshot();
            baseline.CopyFrom(sent);

            for (var tick = 1; tick <= 10; tick++)
            {
                sent.Tick = tick;
                sent.Rows[0].X = tick;
                sent.Baseline = baseline;
                writer.Reset();
                sent.Write(writer);
                sent.Baseline = null;
                reader.Reset(writer.AsSegment());
                received.Read(reader);

                Assert.That(received.TryResolve(baseline), Is.True, "tick " + tick);
                Assert.That(received.Rows[0].X, Is.EqualTo((float)tick));
                Assert.That(received.Rows[0].Name, Is.EqualTo("ab"));
                baseline.CopyFrom(sent);
            }
        }

        internal static TestSnapshot Build(int tick, float x)
        {
            var snapshot = new TestSnapshot { Tick = tick, Score = 9 };
            ref var row = ref snapshot.Rows.Add();
            row.Id = 7;
            row.X = x;
            row.Name = "ab";
            return snapshot;
        }

        internal static TestSnapshot Read(byte[] bytes)
        {
            var snapshot = new TestSnapshot();
            snapshot.Read(new MessageReader(bytes));
            return snapshot;
        }

        private static byte[] Bytes(TestSnapshot snapshot, TestSnapshot baseline)
        {
            snapshot.Baseline = baseline;
            var writer = new MessageWriter();
            snapshot.Write(writer);
            snapshot.Baseline = null;
            return writer.ToArray();
        }
    }
}
