using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using GameKit.Core;
using GameKit.Runtime;
using GameKit.Samples.Minimal.Editor;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GameKit.Samples.Minimal.Tests
{
    public sealed class MinimalCutsceneTests
    {
        private static readonly string[] _anchorIds =
        {
            "minimal.cutscene.high",
            "minimal.cutscene.center",
            "minimal.cutscene.side",
            "minimal.cutscene.near",
            "minimal.cutscene.player",
        };

        private static readonly MinimalStoryInput _press = new MinimalStoryInput(true, false, false, false, 0);
        private static readonly MinimalStoryInput _down = new MinimalStoryInput(false, false, false, false, 1);
        private static readonly MinimalStoryInput _up = new MinimalStoryInput(false, false, false, false, -1);
        private static readonly MinimalStoryInput _skipRead = new MinimalStoryInput(false, false, true, false, 0);
        private static readonly MinimalStoryInput _skipAll = new MinimalStoryInput(false, false, false, true, 0);
        private static readonly MinimalStoryInput _auto = new MinimalStoryInput(false, true, false, false, 0);

        private Scene _scene;
        private IPauseState _pauseBefore;
        private MinimalBootstrap _bootstrap;
        private MinimalOpening _opening;

        [SetUp]
        public void SetUp()
        {
            _scene = MinimalTestScenes.NewAdditive();
            _pauseBefore = TimeScaleArbiter.Pause;
            TimeScaleArbiter.Pause = null;
        }

        [TearDown]
        public void TearDown()
        {
            _opening?.Dispose();
            _opening = null;
            if (_bootstrap != null && _bootstrap.StoryDirector != null)
            {
                _bootstrap.StoryDirector.Unbind();
            }

            _bootstrap = null;
            TimeScaleArbiter.Pause = _pauseBefore;
            if (_scene.IsValid())
            {
                EditorSceneManager.CloseScene(_scene, true);
            }
        }

        [Test]
        public void TheCutsceneListKeepsTheThreeShotsOfTheOpeningAndAddsTheLastCut()
        {
            var cutscenes = Cutscenes();

            Assert.That(cutscenes.Cutscenes.Select(c => c.Id), Is.EqualTo(new[] { "minimal.opening", "minimal.opening.go" }));
            var opening = cutscenes.Find("minimal.opening");
            Assert.That(opening.Shots.Select(s => s.Id), Is.EqualTo(new[] { "overview", "sweep", "player" }));
            Assert.That(opening.Shots.Select(s => s.LookAtAnchorId), Is.EqualTo(new[] { "minimal.cutscene.center", "minimal.cutscene.center", "minimal.cutscene.player" }));
            Assert.That(opening.Shots.Select(s => s.Motion.Kind), Is.EqualTo(new[] { CameraShotMotionKind.Dolly, CameraShotMotionKind.Orbit, CameraShotMotionKind.Dolly }));
            Assert.That(opening.Shots.Select(s => s.Blend.Kind), Is.EqualTo(new[] { CameraBlendKind.Cut, CameraBlendKind.EaseInOut, CameraBlendKind.EaseInOut }));
            Assert.That(opening.TotalSeconds, Is.EqualTo(8.5f).Within(1e-4f));
            Assert.That(opening.Skippable, Is.True);
            Assert.That(opening.UnskippableSeconds, Is.EqualTo(0.5f));
            Assert.That(opening.LocksInput, Is.True);
            Assert.That(opening.StopsTime, Is.False, "the round has not started yet, so there is nothing to stop");
            Assert.That(opening.Subtitles, Is.Empty, "the lines of the story say what the subtitles said");

            var go = cutscenes.Find("minimal.opening.go");
            Assert.That(go.Shots.Select(s => s.Id), Is.EqualTo(new[] { "go" }));
            Assert.That(go.TotalSeconds, Is.EqualTo(1.5f).Within(1e-4f));
            Assert.That(go.StopsTime, Is.False);
        }

        [Test]
        public void TheStoryCallsTheThreeShotsWithLinesBetweenAChoiceAndALastCut()
        {
            var script = Story(Cutscenes());
            var commands = script.Commands;

            Assert.That(script.Id, Is.EqualTo(MinimalOpening.ScriptId));
            Assert.That(
                commands.Select(c => c.Type),
                Is.EqualTo(new[] { "shot", "line", "shot", "line", "line", "shot", "line", "line", "choice", "jump", "line", "jump", "line", "cutscene" }));
            var shots = commands.Where(c => c.Type == StoryCutsceneCommands.ShotId).Select(c => (StoryShot)c.Data).ToArray();
            Assert.That(shots.Select(s => s.CutsceneId), Is.All.EqualTo("minimal.opening"));
            Assert.That(shots.Select(s => s.ShotId), Is.EqualTo(new[] { "overview", "sweep", "player" }));
            Assert.That(((StoryShot)commands[0].Data).SkipTo, Is.EqualTo("ask"), "the first command says where the event skip stops");

            var ask = script.IndexOf("ask");
            Assert.That(ask, Is.EqualTo(7));
            Assert.That(commands[ask + 1].Type, Is.EqualTo(StoryCommands.ChoiceId), "the event skip stops at the question just before the choice");

            var options = ((StoryChoice)commands[8].Data).Options;
            Assert.That(options.Select(o => o.LineKey), Is.EqualTo(new[] { MinimalTextKeys.StoryChoiceReady, MinimalTextKeys.StoryChoiceWait }));
            Assert.That(options.Select(o => o.Changes.Single().Flag), Is.EqualTo(new[] { "minimal.opening.ready", "minimal.opening.nervous" }));
            Assert.That(options.Select(o => o.Changes.Single().Operation), Is.All.EqualTo(StoryFlagRules.SetKey));
            Assert.That(((StoryJump)commands[9].Data).To, Is.EqualTo("ready"));
            Assert.That(((StoryCutscene)commands[13].Data).CutsceneId, Is.EqualTo("minimal.opening.go"));
            Assert.That(script.IndexOf("go"), Is.EqualTo(13));
        }

        [Test]
        public void EveryLineSpeakerAndOptionOfTheStoryHasTextInJapaneseAndEnglish()
        {
            var en = MinimalTestData.Table(GameLanguage.English);
            var ja = MinimalTestData.Table(GameLanguage.Japanese);
            var keys = new List<string>();
            foreach (var command in Story(Cutscenes()).Commands)
            {
                switch (command.Data)
                {
                    case StoryLine line:
                        keys.Add(line.LineKey);
                        keys.Add(line.SpeakerKey);
                        break;
                    case StoryChoice choice:
                        keys.AddRange(choice.Options.Select(o => o.LineKey));
                        break;
                }
            }

            Assert.That(keys.Distinct(), Is.SubsetOf(MinimalTextKeys.All), "the story only uses keys the sample names");
            foreach (var key in keys)
            {
                Assert.That(en.Contains(key), Is.True, key);
                Assert.That(ja.Contains(key), Is.True, key);
            }

            Assert.That(en.Get(MinimalTextKeys.StoryAsk), Is.EqualTo("Ready?"));
            Assert.That(ja.Get(MinimalTextKeys.StoryAsk), Is.EqualTo("準備はいい？"));
        }

        [Test]
        public void EveryAnchorTheCutscenesUseHasAPosition()
        {
            var anchors = Anchors();

            Assert.That(MinimalCutsceneAnchors.IdsUsedBy(Cutscenes()), Is.EqualTo(_anchorIds), "in the order the shots first use them, once each");
            foreach (var id in _anchorIds)
            {
                Assert.That(anchors.Find(id), Is.Not.Null, id);
            }

            Assert.That(anchors.Find("minimal.cutscene.player").Position, Is.EqualTo(new System.Numerics.Vector3(0f, 1.2f, -6f)));
        }

        [Test]
        public void TheSceneBuilderPlacesTheAnchorsByTheIdsOfTheJson()
        {
            var anchors = Anchors();

            var bootstrap = Populate(Cutscenes(), anchors);

            var root = bootstrap.Cutscene.gameObject;
            Assert.That(root.name, Is.EqualTo(MinimalSceneBuilder.CutsceneName));
            Assert.That(root.scene, Is.EqualTo(_scene));
            var placed = root.GetComponentsInChildren<CutsceneAnchor>();
            Assert.That(placed.Select(a => a.AnchorId), Is.EqualTo(_anchorIds));
            foreach (var anchor in placed)
            {
                Assert.That(anchor.transform.position, Is.EqualTo(anchors.Find(anchor.AnchorId).Position.ToUnity()), anchor.AnchorId);
            }

            var collected = CutsceneAnchor.CollectById();
            foreach (var id in _anchorIds)
            {
                Assert.That(collected.ContainsKey(id), Is.True, "the player finds '" + id + "' by its id");
            }
        }

        [Test]
        public void AnAnchorWithoutAPositionIsLeftOutWithAWarning()
        {
            foreach (var id in _anchorIds)
            {
                LogAssert.Expect(LogType.Warning, new Regex(Regex.Escape("'" + id + "'")));
            }

            var bootstrap = Populate(Cutscenes(), MinimalCutsceneAnchors.Empty);

            Assert.That(bootstrap.Cutscene, Is.Not.Null, "the player is placed even without anchors");
            Assert.That(bootstrap.Cutscene.GetComponentsInChildren<CutsceneAnchor>(), Is.Empty);
        }

        [Test]
        public void TheCameraMovesThroughTheThreeShotsWhileTheLinesGoOnAndTheRoundStartsAfterTheStory()
        {
            var game = Game();
            var starts = new List<bool>();
            var opening = Open(completed =>
            {
                starts.Add(completed);
                game.Start();
            });
            var player = _bootstrap.Cutscene;
            var camera = player.TargetCamera;
            var cameraBefore = camera.transform.position;
            var runner = opening.Runner;

            Assert.That(opening.Begin(), Is.True);

            Assert.That(opening.IsPlaying, Is.True);
            Assert.That(opening.LocksInput, Is.True);
            Assert.That(_bootstrap.HoldsCamera, Is.True, "the CameraRig does not write while a shot moves the camera");
            Assert.That(game.State, Is.EqualTo(GameModeState.Waiting));
            AssertLine(runner, 1, MinimalTextKeys.StoryOverview);
            Assert.That(runner.Line.SpeakerKey, Is.EqualTo(MinimalTextKeys.StorySpeakerGuide));
            Assert.That(player.Playback.CurrentShotId, Is.EqualTo("overview"), "the line shows while the shot is still moving");
            Assert.That(Vector3.Distance(camera.transform.position, new Vector3(0f, 16f, -20f)), Is.LessThan(1e-3f), "the first shot films from the high anchor");

            Next(opening);
            AssertLine(runner, 3, MinimalTextKeys.StoryTargets);
            Assert.That(player.Playback.CurrentShotId, Is.EqualTo("sweep"));

            Next(opening);
            AssertLine(runner, 4, MinimalTextKeys.StoryFriend);
            Assert.That(player.Playback.CurrentShotId, Is.EqualTo("sweep"), "two lines show over one shot");

            Next(opening);
            AssertLine(runner, 6, MinimalTextKeys.StoryPlayer);
            Assert.That(player.Playback.CurrentShotId, Is.EqualTo("player"));

            Next(opening);
            AssertLine(runner, 7, MinimalTextKeys.StoryAsk);

            Next(opening);
            Assert.That(opening.IsChoosing, Is.True);
            Assert.That(opening.Options.Select(o => o.LineKey), Is.EqualTo(new[] { MinimalTextKeys.StoryChoiceReady, MinimalTextKeys.StoryChoiceWait }));
            Assert.That(opening.Selected, Is.Zero);
            player.Tick(3f);
            Assert.That(player.IsPlaying, Is.False);
            Assert.That(player.IsHolding, Is.True, "the camera stays on the last shot while choosing");

            opening.Handle(_press);
            Assert.That(runner.Flags.Get("minimal.opening.ready"), Is.EqualTo(1));
            Assert.That(runner.Flags.Get("minimal.opening.nervous"), Is.Zero);
            AssertLine(runner, 12, MinimalTextKeys.StoryCheer);
            Assert.That(opening.IsChoosing, Is.False);

            Next(opening);
            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Suspended), "the last cut plays to its end before the story ends");
            Assert.That(runner.Index, Is.EqualTo(13));
            Assert.That(player.CurrentSpec.Id, Is.EqualTo("minimal.opening.go"));
            Assert.That(game.State, Is.EqualTo(GameModeState.Waiting));
            Assert.That(starts, Is.Empty);

            player.Tick(2f);

            Assert.That(opening.IsDone, Is.True);
            Assert.That(opening.Completed, Is.True);
            Assert.That(opening.LocksInput, Is.False);
            Assert.That(starts, Is.EqualTo(new[] { true }));
            Assert.That(game.State, Is.EqualTo(GameModeState.Playing));
            Assert.That(player.IsPlaying, Is.False);
            Assert.That(player.IsHolding, Is.False);
            Assert.That(camera.transform.position, Is.EqualTo(cameraBefore), "the camera is handed back where it was");
            Assert.That(opening.Director.IsBound, Is.False);
            Assert.That(opening.Window.Runner, Is.Null);
            Assert.That(_bootstrap.HoldsCamera, Is.False);
        }

        [Test]
        public void TheOtherOptionSetsItsOwnFlagAndTheLineAfterItJumpsElsewhere()
        {
            var opening = Open(completed => { });
            var runner = opening.Runner;
            opening.Begin();

            // カットの頭の飛ばせない秒数の間は、イベントスキップも断られる。
            Assert.That(opening.Director.SkipEvent(), Is.False);
            _bootstrap.Cutscene.Tick(0.6f);
            Assert.That(opening.Director.SkipEvent(), Is.True);
            Next(opening);
            Assert.That(opening.IsChoosing, Is.True);

            opening.Handle(_down);
            Assert.That(opening.Selected, Is.EqualTo(1));
            opening.Handle(_down);
            Assert.That(opening.Selected, Is.Zero, "the selection wraps around");
            opening.Handle(_up);
            Assert.That(opening.Selected, Is.EqualTo(1));

            opening.Handle(_press);

            Assert.That(runner.Flags.Get("minimal.opening.nervous"), Is.EqualTo(1));
            Assert.That(runner.Flags.Get("minimal.opening.ready"), Is.Zero);
            AssertLine(runner, 10, MinimalTextKeys.StoryCalm);

            Next(opening);
            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Suspended));
            Assert.That(runner.Index, Is.EqualTo(13), "the calm line jumps past the cheer to the last cut");
        }

        [Test]
        public void TheEventSkipStopsAtTheQuestionBeforeTheChoiceWithTheCameraOnTheLastShot()
        {
            var opening = Open(completed => { });
            var runner = opening.Runner;
            var player = _bootstrap.Cutscene;
            opening.Begin();
            Next(opening);
            Assert.That(player.Playback.CurrentShotId, Is.EqualTo("sweep"));
            player.Tick(0.6f);

            Assert.That(opening.Director.SkipEvent(), Is.True);

            AssertLine(runner, 7, MinimalTextKeys.StoryAsk);
            Assert.That(player.IsPlaying, Is.False);
            Assert.That(player.IsHolding, Is.True, "the camera is put at the end of the shot it skipped past");
            Assert.That(opening.IsPlaying, Is.True);
        }

        [Test]
        public void ReadSkipOnTheSecondPlayRunsToTheChoiceAndStopsThere()
        {
            var storage = new MemoryStorage();
            var first = Open(completed => { }, storage);
            first.Begin();
            while (first.Runner.State == StoryRunnerState.Line)
            {
                Next(first);
            }

            Assert.That(first.IsChoosing, Is.True);
            Assert.That(storage.Slots.ContainsKey(MinimalOpening.ReadLogSlot), Is.True, "the read lines are saved as they are read");
            first.Choose(0);
            Next(first);
            _bootstrap.Cutscene.Tick(2f);
            Assert.That(first.IsDone, Is.True);
            first.Dispose();

            // 起動し直したときと同じく、既読を覚えていない窓で始める。
            var window = _bootstrap.MessageWindow;
            window.Use(new MessageFlow());
            var cutscenes = Cutscenes();
            var runner = MinimalOpening.CreateRunner(Story(cutscenes), cutscenes);
            _opening = new MinimalOpening(runner, _bootstrap.StoryDirector, window, _bootstrap.Cutscene, cutscenes, storage, completed => { });

            Assert.That(_opening.Begin(), Is.True);
            Assert.That(window.ReadLog.IsRead(MinimalOpening.ScriptId, 7), Is.True, "the read lines come back from the save");
            Assert.That(window.ReadLog.IsRead(MinimalOpening.ScriptId, 10), Is.False, "the line of the other option was never read");

            _opening.Handle(_skipRead);
            Assert.That(window.Skip, Is.EqualTo(MessageSkipMode.ReadOnly));
            _opening.Director.Tick(0f);
            Assert.That(_bootstrap.Cutscene.IsPlaying, Is.False, "the camera skips the read shot too");

            // Edit Mode では MessageWindow の Update が走らないので、窓と同じく Flow が送りを決めたら runner を送る。
            for (var guard = 0; runner.State == StoryRunnerState.Line && guard < 20; guard++)
            {
                Assert.That(window.Flow.IsSkipping, Is.True, runner.Line.LineKey);
                if (window.Flow.Tick(1f))
                {
                    runner.Advance();
                }

                Assert.That(_bootstrap.Cutscene.IsPlaying, Is.False, "every read shot is fast-forwarded");
            }

            Assert.That(_opening.IsChoosing, Is.True, "the read skip runs to the choice");
            Assert.That(window.Skip, Is.EqualTo(MessageSkipMode.Off), "and stops there, so the choice is not made for the player");
        }

        [Test]
        public void SkipAllAndAutoAreToggledByTheirInputs()
        {
            var opening = Open(completed => { });
            opening.Begin();
            var window = opening.Window;

            opening.Handle(_auto);
            Assert.That(window.Auto, Is.True);
            opening.Handle(_auto);
            Assert.That(window.Auto, Is.False);

            opening.Handle(_skipAll);
            Assert.That(window.Skip, Is.EqualTo(MessageSkipMode.All));
            opening.Director.Tick(0f);
            Assert.That(_bootstrap.Cutscene.IsPlaying, Is.False, "skipping every line fast-forwards the unread shot as well");
            opening.Handle(_skipAll);
            Assert.That(window.Skip, Is.EqualTo(MessageSkipMode.Off));

            opening.Handle(_skipRead);
            Assert.That(window.Skip, Is.EqualTo(MessageSkipMode.Off), "the first line is unread, so the read skip stops at once");
        }

        [Test]
        public void ABrokenSavedReadLogStartsWithNothingReadAndIsWrittenAgain()
        {
            var storage = new MemoryStorage();
            storage.Slots[MinimalOpening.ReadLogSlot] = "{ broken";
            var opening = Open(completed => { }, storage);
            LogAssert.Expect(LogType.Warning, new Regex("broken"));

            opening.Begin();

            Assert.That(opening.Window.ReadLog.IsRead(MinimalOpening.ScriptId, 7), Is.False);
            var saved = StoryReadLog.FromJson(storage.Slots[MinimalOpening.ReadLogSlot]);
            Assert.That(saved.IsRead(MinimalOpening.ScriptId, 1), Is.True, "the first line is saved over the broken data");
        }

        [Test]
        public void ThePausedGameHoldsTheStoryCamera()
        {
            var opening = Open(completed => { });
            opening.Begin();
            var player = _bootstrap.Cutscene;
            var pause = new HeldPause { IsOpen = true };
            TimeScaleArbiter.Pause = pause;

            player.Tick(5f);

            Assert.That(player.IsPlaying, Is.True);
            Assert.That(player.Playback.ElapsedSeconds, Is.Zero);

            pause.IsOpen = false;
            player.Tick(5f);

            Assert.That(player.IsPlaying, Is.False);
            Assert.That(player.IsHolding, Is.True);
            Assert.That(opening.IsPlaying, Is.True, "the story waits for the next line to be read");
        }

        [Test]
        public void WithoutAStoryOrAPartTheRoundStartsAtOnce()
        {
            var bootstrap = Populate(Cutscenes(), Anchors());
            var starts = new List<bool>();

            _opening = new MinimalOpening(null, bootstrap.StoryDirector, bootstrap.MessageWindow, bootstrap.Cutscene, Cutscenes(), null, starts.Add);
            Assert.That(_opening.Begin(), Is.False);
            Assert.That(_opening.IsDone, Is.True);
            Assert.That(_opening.Completed, Is.False);
            Assert.That(_opening.LocksInput, Is.False);

            var cutscenes = Cutscenes();
            var withoutPlayer = new MinimalOpening(
                MinimalOpening.CreateRunner(Story(cutscenes), cutscenes), bootstrap.StoryDirector, bootstrap.MessageWindow, null, cutscenes, null, starts.Add);
            Assert.That(withoutPlayer.Begin(), Is.False);

            Assert.That(starts, Is.EqualTo(new[] { false, false }));
            Assert.Throws<InvalidOperationException>(() => _opening.Begin(), "the opening runs once");
            Assert.That(_opening.Choose(0), Is.EqualTo(StoryRefusal.Finished));
            Assert.Throws<ArgumentNullException>(() => new MinimalOpening(null, null, null, null, null, null, null));
        }

        [Test]
        public void ABrokenStoryOrCutsceneListStartsTheRoundWithoutTheStory()
        {
            var story = MinimalTestData.Text(MinimalResources.OpeningStoryPath);

            LogAssert.Expect(LogType.Error, new Regex("without the opening story"));
            Assert.That(MinimalData.ReadCutscenes("{ \"id\": \"x\" }", "broken"), Is.SameAs(CutsceneCatalog.Empty));

            LogAssert.Expect(LogType.Error, new Regex("without the opening story"));
            Assert.That(MinimalData.ReadCutscenes(null, null), Is.SameAs(CutsceneCatalog.Empty));

            LogAssert.Expect(LogType.Error, new Regex("without the opening story"));
            Assert.That(MinimalData.ReadOpeningStory(story, "no cutscenes", CutsceneCatalog.Empty), Is.Null, "the story calls cutscenes that are not in the list");

            LogAssert.Expect(LogType.Error, new Regex("has no script 'minimal.opening'"));
            Assert.That(MinimalData.ReadOpeningStory("{ \"scripts\": [] }", "empty", Cutscenes()), Is.Null);

            LogAssert.Expect(LogType.Error, new Regex("without the opening story"));
            Assert.That(MinimalData.ReadOpeningStory(null, null, Cutscenes()), Is.Null);

            Assert.Throws<ArgumentNullException>(() => MinimalData.ReadOpeningStory(story, "x", null));
        }

        [Test]
        public void TheSampleStoryDoesNotStopTimeEvenWhenItsJsonCannotBeRead()
        {
            var spec = MinimalData.ReadStoryCutscene(MinimalTestData.Text(MinimalResources.StoryCutscenePath), MinimalResources.StoryCutscenePath);

            Assert.That(spec.LocksInput, Is.True);
            Assert.That(spec.StopsTime, Is.False);
            Assert.That(spec.EventSkippable, Is.True);

            LogAssert.Expect(LogType.Error, new Regex("built-in defaults"));
            Assert.That(MinimalData.ReadStoryCutscene(null, null).StopsTime, Is.False);
        }

        [Test]
        public void TheHudShowsTheStoryControlsAndMarksTheSelectedOption()
        {
            var en = MinimalTestData.Table(GameLanguage.English);
            var ja = MinimalTestData.Table(GameLanguage.Japanese);
            var options = ((StoryChoice)Story(Cutscenes()).Commands[8].Data).Options;

            Assert.That(
                MinimalHud.StoryLines(en, false, MessageSkipMode.Off, "Space", "Q", "X", "Ctrl", "Tab"),
                Is.EqualTo("Space next · Q auto (off) · X skip read · Ctrl skip all · Tab skip scene"));
            Assert.That(
                MinimalHud.StoryLines(en, true, MessageSkipMode.ReadOnly, "Space", "Q", "X", "Ctrl", "Tab"),
                Is.EqualTo("Space next · Q auto (on) · X skip read · Ctrl skip all · Tab skip scene\nSkipping lines you have read"));
            Assert.That(
                MinimalHud.StoryLines(ja, false, MessageSkipMode.All, "Space", "Q", "X", "Ctrl", "Tab"),
                Is.EqualTo("Space 送る · Q オート (オフ) · X 既読スキップ · Ctrl 全部スキップ · Tab イベントスキップ\n台詞をすべて飛ばしている"));

            Assert.That(MinimalHud.ChoiceLines(en, options, 1), Is.EqualTo(new[] { "  Ready!", "> Give me a moment." }));
            Assert.That(MinimalHud.ChoiceLines(ja, options, 0), Is.EqualTo(new[] { "> いつでもいける！", "  ちょっと待って。" }));
            Assert.That(MinimalHud.ChoiceLines(en, Array.Empty<StoryOption>(), 0), Is.Empty);
        }

        [TestCase(0f, 1f, -1)]
        [TestCase(1f, 1f, 0)]
        [TestCase(0f, -1f, 1)]
        [TestCase(-1f, -1f, 0)]
        [TestCase(0f, 0.3f, 0)]
        [TestCase(1f, -1f, 1)]
        public void TheStickMovesTheSelectionOnlyAsItIsTilted(float previous, float current, int step)
        {
            Assert.That(MinimalOpening.SelectionStep(previous, current), Is.EqualTo(step));
        }

        [TestCase(MinimalControls.AdvanceAction, "<Keyboard>/space", "<Gamepad>/buttonSouth")]
        [TestCase(MinimalControls.AutoAdvanceAction, "<Keyboard>/q", "<Gamepad>/leftTrigger")]
        [TestCase(MinimalControls.SkipReadAction, "<Keyboard>/x", "<Gamepad>/rightShoulder")]
        [TestCase(MinimalControls.SkipAllAction, "<Keyboard>/leftCtrl", "<Gamepad>/rightTrigger")]
        [TestCase(MinimalControls.SkipEventAction, "<Keyboard>/tab", "<Gamepad>/buttonNorth")]
        public void TheStoryHasAKeyAndAPadButtonForEachInput(string name, string key, string pad)
        {
            var bindingsKey = "GameKit.Minimal.Tests.Story." + Guid.NewGuid().ToString("N");
            var controls = MinimalControls.Load(MinimalTestData.Text(MinimalResources.InputActionsPath), bindingsKey);
            try
            {
                var action = controls.Actions.FindAction(MinimalControls.MapName + "/" + name, true);
                Assert.That(action.bindings.Select(b => b.path), Is.EqualTo(new[] { key, pad }));
            }
            finally
            {
                controls.Dispose();
                PlayerPrefs.DeleteKey(bindingsKey);
                PlayerPrefs.Save();
            }
        }

        [Test]
        public void TheAnchorsJsonRefusesWhatItCannotPlace()
        {
            Assert.Throws<TuningJsonException>(() => MinimalCutsceneAnchorsJson.Parse("{}", "test"));
            Assert.Throws<TuningJsonException>(() => MinimalCutsceneAnchorsJson.Parse("{ \"anchors\": [ { \"id\": \"a\" } ] }", "test"));
            Assert.Throws<TuningJsonException>(() => MinimalCutsceneAnchorsJson.Parse(
                "{ \"anchors\": [ { \"id\": \"a\", \"position\": [0, 0, 0] }, { \"id\": \"a\", \"position\": [1, 0, 0] } ] }", "test"));
            Assert.Throws<TuningJsonException>(() => MinimalCutsceneAnchorsJson.Parse(
                "{ \"anchors\": [ { \"id\": \"a\", \"position\": [0, 0] } ] }", "test"));

            var anchors = MinimalCutsceneAnchorsJson.Parse("{ \"anchors\": [ { \"id\": \"a\", \"position\": [1, 2, 3] } ] }", "test");
            Assert.That(anchors.Find("a").Position, Is.EqualTo(new System.Numerics.Vector3(1f, 2f, 3f)));
            Assert.That(anchors.Find("b"), Is.Null);
        }

        private static CutsceneCatalog Cutscenes()
        {
            var cutscenes = MinimalData.ReadCutscenes(MinimalTestData.Text(MinimalResources.CutscenePath), MinimalResources.CutscenePath);
            Assert.That(cutscenes.Count, Is.GreaterThan(0), "the sample cutscenes are read");
            return cutscenes;
        }

        private static StoryScript Story(CutsceneCatalog cutscenes)
        {
            var script = MinimalData.ReadOpeningStory(MinimalTestData.Text(MinimalResources.OpeningStoryPath), MinimalResources.OpeningStoryPath, cutscenes);
            Assert.That(script, Is.Not.Null, "the sample story is read");
            return script;
        }

        private static MinimalCutsceneAnchors Anchors()
        {
            return MinimalData.ReadCutsceneAnchors(MinimalTestData.Text(MinimalResources.CutsceneAnchorsPath), MinimalResources.CutsceneAnchorsPath);
        }

        private static MinimalGame Game()
        {
            return new MinimalGame(MinimalSceneBuilder.LoadSpec(), MinimalSceneBuilder.LoadFactions());
        }

        // 文字送りの途中なら 1 回目で全文が出るので、次の命令へ進むまで押す。
        private static void Next(MinimalOpening opening)
        {
            var runner = opening.Runner;
            var index = runner.Index;
            for (var i = 0; i < 4 && runner.State == StoryRunnerState.Line && runner.Index == index; i++)
            {
                opening.Handle(_press);
            }

            Assert.That(runner.Index, Is.Not.EqualTo(index), "the line at " + index + " was sent on");
        }

        private static void AssertLine(StoryScriptRunner runner, int index, string lineKey)
        {
            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Line));
            Assert.That(runner.Index, Is.EqualTo(index));
            Assert.That(runner.Line.LineKey, Is.EqualTo(lineKey));
        }

        private MinimalOpening Open(Action<bool> startRound, ISaveStorage storage = null)
        {
            var cutscenes = Cutscenes();
            _bootstrap = Populate(cutscenes, Anchors());
            _bootstrap.StoryDirector.Use(MinimalData.ReadStoryCutscene(MinimalTestData.Text(MinimalResources.StoryCutscenePath), MinimalResources.StoryCutscenePath));
            var table = MinimalTestData.Table(GameLanguage.English);
            _bootstrap.MessageWindow.Use(new TextLookup(() => table));
            _opening = new MinimalOpening(
                MinimalOpening.CreateRunner(Story(cutscenes), cutscenes),
                _bootstrap.StoryDirector,
                _bootstrap.MessageWindow,
                _bootstrap.Cutscene,
                cutscenes,
                storage,
                startRound);
            return _opening;
        }

        private MinimalBootstrap Populate(CutsceneCatalog cutscenes, MinimalCutsceneAnchors anchors)
        {
            _bootstrap = MinimalSceneBuilder.PopulateScene(_scene, MinimalSceneBuilder.LoadSpec(), MinimalSceneBuilder.LoadFactions(), cutscenes, anchors);
            return _bootstrap;
        }

        private sealed class HeldPause : IPauseState
        {
            public bool IsOpen { get; set; }
        }
    }
}
