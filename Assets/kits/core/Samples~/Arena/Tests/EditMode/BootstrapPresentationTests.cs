using System.Collections.Generic;
using System.Reflection;
using GameKit.Core;
using GameKit.Runtime;
using GameKit.Samples.Arena.Core;
using GameKit.Samples.Arena.Core.Net;
using GameKit.Samples.Arena.Runtime;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Samples.Arena.Tests
{
    // Edit Mode では Awake も Update も走らないので、鳴らす部品は UsePresentation で渡し、試合は Advance で進める。
    // 当たりの出来事は Game の中からしか起きず狙って起こせないので、Bootstrap が Game から受ける手を直に呼ぶ。
    public sealed class BootstrapPresentationTests
    {
        private const float Dt = 1f / 60f;
        private const ushort Port = 7791;
        private const string SettingsPrefix = "GameKit.Tests.ArenaPresentation";

        private static readonly InputFrame _fireGun = new InputFrame(System.Numerics.Vector2.Zero, false, false, InputFrame.FireBit(0));

        private readonly List<Object> _made = new List<Object>();
        private readonly List<System.IDisposable> _disposables = new List<System.IDisposable>();
        private Bootstrap _bootstrap;
        private SoundPlayer _sounds;
        private FeedbackPlayer _feedback;
        private IPauseState _pauseBefore;
        private VolumeSettings _volumeBefore;
        private AppliedControlSettingsOptions _controlOptionsBefore;
        private ControlSettings _controlsBefore;
        private bool _ruleSet;

        [SetUp]
        public void SetUp()
        {
            ArenaSignals.ResetAll();
            _pauseBefore = TimeScaleArbiter.Pause;
            _volumeBefore = AppliedVolumeSettings.Current;
            _controlOptionsBefore = AppliedControlSettings.Options;
            _controlsBefore = AppliedControlSettings.Current;
            TimeScaleArbiter.Pause = null;

            _bootstrap = new GameObject("ArenaPresentationTest").AddComponent<Bootstrap>();
            _made.Add(_bootstrap.gameObject);
            var problems = new List<string>();

            _sounds = _bootstrap.gameObject.AddComponent<SoundPlayer>();
            _sounds.Use(_bootstrap.ReadSounds(problems));
            _sounds.Catalog = Catalog();
            _feedback = _bootstrap.gameObject.AddComponent<FeedbackPlayer>();
            _feedback.Use(_bootstrap.ReadFeedback(problems));
            Assert.That(problems, Is.Empty, "the sample sounds.json and feedback.json are read");

            _bootstrap.UsePresentation(_sounds, _feedback, null);
            _bootstrap.Opponent = IdleOpponent.Instance;
            _bootstrap.Open(Content.Default, new Career(Content.Default, ArenaTournament.Default, Holdings.Starter));
        }

        [TearDown]
        public void TearDown()
        {
            _bootstrap.CloseOnline();
            foreach (var disposable in _disposables)
            {
                disposable.Dispose();
            }

            _disposables.Clear();
            TimeScaleArbiter.CancelAll("test");
            if (_ruleSet)
            {
                TimeScaleArbiter.ApplyRules(SlowMotion.Off, _bootstrap.gameObject);
                _ruleSet = false;
            }

            if (_bootstrap.Stage != null)
            {
                Object.DestroyImmediate(_bootstrap.Stage.gameObject);
            }

            for (var i = _made.Count - 1; i >= 0; i--)
            {
                if (_made[i] != null)
                {
                    Object.DestroyImmediate(_made[i]);
                }
            }

            _made.Clear();
            TimeScaleArbiter.Pause = _pauseBefore;
            AppliedVolumeSettings.Apply(_volumeBefore);
            AppliedControlSettings.Configure(_controlOptionsBefore);
            AppliedControlSettings.Apply(_controlsBefore);
            ArenaSignals.ResetAll();
        }

        [Test]
        public void TheLocalRobotFiringPlaysTheFireKey()
        {
            _bootstrap.StartMatch();

            _bootstrap.Advance(_fireGun, Dt);

            Assert.That(_bootstrap.Game.ReleaseCountOf(_bootstrap.LocalRobotId), Is.EqualTo(1));
            Assert.That(_sounds.LastPlay.Key, Is.EqualTo(ArenaCues.Fire));
            Assert.That(_sounds.LastPlay.Played, Is.True, "the catalog has a clip with the id of the key");
        }

        [TestCase(DownHit.Taken, DuelSeats.FirstId, DuelSeats.SecondId, ArenaCues.Hit)]
        [TestCase(DownHit.Taken, DuelSeats.SecondId, DuelSeats.FirstId, ArenaCues.Hurt)]
        [TestCase(DownHit.KnockedDown, DuelSeats.FirstId, DuelSeats.SecondId, ArenaCues.KnockedDown)]
        [TestCase(DownHit.KnockedDown, DuelSeats.SecondId, DuelSeats.FirstId, ArenaCues.KnockedDown)]
        public void EachShotThatLandsPlaysItsKey(DownHit down, int ownerId, int targetId, string key)
        {
            _bootstrap.StartMatch();

            Land(ownerId, targetId, down);

            Assert.That(_sounds.LastPlay.Key, Is.EqualTo(key));
            Assert.That(_sounds.LastPlay.Played, Is.True);
        }

        [Test]
        public void AShotThatMissesPlaysNothing()
        {
            _bootstrap.StartMatch();

            Land(DuelSeats.SecondId, DuelSeats.FirstId, DownHit.Missed);

            Assert.That(_sounds.LastPlay.Key, Is.Null);
            Assert.That(_sounds.ActiveVoices, Is.Zero);
        }

        [Test]
        public void AShotStoppedByAWallPlaysTheBlockedKey()
        {
            _bootstrap.StartMatch();

            Handler("OnShotBlocked").Invoke(_bootstrap, new object[] { null });

            Assert.That(_sounds.LastPlay.Key, Is.EqualTo(ArenaCues.Blocked));
        }

        [TestCase(DuelSeats.SecondId, ArenaCues.Won)]
        [TestCase(DuelSeats.FirstId, ArenaCues.Lost)]
        public void TheEndOfARoundPlaysTheKeyOfTheLocalSide(int defeatedId, string key)
        {
            _bootstrap.StartMatch();

            Defeat(_bootstrap.Game, defeatedId);

            Assert.That(_sounds.LastPlay.Key, Is.EqualTo(key));
        }

        [Test]
        public void AKnockDownStopsTimeBrieflyInTheTournament()
        {
            AllowHitStop();
            _bootstrap.StartMatch();

            Land(DuelSeats.FirstId, DuelSeats.SecondId, DownHit.KnockedDown);

            Assert.That(_feedback.HitStopRemainingSeconds, Is.GreaterThan(0f), "feedback.json gives the knock down a light hit stop");
        }

        [Test]
        public void AHitWithoutAFeedbackRowAddsNoHitStop()
        {
            AllowHitStop();
            _bootstrap.StartMatch();

            Land(DuelSeats.FirstId, DuelSeats.SecondId, DownHit.Taken);

            Assert.That(_sounds.LastPlay.Key, Is.EqualTo(ArenaCues.Hit));
            Assert.That(_feedback.HitStopRemainingSeconds, Is.Zero);
        }

        [Test]
        public void TheTournamentDoesNotGoOnWhilePaused()
        {
            var pause = new FakePause();
            TimeScaleArbiter.Pause = pause;
            _bootstrap.StartMatch();
            var game = _bootstrap.Game;

            pause.IsOpen = true;
            _bootstrap.Advance(_fireGun, Dt);

            Assert.That(_bootstrap.IsPaused, Is.True);
            Assert.That(game.ElapsedSeconds, Is.Zero);
            Assert.That(game.ReleaseCountOf(_bootstrap.LocalRobotId), Is.Zero, "the robot does not fire while paused");
            Assert.That(_sounds.LastPlay.Key, Is.Null);

            pause.IsOpen = false;
            _bootstrap.Advance(_fireGun, Dt);

            Assert.That(game.ElapsedSeconds, Is.GreaterThan(0d));
            Assert.That(game.ReleaseCountOf(_bootstrap.LocalRobotId), Is.EqualTo(1));
        }

        [Test]
        public void TheOnlineMatchGoesOnWhilePaused()
        {
            var guest = HostWithGuest();
            var pause = new FakePause { IsOpen = true };
            TimeScaleArbiter.Pause = pause;
            var game = _bootstrap.Game;
            var before = game.ElapsedSeconds;

            Pump(guest, 10);

            Assert.That(_bootstrap.IsPaused, Is.True);
            Assert.That(_bootstrap.Phase, Is.EqualTo(ArenaPhase.Match));
            Assert.That(game.ElapsedSeconds, Is.GreaterThan(before), "the host keeps the match in step with the guest");
        }

        [Test]
        public void TheOnlineMatchHasNoHitStopAndTheTournamentGetsItBack()
        {
            AllowHitStop();
            HostWithGuest();

            Assert.That(_feedback.Spec.Find(ArenaCues.KnockedDown).HasHitStop, Is.False);
            Assert.That(_feedback.Spec.Find(ArenaCues.KnockedDown).HasRumble, Is.True, "the rumble stays");
            Land(NetSeats.HostRobotId, NetSeats.GuestRobotId, DownHit.KnockedDown);

            Assert.That(_sounds.LastPlay.Key, Is.EqualTo(ArenaCues.KnockedDown));
            Assert.That(_feedback.HitStopRemainingSeconds, Is.Zero);

            _bootstrap.ShowLoadout();

            Assert.That(_feedback.Spec.Find(ArenaCues.KnockedDown).HasHitStop, Is.True);
        }

        [Test]
        public void TheHostFiringInTheOnlineMatchPlaysTheFireKey()
        {
            var guest = HostWithGuest();

            Pump(guest, 1, _fireGun);

            Assert.That(_bootstrap.Game.ReleaseCountOf(NetSeats.HostRobotId), Is.EqualTo(1));
            Assert.That(_sounds.LastPlay.Key, Is.EqualTo(ArenaCues.Fire));
        }

        [Test]
        public void WinningTheOnlineMatchPlaysTheWonKey()
        {
            var guest = HostWithGuest();

            var loser = _bootstrap.Game.RobotOf(NetSeats.GuestRobotId).Health;
            loser.TakeDamage(loser.Max);
            Pump(guest, 3);

            Assert.That(_bootstrap.Phase, Is.EqualTo(ArenaPhase.Result));
            Assert.That(_sounds.LastPlay.Key, Is.EqualTo(ArenaCues.Won));
        }

        [Test]
        public void ThePauseKeepsTimeRunningOnlyInTheOnlineMatch()
        {
            var controls = Controls.Load(Resources.Load<TextAsset>(ResourcePaths.InputActionsPath).text);
            _disposables.Add(controls);
            var menu = _bootstrap.gameObject.AddComponent<SettingsMenuHost>();
            menu.Configure(new SettingsMenuHostOptions(SettingsPrefix, controls.Actions, new PlayerBindingsOptions(Controls.MapName)));
            var offline = menu.Spec.TimeMode;

            _bootstrap.UsePresentation(_sounds, _feedback, menu);

            Assert.That(menu.State.TimeMode, Is.EqualTo(offline));

            Assert.That(_bootstrap.StartOnline(NetRequest.Host(Port), new PipeTransport()), Is.True);

            Assert.That(menu.State.TimeMode, Is.EqualTo(PauseTimeMode.KeepRunning));

            _bootstrap.ShowLoadout();

            Assert.That(menu.State.TimeMode, Is.EqualTo(offline));
        }

        [Test]
        public void AdvancingRefusesTimeThatIsNotAFiniteNonNegativeNumber()
        {
            _bootstrap.StartMatch();

            Assert.Throws<System.ArgumentOutOfRangeException>(() => _bootstrap.Advance(InputFrame.None, -1f));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => _bootstrap.Advance(InputFrame.None, float.NaN));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => _bootstrap.Advance(InputFrame.None, float.PositiveInfinity));
            Assert.That(_bootstrap.Game.ElapsedSeconds, Is.Zero);
        }

        private static MethodInfo Handler(string name)
        {
            return typeof(Bootstrap).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic);
        }

        private void Land(int ownerId, int targetId, DownHit down)
        {
            var hit = new ShotHit(targetId, ownerId, 10, 0f, System.Numerics.Vector3.Zero);
            Handler("OnShotLanded").Invoke(_bootstrap, new object[] { hit, down });
        }

        private void AllowHitStop()
        {
            TimeScaleArbiter.ApplyRules(SlowMotion.On, _bootstrap.gameObject);
            _ruleSet = true;
        }

        private GuestSession HostWithGuest()
        {
            var hostTransport = new PipeTransport();
            Assert.That(_bootstrap.StartOnline(NetRequest.Host(Port), hostTransport), Is.True);
            var guest = new GuestSession(new PipeTransport { Target = hostTransport }, Content.Default, RobotCatalog.SwiftId, Holdings.Starter.Equipped);
            _disposables.Add(guest);
            guest.Join("127.0.0.1", Port);
            Pump(guest, 5);
            Assert.That(_bootstrap.Phase, Is.EqualTo(ArenaPhase.Match));
            return guest;
        }

        // 入った側を先に進めるのは、届いたものを読んでから同じフレームで部屋を立てた側が進むようにするため。
        private void Pump(GuestSession guest, int frames, InputFrame local = default)
        {
            for (var i = 0; i < frames; i++)
            {
                guest.Update(InputFrame.None, Dt);
                _bootstrap.Advance(local, Dt);
            }
        }

        private SoundCatalog Catalog()
        {
            var catalog = ScriptableObject.CreateInstance<SoundCatalog>();
            _made.Add(catalog);
            var clips = new List<LookEntry<AudioClip>>();
            foreach (var key in ArenaCues.All)
            {
                var clip = AudioClip.Create(key, 4410, 1, 44100, false);
                _made.Add(clip);
                clips.Add(new LookEntry<AudioClip>(key, clip));
            }

            catalog.Clips = clips;
            return catalog;
        }

        // 決着は Game の体力からしか決まらないので、負かす陣営の機体の体力を空にして 1 刻み進める。
        private static void Defeat(Game game, params int[] robotIds)
        {
            foreach (var robotId in robotIds)
            {
                var health = game.RobotOf(robotId).Health;
                health.TakeDamage(health.Max);
            }

            game.Step(new InputFrame[game.Robots.Count], 0.02f);
            Assert.That(game.State, Is.EqualTo(GameModeState.Ended));
        }

        private sealed class FakePause : IPauseState
        {
            public bool IsOpen { get; set; }
        }
    }
}
