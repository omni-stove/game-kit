using System;
using GameKit.Core;
using GameKit.Net;
using NUnit.Framework;
using Shooter.Core;

namespace Shooter.Protocol.Tests
{
    // 基準を解く部分を GameKit.Net の DeltaSnapshot に分ける前の版が書いていたバイト列と同じものを書くかを確かめる
    public sealed class SnapshotWireFormatTests
    {
        private static readonly byte[] _unchangedDelta =
        {
            0x30, 0x00,             // Id (MessageIds.Snapshot = 48)
            0x24,                   // 版 (36)
            0x0B, 0x00, 0x00, 0x00, // tick 11
            0x0A, 0x00, 0x00, 0x00, // 基準の tick 10
            0x00, 0x00,             // 試合の部分のビット (変わっていない)
            0x00,                   // 持ち主なし
            0x01,                   // 人の数
            0x03, 0x00, 0x00, 0x00, // 人の Id 3
            0x00, 0x00,             // 人の部分のビット (変わっていない)
            0x00,                   // 投げ物の数
            0x00,                   // 拠点の数
            0x00,                   // 飛ぶ弾の数
            0x00,                   // 乗り物の数
            0x00,                   // 目的の物の数
            0x00,                   // 設置物の数
        };

        private static readonly byte[] _fullHead =
        {
            0x30, 0x00,             // Id
            0x24,                   // 版
            0x0A, 0x00, 0x00, 0x00, // tick 10
            0xFF, 0xFF, 0xFF, 0xFF, // 基準なし
            0xFF, 0x01,             // 試合の部分のビット (MatchFields.All)
        };

        [Test]
        public void AnUnchangedDeltaWritesTheSameBytesAsBefore()
        {
            var baseline = OnePlayer(10);
            var current = OnePlayer(11);
            current.Baseline = baseline;
            var writer = new MessageWriter();

            writer.WriteMessage(current);

            Assert.That(writer.ToArray(), Is.EqualTo(_unchangedDelta));
        }

        [Test]
        public void TheBytesOfThePreviousVersionAreReadAndResolveAgainstTheirBaseline()
        {
            var baseline = OnePlayer(10);
            var full = new MessageWriter();
            full.WriteMessage(baseline);
            var table = MatchMessages.CreateClientTable();
            var received = new SnapshotMessage();
            received.CopyFrom((SnapshotMessage)table.Read(full.AsSegment()));

            var got = (SnapshotMessage)table.Read(new ArraySegment<byte>(_unchangedDelta));

            Assert.That(got.Tick, Is.EqualTo(11));
            Assert.That(got.BaselineTick, Is.EqualTo(10));
            Assert.That(got.IsComplete, Is.False);
            Assert.That(got.TryResolve(received), Is.True);
            Assert.That(got.Players.Count, Is.EqualTo(1));
            Assert.That(got.Players[0].PlayerId, Is.EqualTo(3));
            Assert.That(got.Players[0].Team, Is.EqualTo(Team.Bravo));
            Assert.That(got.Players[0].WeaponId, Is.EqualTo("rifle"));
            Assert.That(got.Players[0].Health, Is.EqualTo(80));
        }

        [Test]
        public void AFullSnapshotStartsWithItsTickAndNoBaseline()
        {
            var writer = new MessageWriter();

            writer.WriteMessage(OnePlayer(10));

            var head = new byte[_fullHead.Length];
            Array.Copy(writer.ToArray(), head, head.Length);
            Assert.That(head, Is.EqualTo(_fullHead));
        }

        private static SnapshotMessage OnePlayer(int tick)
        {
            var snapshot = new SnapshotMessage { Tick = tick };
            snapshot.Match.Rules = MatchRulesSync.From(GameRules.Default);
            ref var player = ref snapshot.Players.Add();
            player.PlayerId = 3;
            player.Team = Team.Bravo;
            player.WeaponId = "rifle";
            player.Health = 80;
            return snapshot;
        }
    }
}
