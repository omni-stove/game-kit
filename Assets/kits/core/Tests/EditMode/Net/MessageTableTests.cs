using System;
using NUnit.Framework;

namespace GameKit.Net.Tests
{
    public sealed class MessageTableTests
    {
        private const ushort _known = 20;
        private const ushort _reserved = 21;

        [Test]
        public void AMessageIsReadIntoTheInstanceOfItsId()
        {
            var table = Table();
            var writer = new MessageWriter();
            writer.WriteMessage(new TestMessage(_known) { Value = 7 });

            var read = table.Read(writer.AsSegment());

            Assert.That(table.Count, Is.EqualTo(2));
            Assert.That(read.Id, Is.EqualTo(_known));
            Assert.That(((TestMessage)read).Value, Is.EqualTo(7));
        }

        [Test]
        public void ReadReusesOneInstancePerKind()
        {
            var table = Table();
            var writer = new MessageWriter();
            writer.WriteMessage(new TestMessage(_known) { Value = 1 });
            var first = table.Read(writer.AsSegment());
            writer.Reset();
            writer.WriteMessage(new TestMessage(_known) { Value = 2 });

            var second = table.Read(writer.AsSegment());

            Assert.That(second, Is.SameAs(first));
            Assert.That(((TestMessage)second).Value, Is.EqualTo(2));
        }

        [Test]
        public void DuplicateIdsAreRejected()
        {
            var error = Assert.Throws<ArgumentException>(() => new MessageTable(new IMessage[] { new TestMessage(5), new TestMessage(5) }));

            Assert.That(error.Message, Does.Contain("two messages share id 5"));
        }

        [Test]
        public void NullMessagesAndANullReservedSetAreRejected()
        {
            Assert.Throws<ArgumentNullException>(() => new MessageTable(null));
            Assert.Throws<ArgumentException>(() => new MessageTable(new IMessage[] { null }));
            Assert.Throws<ArgumentNullException>(() => new MessageTable(Array.Empty<IMessage>(), null));
        }

        [Test]
        public void OnlyTheIdsGivenAsReservedAreReserved()
        {
            var table = Table();

            Assert.That(table.IsReserved(_reserved), Is.True);
            Assert.That(table.IsReserved(_known), Is.False);
            Assert.That(table.IsReserved(60000), Is.False);
            Assert.That(new MessageTable(Array.Empty<IMessage>()).IsReserved(_reserved), Is.False, "a table without a reserved set reserves nothing");
        }

        // 型を足した後も Id は予約のまま残してよいので、表に載った予約の Id も読める
        [Test]
        public void AReservedIdInTheTableIsStillRead()
        {
            var table = new MessageTable(new IMessage[] { new TestMessage(_reserved) }, new[] { _reserved });
            var writer = new MessageWriter();
            writer.WriteMessage(new TestMessage(_reserved) { Value = 3 });

            var read = table.Read(writer.AsSegment());

            Assert.That(table.IsReserved(_reserved), Is.True);
            Assert.That(((TestMessage)read).Value, Is.EqualTo(3));
        }

        [Test]
        public void AReservedIdThatIsNotReadYetIsRejectedAsReserved()
        {
            var writer = new MessageWriter();
            writer.WriteMessage(new TestMessage(_reserved));

            var error = Assert.Throws<MessageReadException>(() => Table().Read(writer.AsSegment()));

            Assert.That(error.Message, Is.EqualTo("message id 21 is reserved and not read by this version yet"));
        }

        [Test]
        public void AnUnknownIdIsNotCalledReserved()
        {
            var writer = new MessageWriter();
            writer.WriteUInt16(60000);
            writer.WriteByte(1);

            var error = Assert.Throws<MessageReadException>(() => Table().Read(writer.AsSegment()));

            Assert.That(error.Message, Is.EqualTo("message id 60000 is not accepted here"));
        }

        [Test]
        public void OtherVersionIsRejectedWithoutReadingTheBody()
        {
            var table = Table();
            var writer = new MessageWriter();
            writer.WriteUInt16(_known);
            writer.WriteByte(TestMessage.CurrentVersion + 1);
            writer.WriteInt32(3);

            var error = Assert.Throws<MessageReadException>(() => table.Read(writer.AsSegment()));

            Assert.That(error.Message, Does.Contain("version"));
            Assert.That(table.TryGet(_known, out var message), Is.True);
            Assert.That(((TestMessage)message).Value, Is.Zero);
        }

        [Test]
        public void AnOlderVersionIsRejectedUnlessTheMessageReadsOlderVersions()
        {
            Assert.That(new TestMessage(_known), Is.Not.InstanceOf<IReadsOlderVersions>());
            var writer = new MessageWriter();
            writer.WriteUInt16(_known);
            writer.WriteByte(TestMessage.CurrentVersion - 1);
            writer.WriteInt32(3);

            var error = Assert.Throws<MessageReadException>(() => Table().Read(writer.AsSegment()));

            Assert.That(error.Message, Does.Contain("version"));
        }

        [Test]
        public void TrailingBytesAreRejected()
        {
            var writer = new MessageWriter();
            writer.WriteMessage(new TestMessage(_known) { Value = 1 });
            writer.WriteByte(0);

            Assert.Throws<MessageReadException>(() => Table().Read(writer.AsSegment()));
        }

        [Test]
        public void TruncatedMessageIsRejected()
        {
            var writer = new MessageWriter();
            writer.WriteMessage(new TestMessage(_known) { Value = 1 });
            var bytes = writer.ToArray();

            Assert.Throws<MessageReadException>(() => Table().Read(new ArraySegment<byte>(bytes, 0, bytes.Length - 1)));
        }

        [Test]
        public void TheReservedSetIsCopiedWhenTheTableIsMade()
        {
            var reserved = new[] { _reserved };
            var table = new MessageTable(Array.Empty<IMessage>(), reserved);

            reserved[0] = 99;

            Assert.That(table.IsReserved(_reserved), Is.True);
            Assert.That(table.IsReserved(99), Is.False);
        }

        [Test]
        public void TryGetFindsOnlyTheIdsInTheTable()
        {
            var table = Table();

            Assert.That(table.TryGet(_known, out var known), Is.True);
            Assert.That(known.Id, Is.EqualTo(_known));
            Assert.That(table.TryGet(_reserved, out var reserved), Is.False);
            Assert.That(reserved, Is.Null);
        }

        private static MessageTable Table()
        {
            return new MessageTable(new IMessage[] { new TestMessage(_known), new OtherTestMessage(30) }, new[] { _reserved });
        }
    }
}
