using System;
using System.Numerics;
using GameKit.Samples.Arena.Core.Net;
using GameKit.Core;
using GameKit.Net;
using NUnit.Framework;

namespace GameKit.Samples.Arena.Core.Tests.Net
{
    // Unity の EditMode テストと dotnet/GameKit.Samples.Arena.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class MessageRoundTripTests
    {
        private static readonly EquippedItem[] _loadout =
        {
            new EquippedItem(Armory.FrameSlotId, Armory.SturdyFrameId),
            new EquippedItem(Armory.LegsSlotId, Armory.SpringLegsId),
            new EquippedItem(Armory.GunSlotId, Armory.NeedleGunId),
            new EquippedItem(Armory.BombSlotId, Armory.LobBombId),
            new EquippedItem(Armory.PodSlotId, Armory.DrifterPodId),
        };

        private static MessageTable HostTable() => new MessageTable(new IMessage[] { new GuestHelloMessage(), new GuestInputMessage() });

        private static MessageTable GuestTable() => new MessageTable(new IMessage[] { new MatchStartMessage(), new SnapshotMessage(), new MatchEndedMessage() });

        private static ArraySegment<byte> Bytes(IMessage message)
        {
            var writer = new MessageWriter();
            writer.WriteMessage(message);
            return new ArraySegment<byte>(writer.ToArray());
        }

        [Test]
        public void TheIdsSitInTheRangesOfTheirDirection()
        {
            Assert.That(MessageIdRange.KindOf(ArenaMessageIds.GuestHello), Is.EqualTo(MessageIdKind.Request));
            Assert.That(MessageIdRange.KindOf(ArenaMessageIds.GuestInput), Is.EqualTo(MessageIdKind.Request));
            Assert.That(MessageIdRange.KindOf(ArenaMessageIds.Snapshot), Is.EqualTo(MessageIdKind.State));
            Assert.That(MessageIdRange.KindOf(ArenaMessageIds.MatchStart), Is.EqualTo(MessageIdKind.Event));
            Assert.That(MessageIdRange.KindOf(ArenaMessageIds.MatchEnded), Is.EqualTo(MessageIdKind.Event));
        }

        [Test]
        public void AGuestHelloCarriesTheRobotAndThePartIds()
        {
            var read = HostTable().Read(Bytes(new GuestHelloMessage { RobotId = RobotCatalog.SwiftId, Loadout = _loadout }));

            Assert.That(read, Is.TypeOf<GuestHelloMessage>());
            var hello = (GuestHelloMessage)read;
            Assert.That(hello.RobotId, Is.EqualTo(RobotCatalog.SwiftId));
            Assert.That(hello.Loadout, Is.EqualTo(_loadout), "the slot and part ids in the order they were sent");
        }

        [Test]
        public void AGuestHelloIsTheHeaderTheRobotAndACountedListOfSlotAndPartIds()
        {
            var bytes = Bytes(new GuestHelloMessage { RobotId = "r", Loadout = new[] { new EquippedItem("g", Armory.NeedleGunId) } });

            // id 2 + 版 1 + 機体 (長さ 2 + 1 文字) + 数 1 + 枠 (長さ 2 + 1 文字) + パーツ (長さ 2 + 36 文字)
            Assert.That(bytes.Count, Is.EqualTo(3 + 3 + 1 + 3 + 38));
            Assert.That(bytes.Array[0], Is.EqualTo((byte)ArenaMessageIds.GuestHello));
            Assert.That(bytes.Array[2], Is.EqualTo((byte)2), "the version went up when the fixed five slots became a list");
            Assert.That(bytes.Array[6], Is.EqualTo((byte)1), "one entry");
        }

        [Test]
        public void AGuestHelloWithoutPartsCarriesAnEmptyList()
        {
            var hello = (GuestHelloMessage)HostTable().Read(Bytes(new GuestHelloMessage { RobotId = RobotCatalog.SwiftId }));

            Assert.That(hello.Loadout, Is.Empty);
        }

        [Test]
        public void AnEntryThatIsNotASlotAndPartIdIsRejected()
        {
            var writer = new MessageWriter();
            writer.WriteUInt16(ArenaMessageIds.GuestHello);
            writer.WriteByte(2);
            writer.WriteString(RobotCatalog.SwiftId, LoadoutWire.MaxIdBytes);
            writer.WriteByte(1);
            writer.WriteString(Armory.GunSlotId, LoadoutWire.MaxIdBytes);
            writer.WriteString("gun.needle", LoadoutWire.MaxIdBytes);

            Assert.Throws<MessageReadException>(() => HostTable().Read(writer.AsSegment()));
        }

        [Test]
        public void MoreEntriesThanACountByteHoldsAreNotWritten()
        {
            var many = new EquippedItem[LoadoutWire.MaxEntries + 1];
            for (var i = 0; i < many.Length; i++)
            {
                many[i] = new EquippedItem("s" + i, Armory.NeedleGunId);
            }

            Assert.Throws<InvalidOperationException>(() => new MessageWriter().WriteMessage(new GuestHelloMessage { RobotId = "r", Loadout = many }));
        }

        [Test]
        public void AMatchStartCarriesTheStageTheHostAndTheTickRate()
        {
            var sent = new MatchStartMessage
            {
                StageId = StageSpec.PillarsId,
                HostRobotId = RobotCatalog.BastionId,
                HostLoadout = _loadout,
                TickRate = 30,
            };

            var start = (MatchStartMessage)GuestTable().Read(Bytes(sent));

            Assert.That(start.StageId, Is.EqualTo(StageSpec.PillarsId));
            Assert.That(start.HostRobotId, Is.EqualTo(RobotCatalog.BastionId));
            Assert.That(start.HostLoadout, Is.EqualTo(_loadout));
            Assert.That(start.TickRate, Is.EqualTo(30));
        }

        [Test]
        public void AMatchStartOutsideTheTickRatesIsNotWrittenOrRead()
        {
            var writer = new MessageWriter();
            Assert.Throws<InvalidOperationException>(() => writer.WriteMessage(new MatchStartMessage { TickRate = 0 }));
            Assert.That(writer.Length, Is.Zero);

            var bytes = Bytes(new MatchStartMessage { StageId = "s", HostRobotId = "r", HostLoadout = _loadout, TickRate = 30 }).Array;
            bytes[bytes.Length - 2] = 0;
            bytes[bytes.Length - 1] = 0;
            Assert.Throws<MessageReadException>(() => GuestTable().Read(new ArraySegment<byte>(bytes)));
        }

        [Test]
        public void AnInputCarriesTheSequenceTheAckAndTheButtons()
        {
            var sent = new GuestInputMessage
            {
                Sequence = 7,
                AckTick = 41,
                Input = new InputFrame(new Vector2(0.6f, -0.5f), true, false, InputFrame.FireBit(0) | InputFrame.FireBit(2) | InputFrame.FireBit(7)),
            };

            var bytes = Bytes(sent);
            var input = (GuestInputMessage)HostTable().Read(bytes);

            // id 2 + 版 1 + 番号 4 + 受けた tick 4 + 移動 8 + ボタン 2
            Assert.That(bytes.Count, Is.EqualTo(21));
            Assert.That(bytes.Array[2], Is.EqualTo((byte)2));
            var buttons = bytes.Array[bytes.Count - 2] | (bytes.Array[bytes.Count - 1] << 8);
            Assert.That(buttons, Is.EqualTo(InputBits.Jump | (1 << InputBits.FireShift) | (4 << InputBits.FireShift) | (128 << InputBits.FireShift)));
            Assert.That(input.Sequence, Is.EqualTo(7));
            Assert.That(input.AckTick, Is.EqualTo(41));
            Assert.That(input.Input.Move.X, Is.EqualTo(0.6f));
            Assert.That(input.Input.Move.Y, Is.EqualTo(-0.5f));
            Assert.That(input.Input.Jump, Is.True);
            Assert.That(input.Input.Dash, Is.False);
            Assert.That(input.Input.Fire, Is.EqualTo(sent.Input.Fire), "every fire button, the last of the eight too");
            Assert.That(input.Input.Fires(1), Is.False);
        }

        [Test]
        public void AnInputBeforeAnySnapshotAcksNoTick()
        {
            var input = (GuestInputMessage)HostTable().Read(Bytes(new GuestInputMessage()));

            Assert.That(input.AckTick, Is.EqualTo(SnapshotHistory<ArenaSnapshot>.NoTick));
        }

        [Test]
        public void AnInputWithUnknownButtonsOrANonFiniteMoveIsRejected()
        {
            var unknown = new MessageWriter();
            unknown.WriteUInt16(ArenaMessageIds.GuestInput);
            unknown.WriteByte(2);
            unknown.WriteInt32(0);
            unknown.WriteInt32(-1);
            unknown.WriteVector2(Vector2.Zero);
            unknown.WriteUInt16((ushort)InputBits.Limit);
            Assert.Throws<MessageReadException>(() => HostTable().Read(unknown.AsSegment()));

            var writer = new MessageWriter();
            writer.WriteUInt16(ArenaMessageIds.GuestInput);
            writer.WriteByte(2);
            writer.WriteInt32(0);
            writer.WriteInt32(-1);
            writer.WriteVector2(new Vector2(float.NaN, 0f));
            writer.WriteUInt16(0);
            Assert.Throws<MessageReadException>(() => HostTable().Read(writer.AsSegment()));
        }

        [Test]
        public void TheMatchEndCarriesTheWinnerOrADraw()
        {
            foreach (var winner in new Side?[] { null, Side.Alpha, Side.Bravo })
            {
                var ended = (MatchEndedMessage)GuestTable().Read(Bytes(new MatchEndedMessage { Winner = winner }));
                Assert.That(ended.Winner, Is.EqualTo(winner));
            }

            // 以前の 1 機目・2 機目と同じ値で送るので、版を上げずに前の版の相手と話せる。
            Assert.That(Bytes(new MatchEndedMessage { Winner = Side.Alpha }).Array[3], Is.EqualTo((byte)1));
            Assert.That(Bytes(new MatchEndedMessage { Winner = Side.Bravo }).Array[3], Is.EqualTo(WinnerWire.Bravo));
            Assert.That(WinnerWire.Bravo, Is.EqualTo((byte)2));
            Assert.Throws<ArgumentOutOfRangeException>(() => WinnerWire.Of(new Side(2)));
        }

        [Test]
        public void EachSideReadsOnlyWhatTheOtherSends()
        {
            Assert.Throws<MessageReadException>(() => HostTable().Read(Bytes(new MatchEndedMessage())));
            Assert.Throws<MessageReadException>(() => GuestTable().Read(Bytes(new GuestInputMessage())));
            Assert.Throws<MessageReadException>(() => HostTable().Read(new ArraySegment<byte>(new byte[] { 0xFF, 0xFF, 1 })));
        }

        [Test]
        public void ASnapshotMessageCarriesTheSnapshot()
        {
            var sent = ArenaSnapshotTests.Build(3, 1f, 2f);

            var read = (SnapshotMessage)GuestTable().Read(Bytes(new SnapshotMessage { Snapshot = sent }));

            Assert.That(read.Snapshot.Tick, Is.EqualTo(3));
            Assert.That(read.Snapshot.IsComplete, Is.True);
            Assert.That(read.Snapshot.Robots.Count, Is.EqualTo(2));
            Assert.That(read.Snapshot.Shots.Count, Is.EqualTo(1));
        }

        [Test]
        public void TheLatchKeepsAPressUntilItIsTaken()
        {
            var latch = new ButtonLatch();
            latch.Add(InputBits.Of(new InputFrame(new Vector2(1f, 0f), true, false)));
            latch.Add(InputBits.Of(new InputFrame(new Vector2(0f, 1f), false, false, InputFrame.FireBit(0))));

            var first = InputBits.Frame(new Vector2(0f, 1f), latch.Take());
            var second = InputBits.Frame(new Vector2(0f, 1f), latch.Take());

            Assert.That(first.Jump, Is.True, "a jump pressed and let go before the send is kept");
            Assert.That(first.Fires(0), Is.True);
            Assert.That(first.Move, Is.EqualTo(new Vector2(0f, 1f)));
            Assert.That(second.Jump, Is.False, "the jump is gone once it was taken");
            Assert.That(second.Fires(0), Is.True, "the gun still held is kept until the next input arrives");
        }
    }
}
