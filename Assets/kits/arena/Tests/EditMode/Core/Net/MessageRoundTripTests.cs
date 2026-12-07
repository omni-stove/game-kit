using System;
using System.Numerics;
using Arena.Core.Net;
using GameKit.Core;
using GameKit.Net;
using NUnit.Framework;

namespace Arena.Core.Tests.Net
{
    // Unity の EditMode テストと dotnet/Arena.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class MessageRoundTripTests
    {
        private static readonly Loadout _loadout = new Loadout(
            PartCatalog.SturdyFrameId, PartCatalog.SpringLegsId, PartCatalog.NeedleGunId, PartCatalog.LobBombId, PartCatalog.DrifterPodId);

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
            foreach (var slot in PartSlots.All)
            {
                Assert.That(hello.Loadout.IdOf(slot), Is.EqualTo(_loadout.IdOf(slot)), slot.ToString());
            }
        }

        [Test]
        public void AGuestHelloIsTheHeaderAndSixLengthPrefixedIds()
        {
            var bytes = Bytes(new GuestHelloMessage { RobotId = "r", Loadout = new Loadout("a", "b", "c", "d", "e") });

            // id 2 + 版 1 + 文字列 6 つ (長さ 2 + 1 文字)
            Assert.That(bytes.Count, Is.EqualTo(3 + (6 * 3)));
            Assert.That(bytes.Array[0], Is.EqualTo((byte)ArenaMessageIds.GuestHello));
            Assert.That(bytes.Array[2], Is.EqualTo((byte)1));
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
            Assert.That(start.HostLoadout.Gun, Is.EqualTo(PartCatalog.NeedleGunId));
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
                Input = new InputFrame(new Vector2(0.6f, -0.5f), true, false, true, false, true),
            };

            var bytes = Bytes(sent);
            var input = (GuestInputMessage)HostTable().Read(bytes);

            // id 2 + 版 1 + 番号 4 + 受けた tick 4 + 移動 8 + ボタン 1
            Assert.That(bytes.Count, Is.EqualTo(20));
            Assert.That(bytes.Array[bytes.Count - 1], Is.EqualTo((byte)(InputBits.Jump | InputBits.Gun | InputBits.Pod)));
            Assert.That(input.Sequence, Is.EqualTo(7));
            Assert.That(input.AckTick, Is.EqualTo(41));
            Assert.That(input.Input.Move.X, Is.EqualTo(0.6f));
            Assert.That(input.Input.Move.Y, Is.EqualTo(-0.5f));
            Assert.That(input.Input.Jump, Is.True);
            Assert.That(input.Input.Dash, Is.False);
            Assert.That(input.Input.FireGun, Is.True);
            Assert.That(input.Input.FireBomb, Is.False);
            Assert.That(input.Input.FirePod, Is.True);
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
            var buttons = Bytes(new GuestInputMessage()).Array;
            buttons[buttons.Length - 1] = InputBits.Limit;
            Assert.Throws<MessageReadException>(() => HostTable().Read(new ArraySegment<byte>(buttons)));

            var writer = new MessageWriter();
            writer.WriteUInt16(ArenaMessageIds.GuestInput);
            writer.WriteByte(1);
            writer.WriteInt32(0);
            writer.WriteInt32(-1);
            writer.WriteVector2(new Vector2(float.NaN, 0f));
            writer.WriteByte(0);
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
            latch.Add(InputBits.Of(new InputFrame(new Vector2(1f, 0f), true, false, false, false, false)));
            latch.Add(InputBits.Of(new InputFrame(new Vector2(0f, 1f), false, false, true, false, false)));

            var first = InputBits.Frame(new Vector2(0f, 1f), latch.Take());
            var second = InputBits.Frame(new Vector2(0f, 1f), latch.Take());

            Assert.That(first.Jump, Is.True, "a jump pressed and let go before the send is kept");
            Assert.That(first.FireGun, Is.True);
            Assert.That(first.Move, Is.EqualTo(new Vector2(0f, 1f)));
            Assert.That(second.Jump, Is.False, "the jump is gone once it was taken");
            Assert.That(second.FireGun, Is.True, "the gun still held is kept until the next input arrives");
        }
    }
}
