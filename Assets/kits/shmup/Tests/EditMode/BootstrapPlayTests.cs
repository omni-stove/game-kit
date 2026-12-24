using System;
using System.Collections.Generic;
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

        private static readonly DateTime _recordedAt = new DateTime(2026, 12, 24, 9, 0, 0, DateTimeKind.Utc);

        private static readonly InputFrame _mashing = new InputFrame(new Vector2(1f, -1f), true, true, true);

        private readonly List<Object> _made = new List<Object>();
        private Bootstrap _bootstrap;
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
