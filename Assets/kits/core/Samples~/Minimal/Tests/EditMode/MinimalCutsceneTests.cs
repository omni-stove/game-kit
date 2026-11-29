using System;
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

        private Scene _scene;
        private IPauseState _pauseBefore;
        private MinimalOpening _opening;

        [SetUp]
        public void SetUp()
        {
            _scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            _pauseBefore = TimeScaleArbiter.Pause;
            TimeScaleArbiter.Pause = null;
        }

        [TearDown]
        public void TearDown()
        {
            _opening?.Dispose();
            _opening = null;
            TimeScaleArbiter.Pause = _pauseBefore;
            if (_scene.IsValid())
            {
                EditorSceneManager.CloseScene(_scene, true);
            }
        }

        [Test]
        public void TheSampleCutsceneLooksOverTheStageAndThenClosesInOnThePlayer()
        {
            var cutscene = Cutscene();

            Assert.That(cutscene.Id, Is.EqualTo("minimal.opening"));
            Assert.That(cutscene.Shots.Select(s => s.Id), Is.EqualTo(new[] { "overview", "sweep", "player" }));
            Assert.That(cutscene.Shots.Select(s => s.LookAtAnchorId), Is.EqualTo(new[] { "minimal.cutscene.center", "minimal.cutscene.center", "minimal.cutscene.player" }));
            Assert.That(cutscene.Shots.Select(s => s.Motion.Kind), Is.EqualTo(new[] { CameraShotMotionKind.Dolly, CameraShotMotionKind.Orbit, CameraShotMotionKind.Dolly }));
            Assert.That(cutscene.Shots.Select(s => s.Blend.Kind), Is.EqualTo(new[] { CameraBlendKind.Cut, CameraBlendKind.EaseInOut, CameraBlendKind.EaseInOut }));
            Assert.That(cutscene.TotalSeconds, Is.EqualTo(8.5f).Within(1e-4f));
            Assert.That(cutscene.Skippable, Is.True);
            Assert.That(cutscene.UnskippableSeconds, Is.EqualTo(0.5f));
            Assert.That(cutscene.LocksInput, Is.True);
            Assert.That(cutscene.StopsTime, Is.False, "the round has not started yet, so there is nothing to stop");
            Assert.That(
                cutscene.Subtitles.Select(s => s.TextKey),
                Is.EqualTo(new[] { "minimal.cutscene.overview", "minimal.cutscene.targets", "minimal.cutscene.player" }));
            Assert.That(cutscene.Subtitles.Select(s => s.AtSeconds), Is.EqualTo(new[] { 0f, 3f, 6f }));
        }

        [Test]
        public void EverySubtitleOfTheCutsceneHasTextInJapaneseAndEnglish()
        {
            var en = MinimalTestData.Table(GameLanguage.English);
            var ja = MinimalTestData.Table(GameLanguage.Japanese);

            foreach (var subtitle in Cutscene().Subtitles)
            {
                Assert.That(en.Contains(subtitle.TextKey), Is.True, subtitle.TextKey);
                Assert.That(ja.Contains(subtitle.TextKey), Is.True, subtitle.TextKey);
            }

            Assert.That(en.Get("minimal.cutscene.player"), Is.EqualTo("Ready?"));
            Assert.That(ja.Get("minimal.cutscene.player"), Is.EqualTo("準備はいい？"));
        }

        [Test]
        public void EveryAnchorTheCutsceneUsesHasAPosition()
        {
            var cutscene = Cutscene();
            var anchors = Anchors();

            Assert.That(MinimalCutsceneAnchors.IdsUsedBy(cutscene), Is.EqualTo(_anchorIds), "in the order the shots first use them");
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

            var bootstrap = Populate(Cutscene(), anchors);

            var root = bootstrap.Cutscene.gameObject;
            Assert.That(root.name, Is.EqualTo(MinimalSceneBuilder.CutsceneName));
            Assert.That(root.scene, Is.EqualTo(_scene));
            var placed = root.GetComponentsInChildren<CutsceneAnchor>();
            Assert.That(placed.Select(a => a.AnchorId), Is.EqualTo(_anchorIds));
            foreach (var anchor in placed)
            {
                Assert.That(anchor.transform.position, Is.EqualTo(MinimalStage.ToUnity(anchors.Find(anchor.AnchorId).Position)), anchor.AnchorId);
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

            var bootstrap = Populate(Cutscene(), MinimalCutsceneAnchors.Empty);

            Assert.That(bootstrap.Cutscene, Is.Not.Null, "the player is placed even without anchors");
            Assert.That(bootstrap.Cutscene.GetComponentsInChildren<CutsceneAnchor>(), Is.Empty);
        }

        [Test]
        public void TheRoundStartsOnlyAfterTheCutsceneEnds()
        {
            var cutscene = Cutscene();
            var bootstrap = Populate(cutscene, Anchors());
            var camera = bootstrap.Cutscene.TargetCamera;
            var cameraBefore = camera.transform.position;
            var game = new MinimalGame(MinimalSceneBuilder.LoadSpec(), MinimalSceneBuilder.LoadFactions());
            var starts = 0;
            _opening = new MinimalOpening(bootstrap.Cutscene, cutscene, reason =>
            {
                starts++;
                game.Start();
            });

            Assert.That(_opening.Begin(), Is.True);

            Assert.That(_opening.IsPlaying, Is.True);
            Assert.That(game.State, Is.EqualTo(GameModeState.Waiting));
            Assert.That(_opening.SubtitleKey, Is.EqualTo("minimal.cutscene.overview"), "the first subtitle shows as the cutscene starts");
            Assert.That(Vector3.Distance(camera.transform.position, new Vector3(0f, 16f, -20f)), Is.LessThan(1e-3f), "the first shot films from the high anchor");

            bootstrap.Cutscene.Tick(2.9f);
            Assert.That(_opening.SubtitleKey, Is.EqualTo("minimal.cutscene.overview"));
            bootstrap.Cutscene.Tick(0.2f);
            Assert.That(_opening.SubtitleKey, Is.EqualTo("minimal.cutscene.targets"));
            Assert.That(bootstrap.Cutscene.Playback.CurrentShotId, Is.EqualTo("sweep"));

            bootstrap.Cutscene.Tick(5.3f);
            Assert.That(bootstrap.Cutscene.Playback.CurrentShotId, Is.EqualTo("player"));
            Assert.That(_opening.SubtitleKey, Is.EqualTo("minimal.cutscene.player"));
            Assert.That(game.State, Is.EqualTo(GameModeState.Waiting), "the round waits for the last shot to end");
            Assert.That(starts, Is.Zero);

            bootstrap.Cutscene.Tick(0.2f);

            Assert.That(_opening.IsDone, Is.True);
            Assert.That(_opening.EndReason, Is.EqualTo(CutsceneEndReason.Completed));
            Assert.That(_opening.SubtitleKey, Is.Null, "the subtitle goes away with the cutscene");
            Assert.That(game.State, Is.EqualTo(GameModeState.Playing));
            Assert.That(starts, Is.EqualTo(1));
            Assert.That(bootstrap.Cutscene.IsPlaying, Is.False);
            Assert.That(camera.transform.position, Is.EqualTo(cameraBefore), "the camera is handed back where it was");
        }

        [Test]
        public void SkippingStartsTheRoundAtOnceButNotInTheFirstHalfSecond()
        {
            var cutscene = Cutscene();
            var bootstrap = Populate(cutscene, Anchors());
            var game = new MinimalGame(MinimalSceneBuilder.LoadSpec(), MinimalSceneBuilder.LoadFactions());
            _opening = new MinimalOpening(bootstrap.Cutscene, cutscene, reason => game.Start());
            _opening.Begin();

            Assert.That(_opening.CanSkip, Is.False);
            Assert.That(_opening.Skip(), Is.False, "a held button at the start does not skip it");
            Assert.That(game.State, Is.EqualTo(GameModeState.Waiting));

            bootstrap.Cutscene.Tick(0.6f);
            Assert.That(_opening.CanSkip, Is.True);
            Assert.That(_opening.Skip(), Is.True);

            Assert.That(_opening.EndReason, Is.EqualTo(CutsceneEndReason.Skipped));
            Assert.That(game.State, Is.EqualTo(GameModeState.Playing));
            Assert.That(_opening.Skip(), Is.False, "there is nothing left to skip");
        }

        [Test]
        public void ThePausedGameHoldsTheCutscene()
        {
            var cutscene = Cutscene();
            var bootstrap = Populate(cutscene, Anchors());
            var game = new MinimalGame(MinimalSceneBuilder.LoadSpec(), MinimalSceneBuilder.LoadFactions());
            _opening = new MinimalOpening(bootstrap.Cutscene, cutscene, reason => game.Start());
            _opening.Begin();
            var pause = new HeldPause { IsOpen = true };
            TimeScaleArbiter.Pause = pause;

            bootstrap.Cutscene.Tick(cutscene.TotalSeconds);

            Assert.That(_opening.IsPlaying, Is.True);
            Assert.That(bootstrap.Cutscene.Playback.ElapsedSeconds, Is.Zero);

            pause.IsOpen = false;
            bootstrap.Cutscene.Tick(cutscene.TotalSeconds);

            Assert.That(game.State, Is.EqualTo(GameModeState.Playing));
        }

        [Test]
        public void OnlyTheSubtitlesOfTheCutsceneAreTakenFromTheFeed()
        {
            var cutscene = Cutscene();
            var bootstrap = Populate(cutscene, Anchors());
            _opening = new MinimalOpening(bootstrap.Cutscene, cutscene, reason => { });
            _opening.Begin();

            SubtitleFeed.Raise("footstep", null, 0f);

            Assert.That(_opening.SubtitleKey, Is.EqualTo("minimal.cutscene.overview"), "another sound cue is not a cutscene subtitle");
        }

        [Test]
        public void WithoutACutsceneOrAPlayerTheRoundStartsAtOnce()
        {
            var bootstrap = Populate(null, null);
            var reasons = new System.Collections.Generic.List<CutsceneEndReason?>();

            _opening = new MinimalOpening(bootstrap.Cutscene, null, reason => reasons.Add(reason));
            Assert.That(_opening.Begin(), Is.False);
            Assert.That(_opening.IsDone, Is.True);

            var withoutPlayer = new MinimalOpening(null, Cutscene(), reason => reasons.Add(reason));
            Assert.That(withoutPlayer.Begin(), Is.False);

            Assert.That(reasons, Is.EqualTo(new CutsceneEndReason?[] { null, null }));
            Assert.Throws<InvalidOperationException>(() => _opening.Begin(), "the opening runs once");
            Assert.Throws<ArgumentNullException>(() => new MinimalOpening(null, null, null));
        }

        [Test]
        public void TheHudShowsTheSubtitleAndTheSkipKeyOnceItCanSkip()
        {
            var en = MinimalTestData.Table(GameLanguage.English);
            var ja = MinimalTestData.Table(GameLanguage.Japanese);
            var cutscene = Cutscene();
            var bootstrap = Populate(cutscene, Anchors());
            _opening = new MinimalOpening(bootstrap.Cutscene, cutscene, reason => { });

            Assert.That(MinimalHud.SubtitleLine(ja, _opening), Is.Empty, "nothing shows before the cutscene starts");
            _opening.Begin();

            Assert.That(MinimalHud.SubtitleLine(ja, _opening), Is.EqualTo("床の上に的が並んでいる。"));
            Assert.That(MinimalHud.SubtitleLine(en, _opening), Is.EqualTo("Targets stand across the floor."));
            Assert.That(MinimalHud.SkipLine(en, _opening.CanSkip, "Tab"), Is.Empty);
            Assert.That(MinimalHud.SkipLine(en, true, "Tab"), Is.EqualTo("Tab to skip"));
            Assert.That(MinimalHud.SkipLine(ja, true, "Tab"), Is.EqualTo("Tab で飛ばす"));
        }

        [Test]
        public void TheSampleSkipsWithTabOrTheNorthButton()
        {
            var key = "GameKit.Minimal.Tests.Skip." + Guid.NewGuid().ToString("N");
            var controls = MinimalControls.Load(MinimalTestData.Text(MinimalResources.InputActionsPath), key);
            try
            {
                var skip = controls.Skip;
                Assert.That(skip.bindings.Select(b => b.path), Is.EqualTo(new[] { "<Keyboard>/tab", "<Gamepad>/buttonNorth" }));
            }
            finally
            {
                controls.Dispose();
                PlayerPrefs.DeleteKey(key);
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

        [Test]
        public void ABrokenCutsceneJsonStartsTheRoundWithoutACutscene()
        {
            LogAssert.Expect(LogType.Error, new Regex("without a cutscene"));
            Assert.That(MinimalData.ReadCutscene("{ \"id\": \"x\" }", "broken"), Is.Null);

            LogAssert.Expect(LogType.Error, new Regex("without a cutscene"));
            Assert.That(MinimalData.ReadCutscene(null, null), Is.Null);
        }

        private static CutsceneSpec Cutscene()
        {
            var cutscene = MinimalData.ReadCutscene(MinimalTestData.Text(MinimalResources.CutscenePath), MinimalResources.CutscenePath);
            Assert.That(cutscene, Is.Not.Null, "the sample cutscene is read");
            return cutscene;
        }

        private static MinimalCutsceneAnchors Anchors()
        {
            return MinimalData.ReadCutsceneAnchors(MinimalTestData.Text(MinimalResources.CutsceneAnchorsPath), MinimalResources.CutsceneAnchorsPath);
        }

        private MinimalBootstrap Populate(CutsceneSpec cutscene, MinimalCutsceneAnchors anchors)
        {
            return MinimalSceneBuilder.PopulateScene(_scene, MinimalSceneBuilder.LoadSpec(), MinimalSceneBuilder.LoadFactions(), cutscene, anchors);
        }

        private sealed class HeldPause : IPauseState
        {
            public bool IsOpen { get; set; }
        }
    }
}
