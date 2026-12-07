using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    // Edit Mode では Update が走らないので、CutscenePlayer.Tick と StoryCutsceneDirector.Tick を直接呼ぶ。
    public sealed class StoryCutsceneDirectorTests
    {
        private const float _tolerance = 1e-4f;
        private const string _scriptId = "scene";

        private static readonly Vector3 _cameraPosition = new Vector3(1f, 2f, 3f);
        private static readonly Quaternion _cameraRotation = Quaternion.Euler(10f, 20f, 0f);
        private const float _cameraFov = 50f;

        private static readonly Vector3 _anchorAPosition = new Vector3(5f, 0f, 0f);
        private static readonly Vector3 _anchorBPosition = new Vector3(0f, 3f, 10f);
        private static readonly Quaternion _anchorBRotation = Quaternion.Euler(0f, 90f, 0f);

        private readonly List<Object> _created = new List<Object>();

        private float _timeScaleBefore;
        private float _fixedDeltaTimeBefore;
        private Func<bool> _networkSessionBefore;
        private IPauseState _pauseBefore;
        private bool _dedicatedServerBefore;
        private Camera _camera;
        private CutscenePlayer _player;
        private MessageWindow _window;
        private StoryCutsceneDirector _director;
        private CutsceneCatalog _catalog;
        private StoryCommandSet _commands;

        [SetUp]
        public void SetUp()
        {
            _timeScaleBefore = Time.timeScale;
            _fixedDeltaTimeBefore = Time.fixedDeltaTime;
            _networkSessionBefore = TimeScaleArbiter.NetworkSessionSource;
            _pauseBefore = TimeScaleArbiter.Pause;
            _dedicatedServerBefore = TimeScaleArbiter.IsDedicatedServer;
            TimeScaleArbiter.ResetState();
            TimeScaleArbiter.NetworkSessionSource = null;
            TimeScaleArbiter.Pause = null;
            TimeScaleArbiter.IsDedicatedServer = false;
            TimeScaleArbiter.ApplyRules(SlowMotion.On, Create("StoryCutsceneRuleOwner"));

            var cameraObject = Create("StoryCutsceneCamera");
            cameraObject.transform.SetPositionAndRotation(_cameraPosition, _cameraRotation);
            _camera = cameraObject.AddComponent<Camera>();
            _camera.fieldOfView = _cameraFov;

            var anchorA = Create("anchor a");
            anchorA.transform.position = _anchorAPosition;
            CutsceneAnchor.Mark(anchorA, "a");

            var anchorB = Create("anchor b");
            anchorB.transform.SetPositionAndRotation(_anchorBPosition, _anchorBRotation);
            CutsceneAnchor.Mark(anchorB, "b");

            _player = Create("CutscenePlayer").AddComponent<CutscenePlayer>();
            _player.TargetCamera = _camera;
            _window = Create("MessageWindow").AddComponent<MessageWindow>();
            _director = Create("StoryCutsceneDirector").AddComponent<StoryCutsceneDirector>();
            _director.Use(new StoryCutsceneSpec());

            // カットの時間停止の理由は空にして、要求の一覧にストーリーの分だけが残るようにする。
            _catalog = new CutsceneCatalog(new[]
            {
                new CutsceneSpec(
                    "intro",
                    new[]
                    {
                        new CameraShot("first", "a", 1f, fov: 40f),
                        new CameraShot("second", "b", 2f, fov: 70f),
                    },
                    unskippableSeconds: 1f,
                    timeScaleReason: ""),
                new CutsceneSpec(
                    "locked",
                    new[] { new CameraShot("only", "a", 2f, fov: 40f) },
                    skippable: false,
                    timeScaleReason: ""),
                new CutsceneSpec(
                    "room",
                    new[]
                    {
                        new CameraShot("wide", "a", 2f, fov: 40f, blend: new CameraBlend(CameraBlendKind.Linear, 1f)),
                        new CameraShot("close", "b", 2f, fov: 70f, blend: new CameraBlend(CameraBlendKind.Linear, 1f)),
                    },
                    unskippableSeconds: 0f,
                    timeScaleReason: ""),
            });
            _commands = StoryCommandSet.Default;
            foreach (var type in StoryCutsceneCommands.Types(_catalog.Find))
            {
                _commands = _commands.With(type);
            }
        }

        [TearDown]
        public void TearDown()
        {
            _director.Unbind();
            foreach (var created in _created)
            {
                if (created != null)
                {
                    Object.DestroyImmediate(created);
                }
            }

            _created.Clear();
            TimeScaleArbiter.ResetState();
            TimeScaleArbiter.NetworkSessionSource = _networkSessionBefore;
            TimeScaleArbiter.Pause = _pauseBefore;
            TimeScaleArbiter.IsDedicatedServer = _dedicatedServerBefore;
            Time.timeScale = _timeScaleBefore;
            Time.fixedDeltaTime = _fixedDeltaTimeBefore;
        }

        [Test]
        public void ACutscenePlaysToTheEndBeforeTheScriptGoesOnAndHoldsItsLastPose()
        {
            var runner = Bind(Cutscene("intro"), Line("line.a"));
            runner.Start();

            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Suspended));
            Assert.That(_player.IsPlaying, Is.True);
            AssertCamera(_anchorAPosition, Quaternion.identity, 40f);

            _player.Tick(2f);
            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Suspended));

            _player.Tick(1f);
            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Line));
            Assert.That(runner.Index, Is.EqualTo(1));
            Assert.That(_player.IsPlaying, Is.False);
            Assert.That(_player.IsHolding, Is.True);
            AssertCamera(_anchorBPosition, _anchorBRotation, 70f);
            Assert.That(_window.ReadLog.IsRead(_scriptId, 0), Is.True);
        }

        [Test]
        public void LinesAndChoicesGoOnWhileAShotIsStillMoving()
        {
            var runner = Bind(
                Shot("room", "wide"),
                Line("line.a"),
                Line("line.b"),
                Choice("choice.go"),
                Line("line.c"));
            runner.Start();

            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Line));
            Assert.That(runner.Index, Is.EqualTo(1));
            Assert.That(_player.IsPlaying, Is.True);
            AssertCamera(_cameraPosition, _cameraRotation, _cameraFov);

            Assert.That(runner.Advance(), Is.EqualTo(StoryRefusal.None));
            _player.Tick(0.5f);
            AssertCamera(Vector3.Lerp(_cameraPosition, _anchorAPosition, 0.5f), Quaternion.Slerp(_cameraRotation, Quaternion.identity, 0.5f), 45f);
            Assert.That(_player.IsPlaying, Is.True);

            Assert.That(runner.Advance(), Is.EqualTo(StoryRefusal.None));
            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Choice));
            Assert.That(_player.IsPlaying, Is.True);

            _player.Tick(1.5f);
            Assert.That(_player.IsPlaying, Is.False);
            Assert.That(_player.IsHolding, Is.True);
            AssertCamera(_anchorAPosition, Quaternion.identity, 40f);
            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Choice));
            Assert.That(_window.ReadLog.IsRead(_scriptId, 0), Is.True);
        }

        [Test]
        public void AShotStillMovingIsPutAtItsEndWhenTheNextShotStarts()
        {
            var runner = Bind(Shot("room", "wide"), Line("line.a"), Shot("room", "close"), Line("line.b"));
            runner.Start();
            _player.Tick(0.5f);

            runner.Advance();

            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Line));
            Assert.That(runner.Index, Is.EqualTo(3));
            Assert.That(_player.IsPlaying, Is.True);
            Assert.That(_player.Playback.CurrentShotId, Is.EqualTo("close"));
            AssertCamera(_anchorAPosition, Quaternion.identity, 40f);

            _player.Tick(2f);
            AssertCamera(_anchorBPosition, _anchorBRotation, 70f);
        }

        [Test]
        public void SkippingEverythingFastForwardsEveryCameraCommand()
        {
            _window.Skip = MessageSkipMode.All;
            var runner = Bind(Cutscene("intro"), Shot("room", "wide"), Line("line.a"));
            runner.Start();

            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Line));
            Assert.That(runner.Index, Is.EqualTo(2));
            Assert.That(_player.IsPlaying, Is.False);
            Assert.That(_player.IsHolding, Is.True);
            AssertCamera(_anchorAPosition, Quaternion.identity, 40f);
            Assert.That(_window.ReadLog.IsRead(_scriptId, 0), Is.True);
            Assert.That(_window.ReadLog.IsRead(_scriptId, 1), Is.True);
            Assert.That(_window.Skip, Is.EqualTo(MessageSkipMode.All));
        }

        [Test]
        public void SkippingReadOnlyFastForwardsReadCutscenesAndStopsAtAnUnreadOne()
        {
            _window.ReadLog.MarkRead(_scriptId, 0);
            _window.Skip = MessageSkipMode.ReadOnly;
            var runner = Bind(Cutscene("intro"), Cutscene("room"), Line("line.a"));
            runner.Start();

            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Suspended));
            Assert.That(runner.Index, Is.EqualTo(1));
            Assert.That(_window.Skip, Is.EqualTo(MessageSkipMode.Off));
            Assert.That(_player.IsPlaying, Is.True);
            Assert.That(_player.CurrentSpec.Id, Is.EqualTo("room"));

            _director.Tick(0f);
            Assert.That(_player.IsPlaying, Is.True);

            _player.Tick(4f);
            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Line));
            Assert.That(_window.ReadLog.IsRead(_scriptId, 1), Is.True);
        }

        [Test]
        public void SwitchingToSkipWhileACutscenePlaysFastForwardsIt()
        {
            var runner = Bind(Cutscene("intro"), Line("line.a"));
            runner.Start();
            _player.Tick(0.5f);

            _window.Skip = MessageSkipMode.All;
            _director.Tick(0f);

            Assert.That(_player.IsPlaying, Is.False);
            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Line));
            AssertCamera(_anchorBPosition, _anchorBRotation, 70f);
        }

        [Test]
        public void SwitchingToReadOnlyOnAnUnreadCutsceneStopsSkippingAndPlaysOn()
        {
            var runner = Bind(Cutscene("intro"), Line("line.a"));
            runner.Start();
            _player.Tick(0.5f);

            _window.Skip = MessageSkipMode.ReadOnly;
            _director.Tick(0f);

            Assert.That(_window.Skip, Is.EqualTo(MessageSkipMode.Off));
            Assert.That(_player.IsPlaying, Is.True);
            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Suspended));
        }

        [Test]
        public void SwitchingToReadOnlyOnAReadCutsceneFastForwardsIt()
        {
            _window.ReadLog.MarkRead(_scriptId, 0);
            var runner = Bind(Cutscene("intro"), Line("line.a"));
            runner.Start();
            _player.Tick(0.5f);

            _window.Skip = MessageSkipMode.ReadOnly;
            _director.Tick(0f);

            Assert.That(_player.IsPlaying, Is.False);
            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Line));
            Assert.That(_window.Skip, Is.EqualTo(MessageSkipMode.ReadOnly));
        }

        [Test]
        public void SkippingAnEventStopsAtAChoiceWithItsSetsAppliedAndTheCameraAtTheLastShot()
        {
            var runner = Bind(
                Cutscene("intro"),
                Line("line.a"),
                new StoryCommand(StoryCommands.SetId, new StoryChanges(new[] { new StoryFlagChange("seen", StoryFlagRules.AddKey, 1) })),
                Shot("room", "wide"),
                Line("line.b"),
                Choice("choice.go"),
                Line("line.c"));
            var shown = new List<string>();
            runner.LineShown += line => shown.Add(line.LineKey);
            runner.Start();
            _player.Tick(1f);

            Assert.That(_director.SkipEvent(), Is.True);

            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Choice));
            Assert.That(runner.Index, Is.EqualTo(5));
            Assert.That(runner.Flags.Get("seen"), Is.EqualTo(1));
            Assert.That(shown, Is.Empty);
            Assert.That(_player.IsPlaying, Is.False);
            Assert.That(_player.IsHolding, Is.True);
            AssertCamera(_anchorAPosition, Quaternion.identity, 40f);

            Assert.That(_director.SkipEvent(), Is.False);
            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Choice));
        }

        [Test]
        public void SkippingAnEventGoesToTheSkipToOfTheLastCameraCommand()
        {
            var runner = Bind(
                Shot("room", "close", "after"),
                Line("line.a"),
                Cutscene("intro"),
                Line("line.b"),
                Line("line.c", "after"),
                Line("line.d"));
            runner.Start();

            Assert.That(_director.SkipEvent(), Is.True);

            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Line));
            Assert.That(runner.Index, Is.EqualTo(4));
            Assert.That(runner.Line.LineKey, Is.EqualTo("line.c"));
            Assert.That(_player.IsPlaying, Is.False);
            AssertCamera(_anchorBPosition, _anchorBRotation, 70f);
        }

        [Test]
        public void SkippingAnEventDoesNotSkipPastALabelOnASetBeforeACameraCommand()
        {
            var runner = Bind(
                Shot("room", "wide", "after"),
                Line("line.a"),
                new StoryCommand(StoryCommands.SetId, new StoryChanges(new[] { new StoryFlagChange("seen", StoryFlagRules.AddKey, 1) }), "after"),
                Shot("room", "close"),
                Line("line.b"),
                Choice("choice.go"));
            runner.Start();
            _player.Tick(2f);
            Assert.That(runner.Line.LineKey, Is.EqualTo("line.a"));

            Assert.That(_director.SkipEvent(), Is.True);

            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Line));
            Assert.That(runner.Index, Is.EqualTo(4));
            Assert.That(runner.Line.LineKey, Is.EqualTo("line.b"));
            Assert.That(_player.IsPlaying, Is.True);
            Assert.That(_player.Playback.CurrentShotId, Is.EqualTo("close"));
            Assert.That(runner.Flags.Get("seen"), Is.EqualTo(1));
        }

        [Test]
        public void SkippingAnEventKeepsSkippingWhenAJumpPassesTheLabel()
        {
            var runner = Bind(
                Shot("room", "wide", "after"),
                Line("line.a"),
                new StoryCommand(StoryCommands.JumpId, new StoryJump("later")),
                Line("line.x", "after"),
                Line("line.y"),
                Shot("room", "close", label: "later"),
                Line("line.b"),
                Choice("choice.go"));
            runner.Start();
            _player.Tick(2f);
            Assert.That(runner.Line.LineKey, Is.EqualTo("line.a"));

            Assert.That(_director.SkipEvent(), Is.True);

            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Choice));
            Assert.That(runner.Index, Is.EqualTo(7));
        }

        [Test]
        public void SkippingAnEventToACameraCommandPlaysIt()
        {
            var runner = Bind(
                Shot("room", "close", "after"),
                Line("line.a"),
                Cutscene("intro", label: "after"),
                Line("line.b"));
            runner.Start();

            Assert.That(_director.SkipEvent(), Is.True);

            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Suspended));
            Assert.That(runner.Index, Is.EqualTo(2));
            Assert.That(_player.IsPlaying, Is.True);
            Assert.That(_player.CurrentSpec.Id, Is.EqualTo("intro"));

            _player.Tick(3f);
            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Line));
            Assert.That(runner.Index, Is.EqualTo(3));
        }

        [Test]
        public void SkippingAnEventIsRefusedWhileTheCutsceneCannotBeSkipped()
        {
            var runner = Bind(Cutscene("intro"), Line("line.a"));
            runner.Start();
            _player.Tick(0.5f);

            Assert.That(_director.SkipEvent(), Is.False);
            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Suspended));
            Assert.That(_player.IsPlaying, Is.True);

            _director.Unbind();
            runner = Bind(Cutscene("locked"), Line("line.a"));
            runner.Start();
            _player.Tick(1.5f);

            Assert.That(_director.SkipEvent(), Is.False);
            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Suspended));
            Assert.That(_player.IsPlaying, Is.True);
        }

        [Test]
        public void SkippingAnEventIsRefusedWhenTheSpecSaysSo()
        {
            _director.Use(new StoryCutsceneSpec(eventSkippable: false));
            var runner = Bind(Shot("room", "wide"), Line("line.a"), Line("line.b"));
            runner.Start();

            Assert.That(_director.SkipEvent(), Is.False);
            Assert.That(runner.Index, Is.EqualTo(1));

            _director.Unbind();
            Assert.That(_director.SkipEvent(), Is.False);
        }

        [Test]
        public void ResumingInTheMiddleHoldsTheCameraAtTheShotBefore()
        {
            var runner = Run(Line("line.a"), Shot("room", "close"), Line("line.b"), Line("line.c"));
            runner.Start(3);

            Bind(runner);

            Assert.That(_player.IsPlaying, Is.False);
            Assert.That(_player.IsHolding, Is.True);
            AssertCamera(_anchorBPosition, _anchorBRotation, 70f);
            Assert.That(runner.Index, Is.EqualTo(3));
        }

        [Test]
        public void ResumingAfterACutsceneHoldsTheCameraAtItsLastShot()
        {
            var runner = Run(Cutscene("intro"), Line("line.a"));
            runner.Start(1);

            Bind(runner);

            Assert.That(_player.IsHolding, Is.True);
            AssertCamera(_anchorBPosition, _anchorBRotation, 70f);
        }

        [Test]
        public void ResumingBeforeAnyCameraCommandLeavesTheCameraAlone()
        {
            var runner = Run(Line("line.a"), Line("line.b"), Shot("room", "close"));
            runner.Start(1);

            Bind(runner);

            Assert.That(_player.IsHolding, Is.False);
            AssertCamera(_cameraPosition, _cameraRotation, _cameraFov);
        }

        [Test]
        public void ResumingAtACutscenePlaysIt()
        {
            var runner = Run(Line("line.a"), Cutscene("intro"), Line("line.b"));
            runner.Start(1);

            Bind(runner);

            Assert.That(_player.IsPlaying, Is.True);
            _player.Tick(3f);
            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Line));
            Assert.That(runner.Index, Is.EqualTo(2));
        }

        [Test]
        public void FinishingTheScriptGivesBackTheCameraTheTimeAndTheInput()
        {
            Assert.That(_director.LocksInput, Is.False);
            var runner = Bind(Shot("room", "wide"), Line("line.a"));

            Assert.That(_director.LocksInput, Is.True);
            Assert.That(_director.StopsTime, Is.True);
            Assert.That(StoryRequests().Select(r => r.Scale).ToArray(), Is.EqualTo(new[] { CutscenePlayer.DefaultTimeScale }));

            runner.Start();
            Assert.That(_player.IsPlaying, Is.True);

            runner.Advance();

            Assert.That(runner.IsFinished, Is.True);
            Assert.That(_player.IsPlaying, Is.False);
            Assert.That(_player.IsHolding, Is.False);
            AssertCamera(_cameraPosition, _cameraRotation, _cameraFov);
            Assert.That(StoryRequests(), Is.Empty);
            Assert.That(_director.LocksInput, Is.False);
            Assert.That(_director.StopsTime, Is.False);
            Assert.That(_director.IsBound, Is.True);
        }

        [Test]
        public void UnbindingGivesBackTheCameraTheTimeAndTheInput()
        {
            var runner = Bind(Cutscene("intro"), Line("line.a"));
            runner.Start();
            _player.Tick(1.5f);

            _director.Unbind();

            Assert.That(_director.IsBound, Is.False);
            Assert.That(_player.IsPlaying, Is.False);
            Assert.That(_player.IsHolding, Is.False);
            AssertCamera(_cameraPosition, _cameraRotation, _cameraFov);
            Assert.That(StoryRequests(), Is.Empty);
            Assert.That(_director.LocksInput, Is.False);

            // 外した後は、カットを終えても runner を進めない。
            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Suspended));
        }

        [Test]
        public void TheSpecDecidesTheInputLockAndTheTimeStop()
        {
            _director.Use(new StoryCutsceneSpec(locksInput: false, timeScaleReason: ""));
            var runner = Bind(Line("line.a"));

            Assert.That(_director.LocksInput, Is.False);
            Assert.That(_director.StopsTime, Is.False);
            Assert.That(TimeScaleArbiter.Requests, Is.Empty);

            _director.Use(new StoryCutsceneSpec());
            Assert.That(_director.LocksInput, Is.True);
            Assert.That(StoryRequests(), Has.Length.EqualTo(1));

            runner.Start();
            runner.Advance();
            Assert.That(StoryRequests(), Is.Empty);
        }

        [Test]
        public void ARefusedTimeStopLeavesTimeRunning()
        {
            TimeScaleArbiter.ApplyRules(SlowMotion.Off, _camera);
            LogAssert.Expect(LogType.Warning, new Regex(Regex.Escape(TimeScaleArbitration.LogTag) + " refused reason=story"));

            Bind(Line("line.a"));

            Assert.That(_director.StopsTime, Is.False);
            Assert.That(_director.LocksInput, Is.True);
            Assert.That(TimeScaleArbiter.Requests, Is.Empty);
        }

        [Test]
        public void TheTimeStopIsRenewedBeforeItRunsOut()
        {
            Bind(Line("line.a")).Start();

            // Edit Mode では TimeScaleArbiter の秒数が減らないので、取り下げておいて出し直されたかを見る。
            TimeScaleArbiter.Cancel(StoryCutsceneSpec.DefaultTimeScaleReason);
            _director.Tick(StoryCutsceneDirector.TimeScaleLeaseSeconds * 0.4f);
            Assert.That(StoryRequests(), Is.Empty);

            _director.Tick(StoryCutsceneDirector.TimeScaleLeaseSeconds * 0.2f);
            Assert.That(StoryRequests(), Has.Length.EqualTo(1));
            Assert.That(_director.StopsTime, Is.True);
        }

        [Test]
        public void ACutsceneMissingFromTheCatalogGoesOnWithoutTheCamera()
        {
            var runner = Run(Cutscene("intro"), Line("line.a"));
            LogAssert.Expect(LogType.Error, new Regex(Regex.Escape("[StoryCutscene] script=scene index=0 plays the cutscene 'intro' the catalog does not have")));
            _director.Bind(runner, _player, _window, CutsceneCatalog.Empty);

            runner.Start();

            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Line));
            Assert.That(_player.IsPlaying, Is.False);
            AssertCamera(_cameraPosition, _cameraRotation, _cameraFov);
        }

        [Test]
        public void TheTuningIsReadFromTheJsonAndFallsBackOnAnError()
        {
            _director.Tuning = new TextAsset("{\"locksInput\": false, \"timeScaleReason\": \"\", \"eventSkippable\": false}") { name = "story-cutscene" };

            Assert.That(_director.Spec.LocksInput, Is.False);
            Assert.That(_director.Spec.StopsTime, Is.False);
            Assert.That(_director.Spec.EventSkippable, Is.False);

            LogAssert.Expect(LogType.Error, new Regex(Regex.Escape("[StoryCutscene] ") + ".*using the built-in defaults"));
            _director.Tuning = new TextAsset("{\"unknown\": 1}") { name = "story-cutscene" };

            Assert.That(_director.Spec.LocksInput, Is.EqualTo(StoryCutsceneSpec.DefaultLocksInput));
            Assert.That(_director.Spec.TimeScaleReason, Is.EqualTo(StoryCutsceneSpec.DefaultTimeScaleReason));
            Assert.That(_director.Spec.EventSkippable, Is.EqualTo(StoryCutsceneSpec.DefaultEventSkippable));
            Assert.That(StoryCutsceneDirector.ReadSpec(null, "none"), Is.SameAs(StoryCutsceneSpec.Default));
        }

        [Test]
        public void BindRejectsMissingParts()
        {
            var runner = Run(Line("line.a"));

            Assert.Throws<ArgumentNullException>(() => _director.Bind(null, _player, _window, _catalog));
            Assert.Throws<ArgumentNullException>(() => _director.Bind(runner, null, _window, _catalog));
            Assert.Throws<ArgumentNullException>(() => _director.Bind(runner, _player, null, _catalog));
            Assert.Throws<ArgumentNullException>(() => _director.Bind(runner, _player, _window, null));
            Assert.That(_director.IsBound, Is.False);
            Assert.Throws<ArgumentNullException>(() => _director.Use(null));
            Assert.Throws<ArgumentOutOfRangeException>(() => _director.TimeScale = 0f);
        }

        private StoryScriptRunner Run(params StoryCommand[] commands)
        {
            return new StoryScriptRunner(new StoryScript(_scriptId, commands), new StoryFlags(), _commands);
        }

        private StoryScriptRunner Bind(params StoryCommand[] commands)
        {
            var runner = Run(commands);
            Bind(runner);
            return runner;
        }

        private void Bind(StoryScriptRunner runner)
        {
            _director.Bind(runner, _player, _window, _catalog);
        }

        private static StoryCommand Cutscene(string cutsceneId, string skipTo = null, string label = null)
        {
            return new StoryCommand(StoryCutsceneCommands.CutsceneId, new StoryCutscene(cutsceneId, skipTo), label);
        }

        private static StoryCommand Shot(string cutsceneId, string shotId, string skipTo = null, string label = null)
        {
            return new StoryCommand(StoryCutsceneCommands.ShotId, new StoryShot(cutsceneId, shotId, skipTo), label);
        }

        private static StoryCommand Line(string lineKey, string label = null)
        {
            return new StoryCommand(StoryCommands.LineId, new StoryLine(lineKey), label);
        }

        private static StoryCommand Choice(string lineKey)
        {
            return new StoryCommand(StoryCommands.ChoiceId, new StoryChoice(new[] { new StoryOption(lineKey) }));
        }

        private static TimeScaleRequest[] StoryRequests()
        {
            return TimeScaleArbiter.Requests.Where(r => r.Reason == StoryCutsceneSpec.DefaultTimeScaleReason).ToArray();
        }

        private GameObject Create(string name)
        {
            var created = new GameObject(name);
            _created.Add(created);
            return created;
        }

        private void AssertCamera(Vector3 position, Quaternion rotation, float fov)
        {
            var t = _camera.transform;
            Assert.That(Vector3.Distance(t.position, position), Is.LessThan(_tolerance), "position " + t.position);
            Assert.That(Quaternion.Angle(t.rotation, rotation), Is.LessThan(0.01f), "rotation " + t.rotation.eulerAngles);
            Assert.That(_camera.fieldOfView, Is.EqualTo(fov).Within(_tolerance));
        }
    }
}
