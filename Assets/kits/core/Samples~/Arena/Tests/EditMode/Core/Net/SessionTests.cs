using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using GameKit.Core;
using GameKit.Net;
using GameKit.Samples.Arena.Core.Net;
using NUnit.Framework;

namespace GameKit.Samples.Arena.Core.Tests.Net
{
    // Unity の EditMode テストと dotnet/GameKit.Samples.Arena.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class SessionTests
    {
        private const float _dt = 1f / 60f;
        private const ushort _port = 7790;

        private const string _nowhere = "00000000-0000-4000-8000-000000000000";

        private static readonly EquippedItem[] _loadout =
        {
            new EquippedItem(Armory.FrameSlotId, Armory.SturdyFrameId),
            new EquippedItem(Armory.LegsSlotId, Armory.SpringLegsId),
            new EquippedItem(Armory.GunSlotId, Armory.NeedleGunId),
            new EquippedItem(Armory.BombSlotId, Armory.LobBombId),
            new EquippedItem(Armory.PodSlotId, Armory.DrifterPodId),
        };

        private static readonly EquippedItem[] _nimble = With(With(_loadout, Armory.FrameSlotId, Armory.NimbleFrameId), Armory.LegsSlotId, Armory.GlideLegsId);

        private static readonly NetSettings _settings = new NetSettings(30, 2f);

        private static readonly InputFrame _forward = new InputFrame(new Vector2(0f, 1f), false, false);

        [Test]
        public void BothSidesStartTheSameMatchWithEachOthersParts()
        {
            using var pair = new Pair();

            pair.Run(3);

            var host = pair.Host.Game;
            var guest = pair.Guest.Game;
            Assert.That(host, Is.Not.Null);
            Assert.That(guest, Is.Not.Null);
            Assert.That(pair.HostStarted, Is.EqualTo(1));
            Assert.That(pair.GuestStarted, Is.EqualTo(1));
            Assert.That(guest.Stage.Spec.Id, Is.EqualTo(host.Stage.Spec.Id));
            Assert.That(host.Robots, Has.Count.EqualTo(2), "an online match stays one on one");
            Assert.That(host.RobotSpecOf(NetSeats.GuestRobotId).Id, Is.EqualTo(RobotCatalog.SwiftId));
            Assert.That(guest.RobotSpecOf(NetSeats.HostRobotId).Id, Is.EqualTo(RobotCatalog.BastionId));
            Assert.That(host.SideOf(NetSeats.HostRobotId), Is.EqualTo(Side.Alpha));
            Assert.That(guest.SideOf(NetSeats.GuestRobotId), Is.EqualTo(Side.Bravo));

            var guestBuild = Content.Default.Build(_nimble);
            var hostBuild = Content.Default.Build(_loadout);
            Assert.That(host.RobotOf(NetSeats.GuestRobotId).Health.Max, Is.EqualTo(guestBuild.MaxHealth));
            Assert.That(host.RobotOf(NetSeats.GuestRobotId).Sheet.Value(ArenaStats.WalkSpeed), Is.EqualTo(guestBuild.Value(ArenaStats.WalkSpeed)));
            Assert.That(host.RobotOf(NetSeats.GuestRobotId).Build.Equipped, Is.EqualTo(_nimble), "the host rebuilt the parts the guest sent");
            Assert.That(guest.RobotOf(NetSeats.HostRobotId).Health.Max, Is.EqualTo(hostBuild.MaxHealth));
            Assert.That(guest.RobotOf(NetSeats.HostRobotId).Build.Equipped, Is.EqualTo(_loadout));
            Assert.That(guest.RobotOf(NetSeats.GuestRobotId).Health.Max, Is.EqualTo(guestBuild.MaxHealth));
            Assert.That(guestBuild.MaxHealth, Is.Not.EqualTo(hostBuild.MaxHealth), "the two frames differ, so a swapped build would show");
            Assert.That(host.State, Is.EqualTo(GameModeState.Playing));
            Assert.That(guest.State, Is.EqualTo(GameModeState.Waiting), "the guest never steps its own copy");
        }

        [Test]
        public void TheGuestSeesWhereTheHostRobotsStand()
        {
            using var pair = new Pair();

            pair.Run(90);

            Assert.That(pair.Guest.View.HasPose, Is.True);
            Assert.That(pair.Guest.LatestTick, Is.GreaterThan(0));
            foreach (var robot in pair.Host.Game.Robots)
            {
                Assert.That(pair.Guest.View.TryGetRobot(robot.Id, out var pose), Is.True);
                Assert.That(Vector3.Distance(pose.Position, robot.Position), Is.LessThan(1e-3f), robot.Id.ToString(System.Globalization.CultureInfo.InvariantCulture));
                Assert.That(pose.Health, Is.EqualTo(robot.Health.Current));
                Assert.That(pose.MaxHealth, Is.EqualTo(robot.Health.Max));
            }
        }

        [Test]
        public void TheGuestInputMovesTheSecondRobot()
        {
            using var pair = new Pair();
            pair.Run(10);
            var start = pair.Host.Game.RobotOf(NetSeats.GuestRobotId).Position;
            var firstStart = pair.Host.Game.RobotOf(NetSeats.HostRobotId).Position;

            pair.Run(60, guest: _forward);

            Assert.That(Vector3.Distance(pair.Host.Game.RobotOf(NetSeats.GuestRobotId).Position, start), Is.GreaterThan(0.5f));
            Assert.That(Vector3.Distance(pair.Host.Game.RobotOf(NetSeats.HostRobotId).Position, firstStart), Is.LessThan(0.01f));
        }

        [Test]
        public void TheHostSendsDeltasAgainstWhatTheGuestAcknowledged()
        {
            using var pair = new Pair();

            pair.Run(60);

            Assert.That(pair.Host.Tick, Is.GreaterThan(10));
            Assert.That(pair.Host.AckedTick, Is.GreaterThanOrEqualTo(0));
            Assert.That(pair.HostTransport.SentChannels, Does.Contain(TransportChannel.Unreliable));
        }

        [Test]
        public void ADroppedSnapshotOnlyDelaysTheView()
        {
            using var pair = new Pair();
            pair.Run(30);

            // ゲストが先に更新されるため、直前に送られた分が受信箱に残っている。1 フレームで読み切ってから基準にする
            pair.HostTransport.DropUnreliable = true;
            pair.Run(1);
            var seen = pair.Guest.LatestTick;

            pair.Run(30);
            Assert.That(pair.Guest.LatestTick, Is.EqualTo(seen));

            pair.HostTransport.DropUnreliable = false;
            pair.Run(30);
            Assert.That(pair.Guest.LatestTick, Is.GreaterThan(seen));
            Assert.That(pair.Guest.View.HasPose, Is.True);
        }

        [Test]
        public void TheGuestSeesAMovingRobotMoveBetweenSnapshots()
        {
            using var pair = new Pair();
            pair.Run(10);
            pair.Run(20, guest: _forward);

            // 30Hz のスナップショットを 60fps で出すので、補間しなければ動くのは 2 フレームに 1 度になる。
            var moved = 0;
            Assert.That(pair.Guest.View.TryGetRobot(NetSeats.GuestRobotId, out var previous), Is.True);
            for (var frame = 0; frame < 40; frame++)
            {
                pair.Run(1, guest: _forward);
                Assert.That(pair.Guest.View.TryGetRobot(NetSeats.GuestRobotId, out var pose), Is.True);
                if (Vector3.Distance(pose.Position, previous.Position) > 1e-5f)
                {
                    moved++;
                }

                previous = pose;
            }

            Assert.That(moved, Is.GreaterThan(30));
        }

        [Test]
        public void BothSidesAgreeOnTheWinner()
        {
            using var pair = new Pair();
            pair.Run(10);

            var loser = pair.Host.Game.RobotOf(NetSeats.GuestRobotId).Health;
            loser.TakeDamage(loser.Max);
            pair.Run(3);

            var first = Side.Alpha;
            Assert.That(pair.HostEnded, Is.EqualTo(new Side?[] { first }));
            Assert.That(pair.GuestEnded, Is.EqualTo(new Side?[] { first }));
            Assert.That(pair.Host.HasEnded, Is.True);
            Assert.That(pair.Guest.HasEnded, Is.True);
            Assert.That(pair.Guest.Winner, Is.EqualTo(pair.Host.Game.Winner));
        }

        [Test]
        public void TheEndIsSentEvenWhenTheLastSnapshotIsDropped()
        {
            using var pair = new Pair();
            pair.Run(10);
            pair.HostTransport.DropUnreliable = true;

            var loser = pair.Host.Game.RobotOf(NetSeats.HostRobotId).Health;
            loser.TakeDamage(loser.Max);
            pair.Run(3);

            Assert.That(pair.GuestEnded, Is.EqualTo(new Side?[] { Side.Bravo }));
        }

        [Test]
        public void TheHostTurnsAwayAGuestWithAnUnknownPartAndWaitsForTheNext()
        {
            using var host = HostOnly(out var hostTransport, out var rejected);
            var stranger = Raw(hostTransport);
            host.Update(InputFrame.None, _dt);

            stranger.SendMessage(new GuestHelloMessage { RobotId = RobotCatalog.SwiftId, Loadout = With(_loadout, Armory.GunSlotId, _nowhere) });
            host.Update(InputFrame.None, _dt);

            Assert.That(rejected.Select(r => r.Key), Is.EqualTo(new[] { NetReasons.UnknownPart }));
            Assert.That(host.Game, Is.Null);
            Assert.That(host.HasGuest, Is.False);
            Assert.That(stranger.Drain().Where(e => e.Kind == TransportEventKind.Disconnected).Select(e => e.Reason), Is.EqualTo(new[] { NetReasons.UnknownPart }));

            var guest = new GuestSession(Raw(hostTransport, connect: false), Content.Default, RobotCatalog.SwiftId, _nimble, _settings);
            guest.Join("127.0.0.1", _port);
            for (var i = 0; i < 3; i++)
            {
                guest.Update(InputFrame.None, _dt);
                host.Update(InputFrame.None, _dt);
            }

            Assert.That(host.Game, Is.Not.Null);
            guest.Dispose();
        }

        [Test]
        public void TheHostTurnsAwayAnUnknownRobotAndAPartInTheWrongSlot()
        {
            AssertHostRejects(new GuestHelloMessage { RobotId = "robot.nowhere", Loadout = _loadout }, NetReasons.UnknownRobot);
            AssertHostRejects(
                new GuestHelloMessage { RobotId = RobotCatalog.SwiftId, Loadout = With(_loadout, Armory.FrameSlotId, Armory.NeedleGunId) },
                NetReasons.UnknownPart);
            AssertHostRejects(
                new GuestHelloMessage { RobotId = RobotCatalog.SwiftId, Loadout = new[] { new EquippedItem("arm", Armory.NeedleGunId) } },
                NetReasons.UnknownPart);
            AssertHostRejects(
                new GuestHelloMessage { RobotId = RobotCatalog.SwiftId, Loadout = new[] { _loadout[2], _loadout[2] } },
                NetReasons.UnknownPart);
        }

        [Test]
        public void AGuestWithAnEmptySlotIsLetIn()
        {
            using var host = HostOnly(out var hostTransport, out var rejected);
            var stranger = Raw(hostTransport);
            host.Update(InputFrame.None, _dt);

            stranger.SendMessage(new GuestHelloMessage { RobotId = RobotCatalog.SwiftId, Loadout = With(_loadout, Armory.PodSlotId, null) });
            host.Update(InputFrame.None, _dt);

            Assert.That(rejected, Is.Empty);
            Assert.That(host.Game, Is.Not.Null);
            Assert.That(host.Game.RobotOf(NetSeats.GuestRobotId).Build.ItemIn(Armory.PodSlotId), Is.Null);
            Assert.That(host.Game.EmitterOf(NetSeats.GuestRobotId, Armory.PodSlotId), Is.Null, "the empty pod slot does not shoot");
        }

        [Test]
        public void TheHostTurnsAwayBytesItCannotRead()
        {
            using var host = HostOnly(out var hostTransport, out var rejected);
            var stranger = Raw(hostTransport);
            host.Update(InputFrame.None, _dt);

            stranger.SendRaw(new byte[] { 0xFF, 0xFF, 1 });
            host.Update(InputFrame.None, _dt);

            Assert.That(rejected.Select(r => r.Key), Is.EqualTo(new[] { NetReasons.BadMessage }));
        }

        [Test]
        public void ASecondGuestFindsTheRoomFull()
        {
            using var pair = new Pair();
            pair.Run(3);

            var late = Raw(pair.HostTransport);
            pair.Run(1);

            Assert.That(late.Drain().Where(e => e.Kind == TransportEventKind.Disconnected).Select(e => e.Reason), Is.EqualTo(new[] { NetReasons.RoomFull }));
            Assert.That(pair.Host.HasGuest, Is.True);
        }

        [Test]
        public void TheGuestTurnsAwayAnUnknownStage()
        {
            AssertGuestRejects(
                new MatchStartMessage { StageId = "stage.nowhere", HostRobotId = RobotCatalog.BastionId, HostLoadout = _loadout, TickRate = 30 },
                NetReasons.UnknownStage);
        }

        [Test]
        public void TheGuestTurnsAwayAnUnknownHostPartOrRobot()
        {
            AssertGuestRejects(
                new MatchStartMessage { StageId = StageSpec.OpenId, HostRobotId = RobotCatalog.BastionId, HostLoadout = With(_loadout, Armory.BombSlotId, _nowhere), TickRate = 30 },
                NetReasons.UnknownPart);
            AssertGuestRejects(
                new MatchStartMessage { StageId = StageSpec.OpenId, HostRobotId = "robot.nowhere", HostLoadout = _loadout, TickRate = 30 },
                NetReasons.UnknownRobot);
        }

        [Test]
        public void TheHostMatchClosesWhenTheGuestLeaves()
        {
            using var pair = new Pair();
            pair.Run(5);

            pair.Guest.Dispose();
            pair.Host.Update(InputFrame.None, _dt);

            Assert.That(pair.HostClosed, Is.EqualTo(new[] { NetReasons.Left }));
            Assert.That(pair.GuestTransport.ShutdownReason, Is.EqualTo(NetReasons.Left));
            Assert.That(pair.GuestTransport.IsDisposed, Is.True);
        }

        [Test]
        public void JoiningNoRoomClosesTheGuest()
        {
            var closed = new List<string>();
            using var guest = new GuestSession(new LoopbackTransport(), Content.Default, RobotCatalog.SwiftId, _nimble, _settings);
            guest.Closed += closed.Add;

            guest.Join("127.0.0.1", _port);
            guest.Update(InputFrame.None, _dt);

            Assert.That(closed, Is.EqualTo(new[] { string.Empty }));
            Assert.That(guest.Game, Is.Null);
        }

        [Test]
        public void ASideCannotOpenWithARobotItCannotBuild()
        {
            Assert.Throws<ArgumentException>(() => new HostSession(new LoopbackTransport(), Content.Default, RobotCatalog.BastionId, With(_loadout, Armory.GunSlotId, _nowhere), StageSpec.OpenId));
            Assert.Throws<ArgumentException>(() => new HostSession(new LoopbackTransport(), Content.Default, RobotCatalog.BastionId, _loadout, "stage.nowhere"));
            Assert.Throws<ArgumentException>(() => new GuestSession(new LoopbackTransport(), Content.Default, "robot.nowhere", _loadout));
        }

        // slotId の枠を itemId に替えた組。itemId が null なら枠を空ける。
        private static EquippedItem[] With(EquippedItem[] equipped, string slotId, string itemId)
        {
            var list = new List<EquippedItem>();
            foreach (var entry in equipped)
            {
                if (!string.Equals(entry.SlotId, slotId, StringComparison.Ordinal))
                {
                    list.Add(entry);
                }
                else if (itemId != null)
                {
                    list.Add(new EquippedItem(slotId, itemId));
                }
            }

            return list.ToArray();
        }

        private static void AssertHostRejects(GuestHelloMessage hello, string reason)
        {
            using var host = HostOnly(out var hostTransport, out var rejected);
            var stranger = Raw(hostTransport);
            host.Update(InputFrame.None, _dt);

            stranger.SendMessage(hello);
            host.Update(InputFrame.None, _dt);

            Assert.That(rejected.Select(r => r.Key), Is.EqualTo(new[] { reason }), hello.RobotId);
            Assert.That(host.Game, Is.Null);
        }

        private static void AssertGuestRejects(MatchStartMessage start, string reason)
        {
            var hostTransport = new LoopbackTransport();
            hostTransport.Listen(string.Empty, _port);
            var rejected = new List<string>();
            var closed = new List<string>();
            using var guest = new GuestSession(new LoopbackTransport { Target = hostTransport }, Content.Default, RobotCatalog.SwiftId, _nimble, _settings);
            guest.Rejected += (key, detail) => rejected.Add(key);
            guest.Closed += closed.Add;
            guest.Join("127.0.0.1", _port);
            guest.Update(InputFrame.None, _dt);
            Assert.That(hostTransport.Drain().Count(e => e.Kind == TransportEventKind.Data), Is.EqualTo(1), "the guest sends its loadout once it is connected");

            hostTransport.SendMessage(start);
            guest.Update(InputFrame.None, _dt);

            Assert.That(rejected, Is.EqualTo(new[] { reason }));
            Assert.That(closed, Is.EqualTo(new[] { reason }));
            Assert.That(guest.Game, Is.Null);
            Assert.That(guest.IsConnected, Is.False);
            Assert.That(hostTransport.Drain().Where(e => e.Kind == TransportEventKind.Disconnected).Select(e => e.Reason), Is.EqualTo(new[] { reason }));
        }

        private static HostSession HostOnly(out LoopbackTransport transport, out List<KeyValuePair<string, string>> rejected)
        {
            transport = new LoopbackTransport();
            var host = new HostSession(transport, Content.Default, RobotCatalog.BastionId, _loadout, StageSpec.OpenId, _settings);
            var list = new List<KeyValuePair<string, string>>();
            host.Rejected += (key, detail) => list.Add(new KeyValuePair<string, string>(key, detail));
            host.Open(string.Empty, _port);
            rejected = list;
            return host;
        }

        private static LoopbackTransport Raw(LoopbackTransport host, bool connect = true)
        {
            var transport = new LoopbackTransport { Target = host };
            if (connect)
            {
                transport.Connect("127.0.0.1", _port);
            }

            return transport;
        }

        private sealed class Pair : IDisposable
        {
            public Pair()
            {
                GuestTransport = new LoopbackTransport { Target = HostTransport };
                Host = new HostSession(HostTransport, Content.Default, RobotCatalog.BastionId, _loadout, StageSpec.OpenId, _settings);
                Guest = new GuestSession(GuestTransport, Content.Default, RobotCatalog.SwiftId, _nimble, _settings);
                Host.Started += game => HostStarted++;
                Guest.Started += game => GuestStarted++;
                Host.Ended += HostEnded.Add;
                Guest.Ended += GuestEnded.Add;
                Host.Closed += HostClosed.Add;
                Host.Open(string.Empty, _port);
                Guest.Join("127.0.0.1", _port);
            }

            public LoopbackTransport HostTransport { get; } = new LoopbackTransport();

            public LoopbackTransport GuestTransport { get; }

            public HostSession Host { get; }

            public GuestSession Guest { get; }

            public int HostStarted { get; private set; }

            public int GuestStarted { get; private set; }

            public List<Side?> HostEnded { get; } = new List<Side?>();

            public List<Side?> GuestEnded { get; } = new List<Side?>();

            public List<string> HostClosed { get; } = new List<string>();

            // 入った側を先に進めるのは、届いたものを読んでから同じフレームで部屋を立てた側が進むようにし、往復を 1 フレームに収めるため。
            public void Run(int frames, InputFrame host = default, InputFrame guest = default)
            {
                for (var i = 0; i < frames; i++)
                {
                    Guest.Update(guest, _dt);
                    Host.Update(host, _dt);
                }
            }

            public void Dispose()
            {
                Guest.Dispose();
                Host.Dispose();
            }
        }
    }
}
