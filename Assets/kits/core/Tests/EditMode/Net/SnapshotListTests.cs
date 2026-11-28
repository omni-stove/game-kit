using System;
using NUnit.Framework;

namespace GameKit.Net.Tests
{
    public sealed class SnapshotListTests
    {
        [Test]
        public void AddHandsOutAClearedRowUpToTheMaximum()
        {
            var list = new SnapshotList<TestRow>(2, "row");
            ref var first = ref list.Add();
            first.Id = 1;
            first.Name = "a";
            list.Clear();

            ref var again = ref list.Add();
            Assert.That(again.Id, Is.Zero);
            Assert.That(again.Name, Is.Null);
            list.Add();
            Assert.That(list.Count, Is.EqualTo(2));
            Assert.Throws<InvalidOperationException>(() => list.Add());
        }

        [TestCase(-1)]
        [TestCase(256)]
        public void TheMaximumMustFitAByte(int max)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SnapshotList<TestRow>(max, "row"));
        }

        [Test]
        public void AnIndexOutsideTheCountIsRejected()
        {
            var list = new SnapshotList<TestRow>(4, "row");
            list.Add();

            Assert.Throws<ArgumentOutOfRangeException>(() => list[1].Id = 0);
            Assert.Throws<ArgumentOutOfRangeException>(() => list[-1].Id = 0);
        }

        [Test]
        public void IndexOfFindsARowById()
        {
            var list = Rows((3, 1f), (5, 2f));

            Assert.That(list.IndexOf(5), Is.EqualTo(1));
            Assert.That(list.IndexOf(4), Is.EqualTo(-1));
        }

        [Test]
        public void CopyFromKeepsTheRowsWhenTheSourceChanges()
        {
            var source = Rows((3, 1f), (5, 2f));
            var copy = new SnapshotList<TestRow>(4, "row");

            copy.CopyFrom(source);
            source[0].X = 9f;
            source.Clear();

            Assert.That(copy.Count, Is.EqualTo(2));
            Assert.That(copy[0].X, Is.EqualTo(1f));
            Assert.Throws<ArgumentNullException>(() => copy.CopyFrom(null));
        }

        [Test]
        public void AFullListLeavesOutADefaultOptionalPartAndReadsItBackAsDefault()
        {
            var sent = Rows((3, 1f));
            var withExtra = Rows((3, 1f));
            withExtra[0].Extra = 4;

            Assert.That(Bytes(withExtra, null).Length, Is.EqualTo(Bytes(sent, null).Length + 4));

            var got = Read(Bytes(sent, null), false);
            Assert.That(got.IsComplete, Is.True);
            Assert.That(got[0].Present, Is.EqualTo(TestRow.All));
            Assert.That(got[0].Extra, Is.Zero);
        }

        [Test]
        public void ADeltaCarriesOnlyTheChangedPartsAndANewcomerCarriesAll()
        {
            var baseline = Rows((3, 1f), (5, 2f));
            var current = Rows((5, 2f), (3, 1.5f), (8, 0f));

            var got = Read(Bytes(current, baseline), true);

            Assert.That(got.Count, Is.EqualTo(3));
            Assert.That(got[0].Present, Is.Zero, "a moved row is still found by its id");
            Assert.That(got[1].Present, Is.EqualTo(TestRow.PositionBit));
            Assert.That(got[2].Present, Is.EqualTo(TestRow.All));
            Assert.That(got.IsComplete, Is.False);
            Assert.That(got.CanFillFrom(baseline), Is.True);

            got.FillFrom(baseline);

            Assert.That(got.IsComplete, Is.True);
            Assert.That(got[0].X, Is.EqualTo(2f));
            Assert.That(got[1].X, Is.EqualTo(1.5f));
            Assert.That(got[1].Name, Is.EqualTo("row"));
        }

        [Test]
        public void ARowMissingFromTheBaselineCannotBeFilled()
        {
            var baseline = Rows((3, 1f));
            var current = Rows((5, 1f));
            var got = Read(Bytes(Rows((5, 1f)), Rows((5, 0f))), true);

            Assert.That(got.CanFillFrom(baseline), Is.False);
            Assert.That(got.CanFillFrom(null), Is.False);
            Assert.That(current.CanFillFrom(null), Is.False, "rows built locally are not marked present");
            Assert.That(Read(Bytes(current, null), false).CanFillFrom(null), Is.True);
            Assert.Throws<InvalidOperationException>(() => got.FillFrom(baseline));
            Assert.Throws<ArgumentNullException>(() => got.FillFrom(null));
        }

        [Test]
        public void TheSameIdTwiceIsNeitherWrittenNorRead()
        {
            var twice = Rows((3, 1f), (3, 2f));
            Assert.Throws<InvalidOperationException>(() => Bytes(twice, null));

            var writer = new MessageWriter();
            writer.WriteByte(2);
            for (var i = 0; i < 2; i++)
            {
                writer.WriteInt32(3);
                writer.WriteUInt16(TestRow.PositionBit | TestRow.NameBit);
                writer.WriteSingle(1f);
                writer.WriteString("row");
            }

            Assert.Throws<MessageReadException>(() => Read(writer.ToArray(), false));
        }

        [Test]
        public void MoreRowsThanTheMaximumAreNotRead()
        {
            var bytes = Bytes(Rows((1, 0f), (2, 0f), (3, 0f)), null);

            Assert.Throws<MessageReadException>(() =>
            {
                var list = new SnapshotList<TestRow>(2, "row");
                list.Read(new MessageReader(bytes), false);
            });
        }

        [Test]
        public void AnUnknownPartOrAMissingRequiredPartIsNotRead()
        {
            Assert.Throws<MessageReadException>(() => Read(OneRow(8), true));
            Assert.Throws<MessageReadException>(() => Read(OneRow(TestRow.PositionBit), false));
            Assert.Throws<MessageReadException>(() => Read(OneRowWithNegativeId(), true));
        }

        [Test]
        public void ReadingAgainOverwritesThePreviousRows()
        {
            var list = Read(Bytes(Rows((3, 1f), (5, 2f)), null), false);

            list.Read(new MessageReader(Bytes(Rows((7, 4f)), null)), false);

            Assert.That(list.Count, Is.EqualTo(1));
            Assert.That(list[0].Id, Is.EqualTo(7));
            Assert.That(list[0].X, Is.EqualTo(4f));
        }

        private static SnapshotList<TestRow> Rows(params (int Id, float X)[] rows)
        {
            var list = new SnapshotList<TestRow>(4, "row");
            foreach (var (id, x) in rows)
            {
                ref var row = ref list.Add();
                row.Id = id;
                row.X = x;
                row.Name = "row";
            }

            return list;
        }

        private static byte[] Bytes(SnapshotList<TestRow> list, SnapshotList<TestRow> baseline)
        {
            var writer = new MessageWriter();
            list.Write(writer, baseline);
            return writer.ToArray();
        }

        private static SnapshotList<TestRow> Read(byte[] bytes, bool hasBaseline)
        {
            var list = new SnapshotList<TestRow>(4, "row");
            list.Read(new MessageReader(bytes), hasBaseline);
            return list;
        }

        private static byte[] OneRow(int bits)
        {
            var writer = new MessageWriter();
            writer.WriteByte(1);
            writer.WriteInt32(3);
            writer.WriteUInt16((ushort)bits);
            if ((bits & TestRow.PositionBit) != 0)
            {
                writer.WriteSingle(1f);
            }

            return writer.ToArray();
        }

        private static byte[] OneRowWithNegativeId()
        {
            var writer = new MessageWriter();
            writer.WriteByte(1);
            writer.WriteInt32(-1);
            writer.WriteUInt16(0);
            return writer.ToArray();
        }
    }
}
