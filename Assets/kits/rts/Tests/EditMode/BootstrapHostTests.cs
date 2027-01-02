using System.Collections.Generic;
using System.Linq;
using GameKit.Core;
using GameKit.Navigation;
using GameKit.Runtime;
using NUnit.Framework;
using Rts.Core;
using Rts.Runtime;
using UnityEngine;
using FactionSpec = Rts.Core.FactionSpec;
using MapPoint = System.Numerics.Vector2;
using Object = UnityEngine.Object;

namespace Rts.Tests
{
    // KitHost をつないだ Bootstrap で、出来事ごとに鳴るキー・BGM の場面・ポーズの止め方を確かめる。
    // 鳴ったキーは、キーと同じ名前の長さ 1 秒のクリップを入れたカタログで、鳴っている音源のクリップの名前から読む。時刻は止めておき、音が鳴り終わらないようにする。
    // 本物の設定を書き換えないよう、テスト用の頭の文字列で保存する。
    public sealed class BootstrapHostTests
    {
        private const string Prefix = "Rts.Tests.BootstrapHost";
        private const KitHostParts Parts = KitHostParts.Sounds | KitHostParts.Feedback | KitHostParts.Music | KitHostParts.PauseMenu;

        private static readonly Vector2 _screen = new Vector2(800f, 600f);
        private static readonly Cell _bridge = new Cell(10, 2);

        private readonly List<AudioClip> _clips = new List<AudioClip>();

        private float _timeScaleBefore;
        private float _fixedDeltaTimeBefore;
        private IPauseState _pauseBefore;
        private VolumeSettings _volumeBefore;
        private AppliedControlSettingsOptions _controlOptionsBefore;
        private ControlSettings _controlsBefore;
        private double _now;
        private GameObject _object;
        private Camera _camera;
        private RenderTexture _target;
        private SoundCatalog _catalog;
        private Controls _controls;
        private Bootstrap _bootstrap;
        private KitHost _host;
        private VoiceControl _voice;

        [SetUp]
        public void SetUp()
        {
            _timeScaleBefore = Time.timeScale;
            _fixedDeltaTimeBefore = Time.fixedDeltaTime;
            _pauseBefore = TimeScaleArbiter.Pause;
            _volumeBefore = AppliedVolumeSettings.Current;
            _controlOptionsBefore = AppliedControlSettings.Options;
            _controlsBefore = AppliedControlSettings.Current;
            DeleteSaved();

            _catalog = ScriptableObject.CreateInstance<SoundCatalog>();
            var entries = new List<LookEntry<AudioClip>>();
            foreach (var key in SoundKeys.All)
            {
                var clip = AudioClip.Create(key, 44100, 1, 44100, false);
                _clips.Add(clip);
                entries.Add(new LookEntry<AudioClip>(key, clip));
            }

            _catalog.Clips = entries;
            _target = new RenderTexture((int)_screen.x, (int)_screen.y, 16);
            _camera = new GameObject("Camera").AddComponent<Camera>();
            _camera.targetTexture = _target;
            _controls = Controls.Load(ResourcePaths.KitData()[ResourcePaths.InputActionsFile].text);

            _object = new GameObject("Bootstrap");
            _bootstrap = _object.AddComponent<Bootstrap>();
            _bootstrap.Wire(_camera, sounds: _catalog);
            _host = _object.AddComponent<KitHost>();
            _host.HasTouchscreen = () => false;
            _host.ResourceReader = _ => null;
            _host.Prepare(new KitHostOptions(Prefix, _controls.Actions, Controls.MapName, parts: Parts));
            _host.Music.CatalogSource = () => null;
            _bootstrap.Use(_host);
            _now = 100.0;
            _host.Sounds.Clock = () => _now;
            _host.Sounds.Random = () => 0.0;
        }

        [TearDown]
        public void TearDown()
        {
            if (_voice != null)
            {
                _voice.End();
                SpeechFeed.ClearSubscribers();
            }

            if (_bootstrap.PauseScreen != null)
            {
                _bootstrap.PauseScreen.End();
            }

            if (_host.PauseMenu != null)
            {
                _host.PauseMenu.Close();
            }

            _bootstrap.End();
            Object.DestroyImmediate(_object);
            _controls.Dispose();
            _camera.targetTexture = null;
            Object.DestroyImmediate(_camera.gameObject);
            Object.DestroyImmediate(_target);
            Object.DestroyImmediate(_catalog);
            foreach (var clip in _clips)
            {
                Object.DestroyImmediate(clip);
            }

            _clips.Clear();
            DeleteSaved();

            // KitHost は OnDestroy で渡したポーズを外すが、EditMode では OnDestroy が呼ばれないので、ここで戻す。
            TimeScaleArbiter.Pause = _pauseBefore;
            Time.timeScale = _timeScaleBefore;
            Time.fixedDeltaTime = _fixedDeltaTimeBefore;
            AppliedVolumeSettings.Apply(_volumeBefore);
            AppliedControlSettings.Configure(_controlOptionsBefore);
            AppliedControlSettings.Apply(_controlsBefore);
        }

        [Test]
        public void TheKitSoundsAndFeedbackAreLoadedIntoTheHost()
        {
            Begin();

            Assert.That(_host.Sounds.Spec.Sounds.Select(s => s.Key), Is.EquivalentTo(SoundKeys.All));
            Assert.That(_host.Sounds.Catalog, Is.SameAs(_catalog));
            Assert.That(_host.Feedback.Spec.Feedbacks.Select(f => f.Key), Is.EquivalentTo(FeedbackKeys.All));
            Assert.That(_host.Feedback.Sounds, Is.SameAs(_host.Sounds));
            Assert.That(_host.PauseMenu.Keys.Prefix, Is.EqualTo(Prefix));
            Assert.That(_bootstrap.PauseScreen, Is.Not.Null);
            Assert.That(_bootstrap.PauseScreen.Presenter.Host, Is.SameAs(_host.PauseMenu));
        }

        [Test]
        public void TheHostOptionsKeepTheKitSettingsApartAndLeaveOutTheCoreScreenAndHitStop()
        {
            var options = Bootstrap.HostOptions(_controls.Actions);

            Assert.That(options.KeyPrefix, Is.EqualTo(Bootstrap.SettingsKeyPrefix).And.EqualTo("Rts"));
            Assert.That(options.MapName, Is.EqualTo(Controls.MapName));
            Assert.That(options.Uses(KitHostParts.PauseScreen), Is.False);
            Assert.That(options.Uses(KitHostParts.HitStop), Is.False);
            Assert.That(options.Uses(KitHostParts.Sounds | KitHostParts.Feedback | KitHostParts.Music | KitHostParts.PauseMenu), Is.True);
            Assert.That(options.Uses(KitHostParts.TouchControls | KitHostParts.SpeechDucking), Is.True);
        }

        [Test]
        public void SelectingAUnitPlaysSelect()
        {
            Begin();

            Click(UnitOf(TestMatches.BlueWorkerA).Position);

            Assert.That(Heard(), Is.EqualTo(new[] { SoundKeys.Select }));
        }

        [Test]
        public void AnOrderPlaysCommand()
        {
            Begin();
            _bootstrap.Selection.SelectUnits(new[] { TestMatches.BlueSoldier }, false);

            RightClick(new MapPoint(7.5f, 1.5f));

            Assert.That(Heard(), Is.EqualTo(new[] { SoundKeys.Command }));
        }

        [Test]
        public void TrainingPlaysCommandAndARefusalPlaysRefused()
        {
            Begin();
            _bootstrap.Selection.SelectBuilding(TestMatches.BlueBaseId);

            Assert.That(_bootstrap.Produce(UnitSpec.WorkerId), Is.EqualTo(EconomyRefusal.None));
            Assert.That(Heard(), Is.EqualTo(new[] { SoundKeys.Command }));

            Quiet();
            Assert.That(_bootstrap.Produce(UnitSpec.SoldierId), Is.EqualTo(EconomyRefusal.CannotProduce));
            Assert.That(Heard(), Is.EqualTo(new[] { SoundKeys.Refused }));
        }

        [Test]
        public void OnlyADestructionThePlayerCouldSeePlaysUnitDestroyed()
        {
            Begin();
            var game = _bootstrap.Game;

            // 赤の作業員は霧の中にいる。
            game.Damage(TestMatches.RedWorker, UnitOf(TestMatches.RedWorker).Health);
            StepOnce();
            Assert.That(Heard(), Does.Not.Contain(SoundKeys.UnitDestroyed));

            Quiet();
            game.Damage(TestMatches.RedSoldier, UnitOf(TestMatches.RedSoldier).Health);
            StepOnce();
            Assert.That(Heard().Count(key => key == SoundKeys.UnitDestroyed), Is.EqualTo(1));
        }

        [Test]
        public void WinningPlaysWonThroughTheFeedbackAndCuesVictory()
        {
            Begin();
            Assert.That(_host.Music.Cue, Is.EqualTo(MusicCue.Match));

            DestroyBuilding(TestMatches.RedBaseId);
            StepOnce();

            Assert.That(_bootstrap.Game.WinnerId, Is.EqualTo(FactionSpec.BlueId));
            var heard = Heard();
            Assert.That(heard.Count(key => key == SoundKeys.Won), Is.EqualTo(1));
            Assert.That(heard, Does.Not.Contain(SoundKeys.BuildingDestroyed).And.Not.Contain(SoundKeys.Lost), "the red base was in the fog");
            Assert.That(_host.Music.Cue, Is.EqualTo(MusicCue.Victory));
        }

        [Test]
        public void LosingTheBasePlaysBuildingDestroyedAndLostAndCuesDefeat()
        {
            Begin();

            DestroyBuilding(TestMatches.BlueBaseId);
            StepOnce();

            Assert.That(_bootstrap.Game.WinnerId, Is.EqualTo(FactionSpec.RedId));
            Assert.That(Heard(), Does.Contain(SoundKeys.BuildingDestroyed).And.Contain(SoundKeys.Lost).And.Not.Contain(SoundKeys.Won));
            Assert.That(_host.Music.Cue, Is.EqualTo(MusicCue.Defeat));

            _bootstrap.NewGame();

            Assert.That(_host.Music.Cue, Is.EqualTo(MusicCue.Match));
        }

        [Test]
        public void AShotIsHeardOnlyWhenWhatThePlayerSeesIsOnScreen()
        {
            Begin();
            var inSight = new Shot(0, TestMatches.BlueSoldier, TestMatches.RedSoldier, 1);
            var inFog = new Shot(0, TestMatches.RedWorker, TestMatches.RedBaseId, 1);

            Assert.That(_bootstrap.HearsShot(inSight), Is.True);
            Assert.That(_bootstrap.HearsShot(inFog), Is.False);

            _camera.transform.position = new Vector3(1000f, 10f, 1000f);

            Assert.That(_bootstrap.HearsShot(inSight), Is.False, "the shot is off the screen");
        }

        [Test]
        public void AFightPlaysShotAtMostOncePerStep()
        {
            Begin();
            _bootstrap.Game.Issue(new Command(FactionSpec.BlueId, new[] { TestMatches.BlueSoldier }, BattleOrders.Attack(TestMatches.RedSoldier)));
            var shotSteps = 0;
            _bootstrap.Stepped += match => shotSteps += match.Battle.Shots.Count > 0 ? 1 : 0;

            for (var i = 0; i < 100 && shotSteps == 0; i++)
            {
                Quiet();
                StepOnce();
            }

            Assert.That(shotSteps, Is.EqualTo(1));
            Assert.That(Heard().Count(key => key == SoundKeys.Shot), Is.EqualTo(1));
        }

        // 大人数の戦闘で撃つ音を続けて頼んでも、間引きと行の上限で重なる数が抑えられる。
        [Test]
        public void ManyShotsInARowAreThinnedAndCapped()
        {
            Begin();
            var entry = _host.Sounds.Spec.Find(SoundKeys.Shot);
            var played = 0;

            for (var i = 0; i < 100; i++)
            {
                _now += 0.01;
                played += _host.Sounds.Play(SoundKeys.Shot) ? 1 : 0;
            }

            Assert.That(played, Is.LessThan(100 / 2), "most requests are too soon after the last");
            Assert.That(Heard().Count(key => key == SoundKeys.Shot), Is.LessThanOrEqualTo(entry.MaxVoices));
        }

        [Test]
        public void WithoutClipsNothingIsPlayedAndNothingIsWarned()
        {
            var empty = ScriptableObject.CreateInstance<SoundCatalog>();
            var warnings = new List<string>();
            void Collect(string message, string stackTrace, LogType type)
            {
                if (type == LogType.Warning)
                {
                    warnings.Add(message);
                }
            }

            _host.Sounds.Catalog = empty;
            Application.logMessageReceived += Collect;
            try
            {
                Begin();
                _bootstrap.Selection.SelectUnits(new[] { TestMatches.BlueSoldier }, false);

                RightClick(new MapPoint(7.5f, 1.5f));
                DestroyBuilding(TestMatches.RedBaseId);
                StepOnce();

                Assert.That(Heard(), Is.Empty);
                Assert.That(_host.Sounds.LastPlay.Outcome, Is.EqualTo(SoundOutcome.NoClip));
                Assert.That(warnings, Has.None.StartsWith(SoundPlayer.LogTag).And.None.StartsWith(FeedbackPlayer.LogTag));
            }
            finally
            {
                Application.logMessageReceived -= Collect;
                Object.DestroyImmediate(empty);
            }
        }

        [Test]
        public void WhilePausedTheMatchDoesNotAdvanceAndTimeStops()
        {
            Begin();

            Assert.That(_bootstrap.OpenPause(), Is.True);
            Assert.That(_bootstrap.IsPaused, Is.True);
            Assert.That(Time.timeScale, Is.EqualTo(0f));

            _bootstrap.Tick(Idle(), 1f);
            Assert.That(_bootstrap.Game.Tick, Is.EqualTo(0));

            Assert.That(_bootstrap.ClosePause(), Is.True);
            Assert.That(Time.timeScale, Is.EqualTo(_timeScaleBefore));
            StepOnce();
            Assert.That(_bootstrap.Game.Tick, Is.EqualTo(1));
        }

        [Test]
        public void PressesWhilePausedAreNotCarriedPastTheClose()
        {
            Begin();
            var press = Idle();
            press.Pointer = new Vector2(790f, 590f);
            press.SelectPressed = true;
            press.SelectHeld = true;
            _bootstrap.Tick(press, 0f);

            _bootstrap.OpenPause();
            var release = Idle();
            release.Pointer = new Vector2(200f, 110f);
            release.SelectReleased = true;
            _bootstrap.Tick(release, 0f);
            var click = Idle();
            click.Pointer = ScreenOf(UnitOf(TestMatches.BlueWorkerA).Position);
            click.SelectPressed = true;
            click.SelectReleased = true;
            _bootstrap.Tick(click, 0f);
            var order = Idle();
            order.Stop = true;
            order.Build = true;
            _bootstrap.Tick(order, 0f);
            Assert.That(_bootstrap.Selection.IsEmpty, Is.True);

            _bootstrap.ClosePause();
            _bootstrap.Tick(release, 0f);

            Assert.That(_bootstrap.Selection.IsEmpty, Is.True, "the drag begun before the pause does not box select after it");
            Assert.That(_bootstrap.Mode, Is.EqualTo(PointerMode.Select));
            Assert.That(Heard(), Is.Empty);
        }

        [Test]
        public void EscapeCancelsThePlacementThenTheSelectionAndOnlyThenPauses()
        {
            Begin();
            _bootstrap.Selection.SelectUnits(new[] { TestMatches.BlueWorkerA }, false);
            Assert.That(_bootstrap.BeginPlacement(BuildingSpec.BarracksId), Is.True);
            var cancel = Idle();
            cancel.Cancel = true;

            _bootstrap.Tick(cancel, 0f);
            Assert.That(_bootstrap.Mode, Is.EqualTo(PointerMode.Select));
            Assert.That(_bootstrap.Selection.IsEmpty, Is.False);
            Assert.That(_bootstrap.IsPaused, Is.False);

            _bootstrap.Tick(cancel, 0f);
            Assert.That(_bootstrap.Selection.IsEmpty, Is.True);
            Assert.That(_bootstrap.IsPaused, Is.False);

            _bootstrap.Tick(cancel, 0f);
            Assert.That(_bootstrap.IsPaused, Is.True);
        }

        [Test]
        public void ANewGameClosesThePauseAndTimeRunsAgain()
        {
            Begin();
            _bootstrap.OpenPause();

            _bootstrap.NewGame();

            Assert.That(_bootstrap.IsPaused, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(_timeScaleBefore));
            StepOnce();
            Assert.That(_bootstrap.Game.Tick, Is.EqualTo(1));
        }

        [Test]
        public void TheGamepadStartIsThePauseActionTheHostToggles()
        {
            Assert.That(_host.PauseAction, Is.SameAs(_controls.Pause));
            Assert.That(_host.PauseMenu.Spec.KeepEnabled, Has.Member(Controls.MapName + "/" + Controls.PauseAction));
        }

        [Test]
        public void VoiceOrdersAreNotTakenWhilePaused()
        {
            Begin(new[] { new LandmarkSpec("north_bridge", _bridge, "きたのはし", new[] { "北の橋" }, "rts.landmark.north_bridge") });
            _voice = _object.AddComponent<VoiceControl>();
            var voice = Resources.Load<TextAsset>(KitDataPaths.PathIn(ResourcePaths.Folder, RtsVoiceJson.ResourceName));
            _voice.Begin(_bootstrap, VoiceControl.ReadSpec(voice, _bootstrap.Content), new GameLanguage("ja"));
            _bootstrap.OpenPause();

            Assert.That(_voice.Hear("ブラボー、北の橋へ行け"), Is.Null);

            _bootstrap.ClosePause();
            StepOnce();
            var order = UnitOf(TestMatches.BlueSoldier).CurrentOrder;
            Assert.That(order == null || order.KindId != BattleOrders.MoveId, Is.True, "the order heard while paused was dropped");

            Assert.That(_voice.Hear("ブラボー、北の橋へ行け").IsAccepted, Is.True);
        }

        private static void DeleteSaved()
        {
            var keys = new SettingsMenuKeys(Prefix);
            PlayerPrefs.DeleteKey(keys.Volume);
            PlayerPrefs.DeleteKey(keys.Controls);
            PlayerPrefs.DeleteKey(keys.Bindings);
            PlayerPrefs.Save();
        }

        private void Begin(LandmarkSpec[] landmarks = null)
        {
            _bootstrap.Begin(TestMatches.NewContent(landmarks));
            Quiet();
        }

        // 鳴っている音を止め、間引きの間を空ける。続けて確かめる出来事の音だけを数えるため。
        private void Quiet()
        {
            _host.Sounds.StopAll();
            _now += 10.0;
        }

        private List<string> Heard()
        {
            var keys = new List<string>();
            foreach (var source in _host.Sounds.GetComponentsInChildren<AudioSource>(true))
            {
                if (source.gameObject.name == SoundPlayer.VoiceObjectName && source.clip != null)
                {
                    keys.Add(source.clip.name);
                }
            }

            return keys;
        }

        private void DestroyBuilding(int id)
        {
            Assert.That(_bootstrap.Game.TryFindBuilding(id, out var building), Is.True, "building " + id);
            _bootstrap.Game.Damage(id, building.Spec.MaxHealth);
        }

        private FrameInput Idle()
        {
            return new FrameInput { ScreenSize = _screen, Pointer = new Vector2(400f, 300f) };
        }

        private Unit UnitOf(int id)
        {
            Assert.That(_bootstrap.Game.TryFindUnit(id, out var unit), Is.True, "unit " + id);
            return unit;
        }

        private Vector2 ScreenOf(MapPoint point)
        {
            var screen = _camera.WorldToScreenPoint(_bootstrap.Stage.Frame.ToWorld(point));
            return new Vector2(screen.x, screen.y);
        }

        private void Click(MapPoint point)
        {
            var input = Idle();
            input.Pointer = ScreenOf(point);
            input.SelectPressed = true;
            input.SelectReleased = true;
            _bootstrap.Tick(input, 0f);
        }

        private void RightClick(MapPoint point)
        {
            var input = Idle();
            input.Pointer = ScreenOf(point);
            input.CommandPressed = true;
            _bootstrap.Tick(input, 0f);
        }

        private void StepOnce()
        {
            _bootstrap.Tick(Idle(), _bootstrap.Game.TickSeconds);
        }
    }
}
