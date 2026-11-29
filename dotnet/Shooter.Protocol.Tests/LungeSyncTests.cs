using System;
using System.Numerics;
using GameKit.Net;
using NUnit.Framework;
using Shooter.Core;

namespace Shooter.Protocol.Tests
{
    public sealed class LungeSyncTests
    {
        [Test]
        public void TheOwnersLungeRoundTrips()
        {
            var sent = Snapshot(10, CharacterLungeState.Resume(new Vector3(2.5f, 0f, -1.5f), 0.15f));

            var got = Send(sent, null);

            Assert.That(got.Owner.Lunge.IsLunging, Is.True);
            Assert.That(got.Owner.Lunge.Velocity, Is.EqualTo(new Vector3(2.5f, 0f, -1.5f)));
            Assert.That(got.Owner.Lunge.SecondsLeft, Is.EqualTo(0.15f));
        }

        [Test]
        public void AnUnchangedLungeIsFilledFromTheBaselineAndAnEndIsSent()
        {
            var lunging = CharacterLungeState.Resume(new Vector3(3f, 0f, 0f), 0.1f);
            var baseline = Snapshot(10, lunging);
            var unchanged = Snapshot(11, lunging);
            var ended = Snapshot(12, CharacterLungeState.None);

            var gotUnchanged = Send(unchanged, baseline);
            var gotEnded = Send(ended, baseline);

            Assert.That(gotUnchanged.TryResolve(Send(baseline, null)), Is.True);
            Assert.That(gotUnchanged.Owner.Lunge, Is.EqualTo(lunging));
            Assert.That(gotEnded.TryResolve(Send(baseline, null)), Is.True);
            Assert.That(gotEnded.Owner.Lunge, Is.EqualTo(CharacterLungeState.None));
        }

        [Test]
        public void ClearingASnapshotForgetsTheLunge()
        {
            var snapshot = Snapshot(10, CharacterLungeState.Resume(Vector3.UnitX, 0.2f));

            snapshot.Clear();

            Assert.That(snapshot.Owner.Lunge.IsLunging, Is.False);
        }

        [Test]
        public void ALungeWithAnUpwardSpeedIsUnreadable()
        {
            var writer = new MessageWriter();
            writer.WriteMessage(Snapshot(10, CharacterLungeState.Resume(new Vector3(1.5f, 0f, 2.5f), 0.125f)));
            var bytes = writer.AsSegment().ToArray();

            // 速度の x・y・z は秒数の直前に並ぶ
            var seconds = IndexOf(bytes, BitConverter.GetBytes(0.125f));
            Assert.That(BitConverter.ToSingle(bytes, seconds - 8), Is.EqualTo(0f), "the offset points at the vertical speed");
            BitConverter.TryWriteBytes(new Span<byte>(bytes, seconds - 8, 4), 1f);

            Assert.Throws<MessageReadException>(() => MatchMessages.CreateClientTable().Read(new ArraySegment<byte>(bytes)));
        }

        [Test]
        public void TheProtocolVersionsMoveOnForTheLunge()
        {
            Assert.That(MatchProtocol.Version, Is.EqualTo(46));
            Assert.That(SnapshotMessage.CurrentVersion, Is.EqualTo(35));
        }

        private static SnapshotMessage Snapshot(int tick, CharacterLungeState lunge)
        {
            var snapshot = new SnapshotMessage { Tick = tick, HasOwner = true };
            snapshot.Owner.LastProcessedInputTick = tick - 1;
            snapshot.Owner.Lunge = lunge;
            snapshot.Players.Add().PlayerId = 1;
            return snapshot;
        }

        private static SnapshotMessage Send(SnapshotMessage message, SnapshotMessage baseline)
        {
            message.Baseline = baseline;
            var writer = new MessageWriter();
            writer.WriteMessage(message);
            message.Baseline = null;
            var copy = new SnapshotMessage();
            copy.CopyFrom((SnapshotMessage)MatchMessages.CreateClientTable().Read(writer.AsSegment()));
            return copy;
        }

        private static int IndexOf(byte[] bytes, byte[] pattern)
        {
            for (var i = bytes.Length - pattern.Length; i >= 0; i--)
            {
                if (bytes.AsSpan(i, pattern.Length).SequenceEqual(pattern))
                {
                    return i;
                }
            }

            throw new InvalidOperationException("pattern not found");
        }
    }
}
