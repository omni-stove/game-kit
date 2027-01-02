using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using GameKit.Core;
using GameKit.Runtime;
using NUnit.Framework;
using Shmup.Core;
using Shmup.Runtime;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using Vector2 = System.Numerics.Vector2;

namespace Shmup.Tests
{
    // Edit Mode では AddComponent で Awake が走らないので、Prepare に置き場・設定の頭・時計を渡して流れを Tick で進める。
    // 本物の設定を読み書きしないよう、設定の保存先はテスト用の頭にする。
    public sealed class BootstrapPlayTests
    {
        private const string _settingsPrefix = "Shmup.Tests.BootstrapPlay";

        // 1 フレームに 3 刻みほど進む長さ。
        private const float _frame = 0.05f;

        private const int _maxTicks = 4000;

        // 自機の真上から真下へ抜ける敵を 1 体だけ出し、残機 1 で当たって負けるまでを短くする。
        private const string _crossingStage = "{ \"spawns\": [ { \"at\": 0, \"enemyId\": \"drone\", \"path\": [[192, 300], [192, 0]] } ], "
            + "\"boss\": { \"at\": 1000, \"enemyId\": \"core\", \"path\": [[192, 520], [192, 340]] } }";

        // 自機の真上に、2 段階で体力 1 の道中の敵と、2 段階で体力 1 のボスを出す。撃ち続けると、道中の敵の段階替え・撃破・ボスの登場・
        // ボスの段階替え・撃破・勝ちまでが短く続く。
        private const string _shortEnemies = "{ \"enemies\": ["
            + "{ \"id\": \"drone\", \"radius\": 12, \"speed\": 40, \"score\": 100, \"phases\": ["
            + "{ \"health\": 1, \"patternId\": \"aimed\", \"rest\": 5 }, { \"health\": 1, \"patternId\": \"aimed\", \"rest\": 5 } ] },"
            + "{ \"id\": \"core\", \"radius\": 24, \"speed\": 80, \"score\": 5000, \"phases\": ["
            + "{ \"health\": 1, \"patternId\": \"opening\", \"seconds\": 20, \"rest\": 5 }, { \"health\": 1, \"patternId\": \"opening\", \"seconds\": 20, \"rest\": 5 } ] }"
            + "] }";

        private const string _shortStage = "{ \"spawns\": [ { \"at\": 0, \"enemyId\": \"drone\", \"path\": [[192, 300], [192, 260]] } ], "
            + "\"boss\": { \"at\": 0.5, \"enemyId\": \"core\", \"path\": [[192, 400], [192, 380]] } }";

        // 出来事ごとに鳴ったキーを読んだ後に鳴らし、次の出来事が何も鳴らさなかったときに前のキーを読み違えないようにする。
        private const string _sentinel = "shmup.tests.sentinel";

        private static readonly DateTime _recordedAt = new DateTime(2026, 12, 24, 9, 0, 0, DateTimeKind.Utc);

        private static readonly InputFrame _mashing = new InputFrame(new Vector2(1f, -1f), true, true, true);

        private static readonly InputFrame _shooting = new InputFrame(Vector2.Zero, false, true, false);

        private readonly List<Object> _made = new List<Object>();
        private readonly List<(string Event, string Key)> _heard = new List<(string Event, string Key)>();
        private Bootstrap _bootstrap;
        private KitHost _host;
        private MemoryStorage _storage;
        private float _timeScaleBefore;
        private IPauseState _pauseBefore;
        private VolumeSettings _volumeBefore;
        private AppliedControlSettingsOptions _controlOptionsBefore;
        private ControlSettings _controlsBefore;

        [SetUp]
        public void SetUp()
        {
            _timeScaleBefore = Time.timeScale;
            _pauseBefore = TimeScaleArbiter.Pause;
            _volumeBefore = AppliedVolumeSettings.Current;
            _controlOptionsBefore = AppliedControlSettings.Options;
            _controlsBefore = AppliedControlSettings.Current;

            _bootstrap = new GameObject("ShmupBootstrapPlayTest").AddComponent<Bootstrap>();
            _made.Add(_bootstrap.gameObject);

            // 置いてある KitHost を Bootstrap が使うので、機器とプロジェクトの Resources に頼らないよう先に置いて差し替える。
            _host = _bootstrap.gameObject.AddComponent<KitHost>();
            _host.HasTouchscreen = () => false;
            _host.ResourceReader = _ => null;
            var camera = new GameObject("ShmupBootstrapPlayTestCamera").AddComponent<Camera>();
            _made.Add(camera.gameObject);
            _bootstrap.Wire(camera);
            _storage = new MemoryStorage();
        }

        [TearDown]
        public void TearDown()
        {
            if (_bootstrap.PauseMenu != null)
            {
                _bootstrap.PauseMenu.Close();
            }

            TimeScaleArbiter.CancelAll("test");
            Release(_host);
            _heard.Clear();
            _bootstrap.Controls?.Dispose();
            if (_bootstrap.Field != null)
            {
                Object.DestroyImmediate(_bootstrap.Field.gameObject);
            }

            foreach (var made in _made)
            {
                if (made != null)
                {
                    Object.DestroyImmediate(made);
                }
            }

            _made.Clear();
            TimeScaleArbiter.Pause = _pauseBefore;
            Time.timeScale = _timeScaleBefore;
            AppliedVolumeSettings.Apply(_volumeBefore);
            AppliedControlSettings.Configure(_controlOptionsBefore);
            AppliedControlSettings.Apply(_controlsBefore);
        }

        [Test]
        public void PreparingGivesTheGameAPauseMenuAndFeedbackFromTheKitFiles()
        {
            Prepare();

            Assert.That(_bootstrap.IsReady, Is.True);
            Assert.That(_bootstrap.PauseMenu, Is.Not.Null);
            Assert.That(_bootstrap.PauseMenu.IsConfigured, Is.True);
            Assert.That(_bootstrap.PauseMenu.Keys.Prefix, Is.EqualTo(_settingsPrefix));
            Assert.That(_bootstrap.PauseMenu.Spec.KeepEnabled, Has.Member(InputActions.PausePath), "Pause closes what it opened");
            Assert.That(TimeScaleArbiter.Pause, Is.SameAs(_bootstrap.PauseMenu));
            Assert.That(_bootstrap.Feedback, Is.Not.Null);
            foreach (var key in FeedbackKeys.All)
            {
                Assert.That(_bootstrap.Feedback.Spec.Find(key), Is.Not.Null, key);
            }

            Assert.That(_bootstrap.Replays, Is.Not.Null);
            Assert.That(_bootstrap.Replays.MaxReplays, Is.EqualTo(_bootstrap.Content.Spec.MaxReplays));
        }

        [Test]
        public void PreparingHandsTheKitSoundsAndFeedbackToTheKitHost()
        {
            Prepare();

            Assert.That(_bootstrap.Host, Is.SameAs(_host), "a kit host placed on the bootstrap is used");
            Assert.That(_host.IsPrepared, Is.True);
            Assert.That(_host.Options.KeyPrefix, Is.EqualTo(_settingsPrefix));
            Assert.That(_host.Options.MapName, Is.EqualTo(InputActions.MapName));
            Assert.That(_host.PauseAction, Is.SameAs(_bootstrap.Controls.Pause));
            Assert.That(_host.Actions, Is.SameAs(_bootstrap.Controls.Actions));
            Assert.That(_bootstrap.PauseMenu, Is.SameAs(_host.PauseMenu));
            Assert.That(_bootstrap.Feedback, Is.SameAs(_host.Feedback));
            Assert.That(_bootstrap.Sounds, Is.SameAs(_host.Sounds));
            Assert.That(_bootstrap.Feedback.Sounds, Is.SameAs(_bootstrap.Sounds), "feedback plays its sound on the same player");
            foreach (var key in SoundKeys.All)
            {
                Assert.That(_bootstrap.Sounds.Spec.Find(key), Is.Not.Null, key);
            }
        }

        [Test]
        public void ABootstrapWithoutAKitHostAddsOne()
        {
            Object.DestroyImmediate(_host);
            _host = null;

            Prepare();
            _host = _bootstrap.Host;

            Assert.That(_host, Is.Not.Null);
            Assert.That(_host.gameObject, Is.SameAs(_bootstrap.gameObject));
            Assert.That(_host.IsPrepared, Is.True);
            Assert.That(_bootstrap.GetComponents<KitHost>(), Has.Length.EqualTo(1));
        }

        [Test]
        public void EachEventOfAShortRunPlaysItsSoundKey()
        {
            Set("_tuning", Text("many-lives", "{ \"lives\": 99 }"));
            Set("_enemies", Text("short-enemies", _shortEnemies));
            Set("_stage", Text("short-stage", _shortStage));
            Prepare();
            Listen();

            _bootstrap.Tick(_frame, new InputFrame(Vector2.Zero, false, true, true));
            for (var i = 0; i < _maxTicks && !_bootstrap.IsFinished; i++)
            {
                _bootstrap.Tick(_frame, _shooting);
            }

            Assert.That(_bootstrap.Game.Outcome, Is.EqualTo(Outcome.Won));
            Assert.That(_heard, Has.Some.Matches<(string Event, string Key)>(h => h.Event == "bombed"));
            Assert.That(_heard, Has.Some.Matches<(string Event, string Key)>(h => h.Event == "enemyPhaseChanged"), "the drone changes its phase");
            Assert.That(_heard, Has.Some.Matches<(string Event, string Key)>(h => h.Event == "bossPhaseChanged"));
            Assert.That(_heard, Has.Some.Matches<(string Event, string Key)>(h => h.Event == "bossAppeared"));
            Assert.That(_heard, Has.Some.Matches<(string Event, string Key)>(h => h.Event == "enemyKilled"));
            Assert.That(_heard, Has.Some.Matches<(string Event, string Key)>(h => h.Event == "won"));
            AssertEachEventPlayedItsKey();
        }

        [Test]
        public void AHitAndALossPlayTheirSoundKeys()
        {
            Set("_tuning", Text("one-life", "{ \"lives\": 1 }"));
            Set("_stage", Text("crossing", _crossingStage));
            Prepare();
            Listen();

            PlayToTheEnd();

            Assert.That(_heard, Has.Some.Matches<(string Event, string Key)>(h => h.Event == "playerHit"));
            Assert.That(_heard, Has.Some.Matches<(string Event, string Key)>(h => h.Event == "lost"));
            AssertEachEventPlayedItsKey();
        }

        [Test]
        public void TheMusicFollowsThePlayAndTheEnd()
        {
            Set("_tuning", Text("one-life", "{ \"lives\": 1 }"));
            Set("_stage", Text("crossing", _crossingStage));
            Prepare();

            Assert.That(_bootstrap.Music, Is.SameAs(_host.Music));
            Assert.That(_bootstrap.Music.Cue, Is.EqualTo(MusicCue.Match));

            PlayToTheEnd();

            Assert.That(_bootstrap.Music.Cue, Is.EqualTo(MusicCue.Defeat));

            _bootstrap.NewGame();

            Assert.That(_bootstrap.Music.Cue, Is.EqualTo(MusicCue.Match));
        }

        [Test]
        public void AWonRunPlaysTheVictoryMusic()
        {
            Set("_tuning", Text("many-lives", "{ \"lives\": 99 }"));
            Set("_enemies", Text("short-enemies", _shortEnemies));
            Set("_stage", Text("short-stage", _shortStage));
            Prepare();

            for (var i = 0; i < _maxTicks && !_bootstrap.IsFinished; i++)
            {
                _bootstrap.Tick(_frame, _shooting);
            }

            Assert.That(_bootstrap.Game.Outcome, Is.EqualTo(Outcome.Won));
            Assert.That(_bootstrap.Music.Cue, Is.EqualTo(MusicCue.Victory));
        }

        [Test]
        public void ASetMusicCatalogIsHandedToTheMusicPlayback()
        {
            var catalog = ScriptableObject.CreateInstance<MusicCatalog>();
            _made.Add(catalog);
            _bootstrap.MusicCatalog = catalog;

            Prepare();

            Assert.That(_bootstrap.Music.Catalog, Is.SameAs(catalog));
            Assert.That(_bootstrap.Music.TargetClip, Is.Null, "an empty catalog keeps the game silent");
        }

        [Test]
        public void ASetSoundCatalogIsHandedToTheSoundPlayer()
        {
            var catalog = ScriptableObject.CreateInstance<SoundCatalog>();
            _made.Add(catalog);
            _bootstrap.SoundCatalog = catalog;

            Prepare();

            Assert.That(_bootstrap.Sounds.Catalog, Is.SameAs(catalog));
        }

        [Test]
        public void WithNoClipsTheKitSoundsAreRefusedQuietly()
        {
            Prepare();
            _bootstrap.Sounds.Catalog = ScriptableObject.CreateInstance<SoundCatalog>();
            _made.Add(_bootstrap.Sounds.Catalog);

            foreach (var key in SoundKeys.All)
            {
                Assert.That(_bootstrap.Sounds.Play(key), Is.False, key);
                Assert.That(_bootstrap.Sounds.LastPlay.Outcome, Is.Not.EqualTo(SoundOutcome.UnknownKey), key + " is a known key, so no warning is logged");
            }

            Assert.That(_bootstrap.Tick(_frame, InputFrame.None), Is.GreaterThan(0), "the game goes on without sounds");
        }

        [Test]
        public void OnATouchScreenTheKitLayoutIsShown()
        {
            _host.HasTouchscreen = () => true;

            Prepare();

            Assert.That(_host.TouchControls, Is.Not.Null);
            var sticks = _host.TouchControls.GetComponentsInChildren<TouchStick>(true);
            var buttons = _host.TouchControls.GetComponentsInChildren<TouchButton>(true);
            Assert.That(sticks.Select(s => s.ControlId), Is.EqualTo(new[] { "move" }));
            Assert.That(buttons.Select(b => b.ControlId), Is.EqualTo(new[] { "shot", "focus", "bomb", "restart", "pause" }));
            Assert.That(sticks[0].Actions, Is.SameAs(_bootstrap.Controls.Actions));
        }

        [Test]
        public void WithoutATouchScreenNoTouchControlsAreShown()
        {
            Prepare();

            Assert.That(_host.TouchControls, Is.Null);
            Assert.That(_bootstrap.GetComponentsInChildren<OnScreenTouchControl>(true), Is.Empty);
        }

        [Test]
        public void SoundsAndTouchDoNotChangeTheRecordedRun()
        {
            Set("_tuning", Text("one-life", "{ \"lives\": 1 }"));
            Set("_stage", Text("crossing", _crossingStage));
            _host.HasTouchscreen = () => true;
            Prepare();
            var saved = new List<string>();
            _bootstrap.ReplaySaved += saved.Add;
            var expected = new Game(_bootstrap.Content);

            Assert.That(GameHash.Content(_bootstrap.Content), Is.EqualTo(GameHash.Content(Bootstrap.LoadContent(_bootstrap.Files, new List<string>()))));
            PlayToTheEnd();

            var read = _bootstrap.Replays.Read(saved.Single(), Core.Replays.KitId, GameHash.Content(_bootstrap.Content), _bootstrap.Content.Spec.StepsPerSecond);
            Assert.That(read.IsFound, Is.True);
            for (var i = 0; i < read.Replay.StepCount; i++)
            {
                expected.Step(InputFrame.None);
            }

            Assert.That(GameHash.State(_bootstrap.Game), Is.EqualTo(GameHash.State(expected)), "the game steps the same with the sounds and touch controls");
            var result = Core.Replays.Play(_bootstrap.Content, read.Replay);
            Assert.That(result.Matches, Is.True);
            Assert.That(result.FinalStateHash, Is.EqualTo(GameHash.State(_bootstrap.Game)));
        }

        [Test]
        public void TheSettingsKeyPrefixIsTheKitName()
        {
            Assert.That(Bootstrap.SettingsKeyPrefix, Is.EqualTo("Shmup"));
        }

        [Test]
        public void PauseOpensAndClosesWithoutAnyUi()
        {
            Prepare();
            _bootstrap.Controls.Enable();

            Assert.That(_bootstrap.TogglePause(), Is.True);

            Assert.That(_bootstrap.IsPaused, Is.True);
            Assert.That(Time.timeScale, Is.EqualTo(PauseState.FrozenTimeScale));
            Assert.That(_bootstrap.Controls.Pause.enabled, Is.True, "Pause stays on to close the menu again");
            Assert.That(_bootstrap.Controls.Shot.enabled, Is.False);

            Assert.That(_bootstrap.TogglePause(), Is.True);

            Assert.That(_bootstrap.IsPaused, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(_timeScaleBefore));
            Assert.That(_bootstrap.Controls.Shot.enabled, Is.True);
        }

        [Test]
        public void NoStepIsTakenWhilePaused()
        {
            Prepare();
            Assert.That(_bootstrap.Tick(_frame, InputFrame.None), Is.GreaterThan(0));
            _bootstrap.TogglePause();
            var steps = _bootstrap.Game.Steps;
            var position = _bootstrap.Game.Player.Position;

            for (var i = 0; i < 10; i++)
            {
                Assert.That(_bootstrap.Tick(_frame, _mashing), Is.Zero);
            }

            Assert.That(_bootstrap.Game.Steps, Is.EqualTo(steps));
            Assert.That(_bootstrap.Game.Player.Position, Is.EqualTo(position));
            Assert.That(_bootstrap.Game.Player.Bombs, Is.EqualTo(_bootstrap.Content.Spec.Bombs));

            _bootstrap.TogglePause();

            Assert.That(_bootstrap.Tick(_frame, InputFrame.None), Is.GreaterThan(0));
            Assert.That(_bootstrap.Game.Steps, Is.GreaterThan(steps));
            Assert.That(_bootstrap.Game.Player.Bombs, Is.EqualTo(_bootstrap.Content.Spec.Bombs), "the bombs mashed while paused are not carried past it");
        }

        [Test]
        public void ThePauseOpenedByTheKitHostStopsTheGameAndDropsTheHeldPresses()
        {
            Prepare();

            // 刻みの進まないフレームの押下は、次に進む刻みまで預けられる。
            Assert.That(_bootstrap.Tick(0f, TestBomb()), Is.Zero);
            Assert.That(_host.TogglePause(), Is.True);
            var steps = _bootstrap.Game.Steps;

            Assert.That(_bootstrap.IsPaused, Is.True);
            Assert.That(_bootstrap.PauseMenu.IsOpen, Is.True);
            Assert.That(_bootstrap.Tick(_frame, TestBomb()), Is.Zero);
            Assert.That(_bootstrap.Game.Steps, Is.EqualTo(steps));

            Assert.That(_host.TogglePause(), Is.True);
            Assert.That(_bootstrap.IsPaused, Is.False);
            Assert.That(_bootstrap.Tick(_frame, InputFrame.None), Is.GreaterThan(0));

            Assert.That(_bootstrap.Game.Player.Bombs, Is.EqualTo(_bootstrap.Content.Spec.Bombs));
        }

        [Test]
        public void ABombPressedBeforePausingIsNotCarriedPastIt()
        {
            Prepare();

            // 刻みの進まないフレームの押下は、次に進む刻みまで預けられる。
            Assert.That(_bootstrap.Tick(0f, TestBomb()), Is.Zero);
            _bootstrap.TogglePause();
            _bootstrap.TogglePause();
            _bootstrap.Tick(_frame, InputFrame.None);

            Assert.That(_bootstrap.Game.Player.Bombs, Is.EqualTo(_bootstrap.Content.Spec.Bombs));
        }

        [Test]
        public void ANewGameClosesThePauseAndDropsTheHitStop()
        {
            Prepare();
            Assert.That(_bootstrap.Feedback.Play(FeedbackKeys.PlayerHit), Is.True);
            Assert.That(_bootstrap.Feedback.HitStopRemainingSeconds, Is.GreaterThan(0f), "the shipped hit of the player stops the time a little");
            _bootstrap.TogglePause();

            _bootstrap.NewGame();

            Assert.That(_bootstrap.IsPaused, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(_timeScaleBefore));
            Assert.That(_bootstrap.Feedback.HitStopRemainingSeconds, Is.Zero);
            Assert.That(_bootstrap.Feedback.ActivePulses, Is.Zero);
        }

        [Test]
        public void ControlsDoNotReachTheGameWhileReplaying()
        {
            Prepare();
            var content = _bootstrap.Content;
            var recorder = Core.Replays.NewRecorder(content, _recordedAt);
            var expected = new Game(content);
            for (var i = 0; i < 90; i++)
            {
                var input = i < 45
                    ? new InputFrame(new Vector2(-1f, 0f), false, true, false)
                    : new InputFrame(new Vector2(0f, 1f), true, true, i == 60);
                recorder.Record(input);
                expected.Step(input);
            }

            var id = _bootstrap.Replays.Save(Core.Replays.Finish(recorder, expected));
            ReplayResult? ended = null;
            _bootstrap.ReplayEnded += (_, result) => ended = result;

            Assert.That(_bootstrap.PlayReplay(id), Is.True);
            Assert.That(_bootstrap.IsReplaying, Is.True);
            Assert.That(_bootstrap.ReplayId, Is.EqualTo(id));
            for (var i = 0; i < _maxTicks && !_bootstrap.IsFinished; i++)
            {
                _bootstrap.Tick(_frame, _mashing);
            }

            Assert.That(_bootstrap.IsFinished, Is.True);
            Assert.That(_bootstrap.Tick(_frame, _mashing), Is.Zero, "the game is not handed to the player after the replay");
            Assert.That(_bootstrap.Game.Steps, Is.EqualTo(90));
            Assert.That(_bootstrap.Game.Player.Position, Is.EqualTo(expected.Player.Position));
            Assert.That(_bootstrap.Game.Player.Bombs, Is.EqualTo(expected.Player.Bombs));
            Assert.That(GameHash.State(_bootstrap.Game), Is.EqualTo(GameHash.State(expected)));
            Assert.That(ended.HasValue, Is.True);
            Assert.That(ended.Value.Matches, Is.True);
            Assert.That(_bootstrap.ReplayIds(), Is.EqualTo(new[] { id }), "a replay is not recorded again");
        }

        [Test]
        public void AReplayOfOtherTuningIsNotPlayed()
        {
            Prepare();
            var content = _bootstrap.Content;
            var other = new Content(new Spec(lives: content.Spec.Lives + 1), content.Patterns, content.Enemies, content.Stage);
            var recorder = Core.Replays.NewRecorder(other, _recordedAt);
            var game = new Game(other);
            recorder.Record(InputFrame.None);
            game.Step(InputFrame.None);
            var id = _bootstrap.Replays.Save(Core.Replays.Finish(recorder, game));

            Assert.That(_bootstrap.PlayReplay(id), Is.False);
            Assert.That(_bootstrap.PlayReplay("no-such-replay"), Is.False);

            Assert.That(_bootstrap.IsReplaying, Is.False);
            Assert.That(_bootstrap.Tick(_frame, InputFrame.None), Is.GreaterThan(0), "the game being played goes on");
        }

        [Test]
        public void AFinishedGameIsSavedAndKeptUpToTheTunedCount()
        {
            Set("_tuning", Text("one-life", "{ \"lives\": 1, \"maxReplays\": 1 }"));
            Set("_stage", Text("crossing", _crossingStage));
            Prepare();
            var saved = new List<string>();
            _bootstrap.ReplaySaved += saved.Add;

            PlayToTheEnd();
            _bootstrap.NewGame();
            PlayToTheEnd();

            Assert.That(saved, Has.Count.EqualTo(2));
            Assert.That(_bootstrap.ReplayIds(), Is.EqualTo(new[] { saved[1] }), "only the newest one is kept");
            var read = _bootstrap.Replays.Read(saved[1], Core.Replays.KitId, GameHash.Content(_bootstrap.Content), _bootstrap.Content.Spec.StepsPerSecond);
            Assert.That(read.IsFound, Is.True);
            Assert.That(read.Replay.StepCount, Is.EqualTo(_bootstrap.Game.Steps));
            var result = Core.Replays.Play(_bootstrap.Content, read.Replay);
            Assert.That(result.Matches, Is.True);
            Assert.That(result.Outcome, Is.EqualTo(Outcome.Lost));
        }

        private static InputFrame TestBomb()
        {
            return new InputFrame(Vector2.Zero, false, false, true);
        }

        // 撃つと敵を落としてボスまで長く待つので、何もせずに当たらせる。
        private void PlayToTheEnd()
        {
            for (var i = 0; i < _maxTicks && !_bootstrap.IsFinished; i++)
            {
                _bootstrap.Tick(_frame, InputFrame.None);
            }

            Assert.That(_bootstrap.Game.IsOver, Is.True);
        }

        // KitHost の片付けは OnDestroy からで、Edit Mode では走らず、直に呼ぶ口は core のテストにしか開いていないので、リフレクションで呼ぶ。
        private static void Release(KitHost host)
        {
            if (host == null)
            {
                return;
            }

            var release = typeof(KitHost).GetMethod("Release", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(release, Is.Not.Null, "KitHost.Release");
            release.Invoke(host, null);
        }

        private static string ExpectedKey(string gameEvent)
        {
            switch (gameEvent)
            {
                case "playerHit":
                    return SoundKeys.PlayerHit;
                case "bombed":
                    return SoundKeys.Bomb;
                case "bossAppeared":
                    return SoundKeys.BossAppeared;
                case "enemyKilled":
                    return SoundKeys.EnemyDown;
                case "enemyPhaseChanged":
                case "bossPhaseChanged":
                    return SoundKeys.PhaseChanged;
                case "won":
                    return SoundKeys.Won;
                case "lost":
                    return SoundKeys.Lost;
                default:
                    return _sentinel;
            }
        }

        // Bootstrap より後に購読するので、Bootstrap が出来事ごとに鳴らした直後のキーを読める。
        private void Listen()
        {
            var sounds = _bootstrap.Sounds;
            sounds.Use(new SoundSpec(sounds.Spec.MaxVoices, sounds.Spec.Sounds.Append(new SoundEntry(_sentinel)).ToArray()));
            sounds.Play(_sentinel);
            var game = _bootstrap.Game;
            game.PlayerHit += _ => Heard("playerHit");
            game.Bombed += _ => Heard("bombed");
            game.EnemyAppeared += enemy => Heard(enemy.IsBoss ? "bossAppeared" : "enemyAppeared");
            game.EnemyKilled += _ => Heard("enemyKilled");
            game.PhaseChanged += enemy => Heard(enemy.IsBoss ? "bossPhaseChanged" : "enemyPhaseChanged");
            game.Ended += outcome => Heard(outcome == Outcome.Won ? "won" : "lost");
        }

        private void Heard(string gameEvent)
        {
            var sounds = _bootstrap.Sounds;
            var play = sounds.LastPlay;
            Assert.That(play.Outcome, Is.Not.EqualTo(SoundOutcome.UnknownKey), gameEvent);
            _heard.Add((gameEvent, play.Key));
            sounds.Play(_sentinel);
        }

        private void AssertEachEventPlayedItsKey()
        {
            Assert.That(_heard, Is.Not.Empty);
            foreach (var (gameEvent, key) in _heard)
            {
                Assert.That(key, Is.EqualTo(ExpectedKey(gameEvent)), gameEvent);
            }
        }

        private void Prepare()
        {
            Assert.That(_bootstrap.Prepare(_storage, _settingsPrefix, () => _recordedAt), Is.True);
        }

        private TextAsset Text(string name, string text)
        {
            var asset = new TextAsset(text) { name = name };
            _made.Add(asset);
            return asset;
        }

        private void Set(string field, Object asset)
        {
            var serialized = new SerializedObject(_bootstrap);
            var property = serialized.FindProperty(field + "._asset");
            Assert.That(property, Is.Not.Null, field);
            property.objectReferenceValue = asset;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private sealed class MemoryStorage : ISaveStorage
        {
            private readonly Dictionary<string, string> _slots = new Dictionary<string, string>(StringComparer.Ordinal);

            public bool TryRead(string slot, out string text)
            {
                return _slots.TryGetValue(slot, out text);
            }

            public void Write(string slot, string text)
            {
                _slots[slot] = text;
            }

            public void Delete(string slot)
            {
                _slots.Remove(slot);
            }
        }
    }
}
