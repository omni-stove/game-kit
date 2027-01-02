using System;
using System.Collections.Generic;
using System.Linq;
using GameKit.Core;
using NUnit.Framework;
using Platformer.Core;
using Platformer.Runtime;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Platformer.Tests
{
    // 敵のいない 3 つの部屋 (a・b・g) を右へ抜けるとゴールするマップで、ゴーストとポーズを Bootstrap ごと確かめる。
    // 敵を置かないのは、敵に当たるかどうかで決まった入力の行き先が変わり、ゴーストの居場所を刻みで決められなくなるため。
    public sealed class BootstrapGhostTests
    {
        private const double _frameSeconds = 1.0 / 60.0;

        private const string Rooms = @"{
  ""tileSize"": 1,
  ""startRoom"": ""a"",
  ""start"": [2, 1],
  ""goal"": ""g"",
  ""rooms"": [
    {
      ""id"": ""a"",
      ""tiles"": [
        ""####################"",
        ""#..................."",
        ""#..................."",
        ""#..................."",
        ""#..................."",
        ""####################""
      ],
      ""exits"": [ { ""id"": ""east"", ""side"": ""Right"", ""start"": 1, ""length"": 4, ""to"": ""b"", ""toExit"": ""west"" } ],
      ""savePoints"": [ { ""id"": ""a-save"", ""at"": [6, 1] } ]
    },
    {
      ""id"": ""b"",
      ""tiles"": [
        ""####################"",
        ""...................."",
        ""...................."",
        ""...................."",
        ""...................."",
        ""####################""
      ],
      ""exits"": [
        { ""id"": ""west"", ""side"": ""Left"", ""start"": 1, ""length"": 4, ""to"": ""a"", ""toExit"": ""east"" },
        { ""id"": ""east"", ""side"": ""Right"", ""start"": 1, ""length"": 4, ""to"": ""g"", ""toExit"": ""west"" }
      ],
      ""savePoints"": [ { ""id"": ""b-save"", ""at"": [10, 1] } ]
    },
    {
      ""id"": ""g"",
      ""tiles"": [
        ""########"",
        "".......#"",
        "".......#"",
        "".......#"",
        "".......#"",
        ""########""
      ],
      ""exits"": [ { ""id"": ""west"", ""side"": ""Left"", ""start"": 1, ""length"": 4, ""to"": ""b"", ""toExit"": ""east"" } ]
    }
  ]
}";

        private static readonly InputFrame _right = new InputFrame(1f, false, false, false);

        private readonly List<Object> _made = new List<Object>();
        private Bootstrap _bootstrap;
        private SlotStorage _saves;
        private float _timeScale;

        [SetUp]
        public void SetUp()
        {
            _timeScale = Time.timeScale;
            _bootstrap = new GameObject("PlatformerGhostTest").AddComponent<Bootstrap>();
            _made.Add(_bootstrap.gameObject);
            _saves = new SlotStorage();
            _bootstrap.UseSaves(_saves);
            _bootstrap.UseSaveSlot("ghost-test");
            Set("_rooms", Text("ghost-rooms", Rooms));
            var camera = new GameObject("TestCamera").AddComponent<Camera>();
            _made.Add(camera.gameObject);
            _bootstrap.Wire(camera);
        }

        [TearDown]
        public void TearDown()
        {
            if (_bootstrap != null)
            {
                _bootstrap.ClosePause();
                BootstrapTests.ReleaseHost(_bootstrap.Host);
                if (_bootstrap.Stage != null)
                {
                    Object.DestroyImmediate(_bootstrap.Stage.gameObject);
                }

                if (_bootstrap.GhostView != null)
                {
                    Object.DestroyImmediate(_bootstrap.GhostView.gameObject);
                }

                _bootstrap.Controls?.Dispose();
            }

            foreach (var made in _made)
            {
                if (made != null)
                {
                    Object.DestroyImmediate(made);
                }
            }

            _made.Clear();
            Time.timeScale = _timeScale;
        }

        [Test]
        public void WithoutAKeptRunThereIsNoGhost()
        {
            Play();

            Assert.That(_bootstrap.Ghost, Is.Null);
            Assert.That(_bootstrap.GhostView, Is.Null);
            Assert.That(_bootstrap.BestRun.Best, Is.Null);
        }

        [Test]
        public void TheGhostIsHiddenWhileItIsInAnotherRoom()
        {
            KeepARunToTheGoal();
            Play();
            var ghost = _bootstrap.Ghost;
            Assert.That(ghost, Is.Not.Null);
            Assert.That(_bootstrap.GhostView.IsShown, Is.True, "both start in room a");

            var frames = 0;
            while (ghost.Game.Room.Id == "a")
            {
                Assert.That(_bootstrap.GhostView.IsShown, Is.True, "still in room a at frame " + frames);
                _bootstrap.Advance(InputFrame.None, _frameSeconds);
                Assert.That(++frames, Is.LessThan(1000), "the ghost did not leave room a");
            }

            Assert.That(ghost.Game.Room.Id, Is.EqualTo("b"));
            Assert.That(_bootstrap.Game.Room.Id, Is.EqualTo("a"));
            Assert.That(_bootstrap.GhostView.IsShown, Is.False);

            // 遊ぶ人が b に入れば、また見える。
            while (_bootstrap.Game.Room.Id == "a" && ghost.Game.Room.Id == "b")
            {
                _bootstrap.Advance(_right, _frameSeconds);
                Assert.That(++frames, Is.LessThan(2000), "the player did not reach room b");
            }

            if (ghost.Game.Room.Id == _bootstrap.Game.Room.Id)
            {
                Assert.That(_bootstrap.GhostView.IsShown, Is.True);
            }
        }

        [Test]
        public void TheGhostChangesNeitherThePlayersProgressNorTheirSaves()
        {
            KeepARunToTheGoal();
            Play();
            var writesBefore = _saves.Writes.Count;
            var reference = new SlotStorage();
            var alone = new Game(_bootstrap.Content, reference, _bootstrap.SaveSlot, null, 0);
            var clock = Clock(alone);

            for (var frame = 0; frame < 360; frame++)
            {
                var input = frame < 60 ? _right : InputFrame.None;
                _bootstrap.Advance(input, _frameSeconds);
                clock.Advance(input, input.Presses, _frameSeconds);
            }

            var ghost = _bootstrap.Ghost.Game;
            Assert.That(ghost.Outcome, Is.EqualTo(Outcome.Won), "the ghost ran to the goal");
            Assert.That(ghost.LastSave.SavePoint, Is.EqualTo("b-save"), "the ghost saved inside its own game");
            Assert.That(_bootstrap.Game.Outcome, Is.EqualTo(Outcome.None));
            Assert.That(_bootstrap.Game.LastSave.SavePoint, Is.EqualTo("a-save"));
            Assert.That(GameHash.Of(_bootstrap.Game), Is.EqualTo(GameHash.Of(alone)));
            Assert.That(_saves.Slots[_bootstrap.SaveSlot], Is.EqualTo(reference.Slots[_bootstrap.SaveSlot]));
            Assert.That(_saves.Writes.Skip(writesBefore), Is.EqualTo(new[] { _bootstrap.SaveSlot }), "only the player's save was written");
        }

        [Test]
        public void WhilePausedNeitherThePlayerNorTheGhostMoves()
        {
            KeepARunToTheGoal();
            Play();
            for (var frame = 0; frame < 10; frame++)
            {
                _bootstrap.Advance(_right, _frameSeconds);
            }

            var elapsed = _bootstrap.Game.ElapsedSeconds;
            var feet = _bootstrap.Game.Player.Body.Feet;
            var ghostStep = _bootstrap.Ghost.Step;
            var ghostFeet = _bootstrap.Ghost.Game.Player.Body.Feet;

            Assert.That(_bootstrap.OpenPause(), Is.True);
            Assert.That(_bootstrap.IsPaused, Is.True);
            Assert.That(Time.timeScale, Is.Zero);
            for (var frame = 0; frame < 30; frame++)
            {
                Assert.That(_bootstrap.Advance(_right, _frameSeconds), Is.Zero);
            }

            Assert.That(_bootstrap.Game.ElapsedSeconds, Is.EqualTo(elapsed));
            Assert.That(_bootstrap.Game.Player.Body.Feet, Is.EqualTo(feet));
            Assert.That(_bootstrap.Ghost.Step, Is.EqualTo(ghostStep));
            Assert.That(_bootstrap.Ghost.Game.Player.Body.Feet, Is.EqualTo(ghostFeet));

            Assert.That(_bootstrap.TogglePause(), Is.True);
            Assert.That(_bootstrap.IsPaused, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(_timeScale));
            for (var frame = 0; frame < 10; frame++)
            {
                _bootstrap.Advance(_right, _frameSeconds);
            }

            Assert.That(_bootstrap.Game.ElapsedSeconds, Is.GreaterThan(elapsed));
            Assert.That(_bootstrap.Ghost.Step, Is.GreaterThan(ghostStep));
        }

        [Test]
        public void APressHeldBackBeforeThePauseIsNotCarriedPastIt()
        {
            Play();
            _bootstrap.Advance(InputFrame.None, _frameSeconds);
            Assert.That(_bootstrap.Game.Player.Grounded, Is.True);

            // 刻みに満たない秒では、押した跳びは次の刻みへ預けられる。
            Assert.That(_bootstrap.Advance(new InputFrame(0f, true, true, false), _frameSeconds / 10), Is.Zero);
            Assert.That(_bootstrap.TogglePause(), Is.True);
            Assert.That(_bootstrap.TogglePause(), Is.True);
            Assert.That(_bootstrap.Advance(InputFrame.None, _frameSeconds), Is.EqualTo(1));

            Assert.That(_bootstrap.Game.Player.Grounded, Is.True, "the jump pressed before the pause did not happen after it");
            Assert.That(_bootstrap.Game.Player.Body.Velocity.Y, Is.LessThanOrEqualTo(0f));
        }

        [Test]
        public void ReachingTheGoalKeepsTheRunAndTheNextGameRacesIt()
        {
            Play();
            Assert.That(_bootstrap.Ghost, Is.Null);

            var frames = 0;
            while (_bootstrap.Game.Outcome == Outcome.None)
            {
                _bootstrap.Advance(_right, _frameSeconds);
                Assert.That(++frames, Is.LessThan(2000), "the player did not reach the goal");
            }

            Assert.That(_bootstrap.Game.Outcome, Is.EqualTo(Outcome.Won));
            Assert.That(_bootstrap.Sounds.LastPlay.Key, Is.EqualTo(SoundKeys.Won), "the won feedback row plays its sound");
            Assert.That(_bootstrap.Music.Cue, Is.EqualTo(MusicCue.Victory));
            var kept = _bootstrap.BestRun.Best;
            Assert.That(kept, Is.Not.Null);
            Assert.That(kept.StepCount, Is.EqualTo(_bootstrap.Recorder.StepCount));
            Assert.That(_saves.Slots.Keys, Has.Some.StartWith(_bootstrap.SaveSlot + BestRun.SlotSuffix));
            Assert.That(_bootstrap.OpenPause(), Is.False, "the pause opens only while playing");

            _bootstrap.Restart();

            Assert.That(_bootstrap.Ghost, Is.Not.Null);
            Assert.That(_bootstrap.Ghost.Replay, Is.SameAs(kept));
            Assert.That(_bootstrap.GhostView, Is.Not.Null);
            Assert.That(_bootstrap.GhostView.IsShown, Is.True);
            Assert.That(_bootstrap.Music.Cue, Is.EqualTo(MusicCue.Match));
        }

        [Test]
        public void APauseOpenedAroundTheBootstrapAfterTheGoalIsClosedAgain()
        {
            Play();
            var frames = 0;
            while (_bootstrap.Game.Outcome == Outcome.None)
            {
                _bootstrap.Advance(_right, _frameSeconds);
                Assert.That(++frames, Is.LessThan(2000), "the player did not reach the goal");
            }

            var timeScale = Time.timeScale;
            _bootstrap.Controls.Enable();

            // KitHost の Pause のボタンと仮の画面は、Bootstrap の OpenPause を通らずに直に開く。
            Assert.That(_bootstrap.Settings.Open(), Is.True);

            Assert.That(_bootstrap.IsPaused, Is.False, "the same button restarts after the goal");
            Assert.That(Time.timeScale, Is.EqualTo(timeScale));
            Assert.That(_bootstrap.Controls.Restart.enabled, Is.True, "the restart button still works");
        }

        [Test]
        public void APauseOpenedAroundTheBootstrapWhilePlayingStopsTheGameUntilItCloses()
        {
            Play();
            _bootstrap.Advance(_right, _frameSeconds);
            var elapsed = _bootstrap.Game.ElapsedSeconds;

            Assert.That(_bootstrap.Host.TogglePause(), Is.True);

            Assert.That(_bootstrap.IsPaused, Is.True);
            Assert.That(_bootstrap.Advance(_right, _frameSeconds), Is.Zero);
            Assert.That(_bootstrap.Game.ElapsedSeconds, Is.EqualTo(elapsed));
            Assert.That(_bootstrap.Host.TogglePause(), Is.True);
            Assert.That(_bootstrap.IsPaused, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(_timeScale));
        }

        [Test]
        public void ARestartWhilePausedLeavesNeitherThePauseNorAStoppedClock()
        {
            Play();
            Assert.That(_bootstrap.OpenPause(), Is.True);
            Assert.That(Time.timeScale, Is.Zero);

            _bootstrap.Restart();

            Assert.That(_bootstrap.IsPaused, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(_timeScale));
            Assert.That(_bootstrap.Advance(_right, _frameSeconds), Is.GreaterThan(0));
        }

        [Test]
        public void TheTuningCanTurnTheGhostOff()
        {
            Set("_tuning", Text("no-ghost", "{ \"ghost\": false }"));
            KeepARunToTheGoal();
            Play();

            Assert.That(_bootstrap.BestRun.Best, Is.Not.Null, "the run is still kept");
            Assert.That(_bootstrap.Ghost, Is.Null);
            Assert.That(_bootstrap.GhostView, Is.Null);
        }

        [Test]
        public void ARunForOtherRoomsIsNotRaced()
        {
            KeepARunToTheGoal();
            Set("_rooms", Text("other-rooms", Rooms.Replace("[6, 1]", "[7, 1]")));
            Play();

            Assert.That(_bootstrap.BestRun.Best, Is.Null);
            Assert.That(_bootstrap.Ghost, Is.Null);
        }

        // Awake の前に、Bootstrap が読むのと同じ JSON で 1 回ゴールまで走った記録を残す。
        private void KeepARunToTheGoal()
        {
            var problems = new List<string>();
            var content = _bootstrap.ReadContent(problems);
            Assert.That(problems, Is.Empty);
            var game = new Game(content, null, _bootstrap.SaveSlot, null, 0);
            var recorder = new RunRecorder(game, Bootstrap.ContentHashOf(_bootstrap.Files), 0, DateTime.UtcNow);
            for (var i = 0; i < 3000 && game.Outcome == Outcome.None; i++)
            {
                recorder.Record(_right);
                game.Step(_right);
            }

            Assert.That(game.Outcome, Is.EqualTo(Outcome.Won));
            var replay = recorder.Finish();
            Assert.That(new BestRun(_saves, _bootstrap.SaveSlot).Offer(replay), Is.True);
        }

        // Edit Mode では Awake と Start が走らないので、Play と同じ順に呼ぶ。
        private void Play()
        {
            Call("Awake");
            Call("Start");
            Assert.That(_bootstrap.IsReady, Is.True);
        }

        private void Call(string message)
        {
            typeof(Bootstrap)
                .GetMethod(message, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(_bootstrap, null);
        }

        private static FrameClock<InputFrame> Clock(Game game)
        {
            return new FrameClock<InputFrame>(
                game.Spec.StepsPerSecond,
                game.Spec.MaxStepsPerFrame,
                (input, presses) => input.WithPresses(presses),
                () => game.Outcome == Outcome.None,
                input => game.Step(input));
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

        private sealed class SlotStorage : ISaveStorage
        {
            public Dictionary<string, string> Slots { get; } = new Dictionary<string, string>(StringComparer.Ordinal);

            public List<string> Writes { get; } = new List<string>();

            public bool TryRead(string slot, out string text)
            {
                return Slots.TryGetValue(slot, out text);
            }

            public void Write(string slot, string text)
            {
                Slots[slot] = text;
                Writes.Add(slot);
            }

            public void Delete(string slot)
            {
                Slots.Remove(slot);
            }
        }
    }
}
