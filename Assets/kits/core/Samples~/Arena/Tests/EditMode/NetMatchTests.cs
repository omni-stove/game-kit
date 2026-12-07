using System.Collections.Generic;
using System.Text.RegularExpressions;
using GameKit.Samples.Arena.Core;
using GameKit.Samples.Arena.Core.Net;
using GameKit.Samples.Arena.Runtime;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace GameKit.Samples.Arena.Tests
{
    // Edit Mode では Update が走らないので、対戦は Bootstrap.Net の Update を直に呼んで進める。
    public sealed class NetMatchTests
    {
        private const float Dt = 1f / 60f;
        private const ushort Port = 7790;

        private static readonly IReadOnlyList<EquippedItem> _loadout = Holdings.Starter.Equipped;

        private Bootstrap _bootstrap;
        private readonly List<System.IDisposable> _sessions = new List<System.IDisposable>();

        [SetUp]
        public void SetUp()
        {
            ArenaSignals.ResetAll();
            _bootstrap = new GameObject("ArenaNetMatchTest").AddComponent<Bootstrap>();
            _bootstrap.Open(Content.Default, new Career(Content.Default, ArenaTournament.Default, Holdings.Starter));
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var session in _sessions)
            {
                session.Dispose();
            }

            _sessions.Clear();
            _bootstrap.CloseOnline();
            if (_bootstrap.Stage != null)
            {
                Object.DestroyImmediate(_bootstrap.Stage.gameObject);
            }

            Object.DestroyImmediate(_bootstrap.gameObject);
            ArenaSignals.ResetAll();
        }

        [Test]
        public void HostingWaitsForAnOpponentUntilTheWaitIsLeft()
        {
            var transport = new PipeTransport();

            Assert.That(_bootstrap.StartOnline(NetRequest.Host(Port), transport), Is.True);

            Assert.That(_bootstrap.Phase, Is.EqualTo(ArenaPhase.Connecting));
            Assert.That(_bootstrap.Net, Is.Not.Null);
            Assert.That(_bootstrap.Net.IsHost, Is.True);
            Assert.That(_bootstrap.LocalRobotId, Is.EqualTo(NetSeats.HostRobotId));
            Assert.That(transport.IsActive, Is.True);
            Assert.That(ArenaSignals.Loadout.HasValue, Is.False, "the loadout screen closes while waiting");

            _bootstrap.ShowLoadout();

            Assert.That(_bootstrap.Phase, Is.EqualTo(ArenaPhase.Loadout));
            Assert.That(_bootstrap.Net, Is.Null);
            Assert.That(transport.IsDisposed, Is.True);
            Assert.That(ArenaSignals.Loadout.Value, Is.SameAs(_bootstrap.Career));
        }

        [Test]
        public void ARoomThatCannotBeOpenedLeadsBackToTheLoadout()
        {
            LogAssert.Expect(LogType.Error, new Regex("could not be opened"));

            Assert.That(_bootstrap.StartOnline(NetRequest.Host(Port), new PipeTransport { FailListen = true }), Is.False);

            Assert.That(_bootstrap.Phase, Is.EqualTo(ArenaPhase.Loadout));
            Assert.That(_bootstrap.Net, Is.Null);
            Assert.That(ArenaSignals.Loadout.Value, Is.SameAs(_bootstrap.Career));
        }

        [Test]
        public void ARoomThatCannotBeOpenedFromTheChosenBuildLeadsBackToTheLoadoutOnTheNextUpdate()
        {
            LogAssert.Expect(LogType.Error, new Regex("could not be opened"));
            _bootstrap.OnlineRequest = NetRequest.Host(Port);
            _bootstrap.OnlineTransport = () => new PipeTransport { FailListen = true };
            var heard = new List<RobotBuild>();
            ArenaSignals.LocalRobot.Changed += heard.Add;
            var build = new RobotBuild(Armory.Default, ArenaStats.DefaultBaseStats, _loadout);

            ArenaSignals.LocalRobot.Publish(build);

            Assert.That(heard, Is.EqualTo(new[] { build }), "the build is not cleared while it is being told");
            Assert.That(_bootstrap.Net, Is.Null);
            Assert.That(ArenaSignals.Loadout.HasValue, Is.False);

            // Edit Mode では Update が走らないので、直に呼ぶ。
            typeof(Bootstrap).GetMethod("Update", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(_bootstrap, null);

            Assert.That(heard, Is.EqualTo(new[] { build, null }), "the old build never comes after the clear");
            Assert.That(_bootstrap.Phase, Is.EqualTo(ArenaPhase.Loadout));
            Assert.That(ArenaSignals.LocalRobot.HasValue, Is.False);
            Assert.That(ArenaSignals.Loadout.Value, Is.SameAs(_bootstrap.Career));
        }

        [Test]
        public void TheHostPlaysTheFirstRobotAndBothSidesSeeTheSameWinner()
        {
            var hostTransport = new PipeTransport();
            _bootstrap.StartOnline(NetRequest.Host(Port), hostTransport);
            var guest = new GuestSession(new PipeTransport { Target = hostTransport }, Content.Default, RobotCatalog.SwiftId, _loadout);
            _sessions.Add(guest);
            guest.Join("127.0.0.1", Port);
            Side? decided = null;
            _bootstrap.OnlineDecided += winner => decided = winner;

            Pump(guest, null, 5);

            Assert.That(_bootstrap.Phase, Is.EqualTo(ArenaPhase.Match));
            Assert.That(_bootstrap.Game, Is.SameAs(_bootstrap.Net.Game));
            Assert.That(_bootstrap.Game.State, Is.EqualTo(GameModeState.Playing));
            Assert.That(_bootstrap.Stage.Fits(_bootstrap.Game), Is.True);
            Assert.That(guest.Game.RobotSpecOf(NetSeats.HostRobotId).Id, Is.EqualTo(_bootstrap.FirstRobotId));
            Assert.That(_bootstrap.Game.Robots, Has.Count.EqualTo(2), "an online match stays one on one");

            var loser = _bootstrap.Game.RobotOf(NetSeats.GuestRobotId).Health;
            loser.TakeDamage(loser.Max);
            Pump(guest, null, 3);

            Assert.That(_bootstrap.Phase, Is.EqualTo(ArenaPhase.Result));
            Assert.That(decided, Is.EqualTo(Side.Alpha));
            Assert.That(guest.Winner, Is.EqualTo(decided));
            Assert.That(_bootstrap.Career.Progress.Cleared, Is.Zero, "an online match does not count toward the tournament");
        }

        [Test]
        public void TheGuestPlaysTheSecondRobotAndReturnsToTheLoadoutWhenTheHostLeaves()
        {
            var hostTransport = new PipeTransport();
            var host = new HostSession(hostTransport, Content.Default, RobotCatalog.SwiftId, _loadout, StageSpec.PillarsId);
            _sessions.Add(host);
            host.Open(string.Empty, Port);
            _bootstrap.StartOnline(NetRequest.Join("127.0.0.1", Port), new PipeTransport { Target = hostTransport });
            string closed = null;
            _bootstrap.OnlineClosed += reason => closed = reason;

            Pump(null, host, 30);

            Assert.That(_bootstrap.Phase, Is.EqualTo(ArenaPhase.Match));
            Assert.That(_bootstrap.LocalRobotId, Is.EqualTo(NetSeats.GuestRobotId));
            Assert.That(_bootstrap.Game.Stage.Spec.Id, Is.EqualTo(StageSpec.PillarsId), "the host picks the stage");
            Assert.That(_bootstrap.Game.RobotSpecOf(NetSeats.HostRobotId).Id, Is.EqualTo(RobotCatalog.SwiftId));
            Assert.That(_bootstrap.Net.View.HasPose, Is.True);
            Assert.That(_bootstrap.Stage.Fits(_bootstrap.Game), Is.True);

            host.Dispose();
            LogAssert.Expect(LogType.Warning, new Regex(Regex.Escape(NetReasons.Left)));
            _bootstrap.Net.Update(InputFrame.None, Dt);

            Assert.That(closed, Is.EqualTo(NetReasons.Left));
            Assert.That(_bootstrap.Phase, Is.EqualTo(ArenaPhase.Loadout));
            Assert.That(_bootstrap.Net, Is.Null);
        }

        // 入った側を先に進めるのは、届いたものを読んでから同じフレームで部屋を立てた側が進むようにするため。
        private void Pump(GuestSession guest, HostSession host, int frames)
        {
            for (var i = 0; i < frames; i++)
            {
                guest?.Update(InputFrame.None, Dt);
                _bootstrap.Net?.Update(InputFrame.None, Dt);
                host?.Update(InputFrame.None, Dt);
            }
        }
    }
}
