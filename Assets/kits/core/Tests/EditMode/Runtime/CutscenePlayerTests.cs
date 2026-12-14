using System;
using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    // Edit Mode では Update が走らないので、CutscenePlayer.Tick を直接呼ぶ。
    public sealed class CutscenePlayerTests
    {
        private const float _tolerance = 1e-4f;

        private static readonly Vector3 _cameraPosition = new Vector3(1f, 2f, 3f);
        private static readonly Quaternion _cameraRotation = Quaternion.Euler(10f, 20f, 0f);
        private const float _cameraFov = 50f;

        private static readonly Vector3 _anchorAPosition = new Vector3(5f, 0f, 0f);
        private static readonly Vector3 _anchorBPosition = new Vector3(0f, 3f, 10f);
        private static readonly Quaternion _anchorBRotation = Quaternion.Euler(0f, 90f, 0f);

        private readonly List<Object> _created = new List<Object>();
        private readonly List<CutsceneEndReason> _finished = new List<CutsceneEndReason>();
        private readonly List<string> _started = new List<string>();

        private float _timeScaleBefore;
        private float _fixedDeltaTimeBefore;
        private Func<bool> _networkSessionBefore;
        private IPauseState _pauseBefore;
        private bool _dedicatedServerBefore;
        private GameObject _ruleOwner;
        private Camera _camera;
        private CutsceneAnchor _anchorA;
        private CutsceneAnchor _anchorB;
        private CutscenePlayer _player;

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

            _ruleOwner = Create("CutsceneRuleOwner");
            TimeScaleArbiter.ApplyRules(SlowMotion.On, _ruleOwner);

            var cameraObject = Create("CutsceneCamera");
            cameraObject.transform.SetPositionAndRotation(_cameraPosition, _cameraRotation);
            _camera = cameraObject.AddComponent<Camera>();
            _camera.fieldOfView = _cameraFov;

            // 名前と Id を入れ違えておき、名前で引いていたら別の目印を撮ってしまうようにする。
            var anchorAObject = Create("b");
            anchorAObject.transform.position = _anchorAPosition;
            _anchorA = CutsceneAnchor.Mark(anchorAObject, "a");

            var anchorBObject = Create("a");
            anchorBObject.transform.SetPositionAndRotation(_anchorBPosition, _anchorBRotation);
            _anchorB = CutsceneAnchor.Mark(anchorBObject, "b");

            _player = Create("CutscenePlayer").AddComponent<CutscenePlayer>();
            _player.TargetCamera = _camera;
            _player.Started += spec => _started.Add(spec.Id);
            _player.Finished += (spec, reason) => _finished.Add(reason);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var created in _created)
            {
                if (created != null)
                {
                    Object.DestroyImmediate(created);
                }
            }

            _created.Clear();
            _finished.Clear();
            _started.Clear();
            TimeScaleArbiter.ResetState();
            TimeScaleArbiter.NetworkSessionSource = _networkSessionBefore;
            TimeScaleArbiter.Pause = _pauseBefore;
            TimeScaleArbiter.IsDedicatedServer = _dedicatedServerBefore;
            Time.timeScale = _timeScaleBefore;
            Time.fixedDeltaTime = _fixedDeltaTimeBefore;
        }

        [Test]
        public void AnchorsAreLookedUpByIdNotByName()
        {
            Assert.That(CutsceneAnchor.Find("a"), Is.SameAs(_anchorA));
            Assert.That(CutsceneAnchor.Find("b"), Is.SameAs(_anchorB));
            Assert.That(CutsceneAnchor.Find("missing"), Is.Null);
            Assert.That(CutsceneAnchor.Find(""), Is.Null);
            Assert.That(_player.TryGetAnchorPose("a", out var poseA), Is.True);
            Assert.That(poseA.Position.X, Is.EqualTo(_anchorAPosition.x).Within(_tolerance));

            Assert.That(_player.Play(TwoShots()), Is.True);
            AssertCamera(_anchorAPosition, Quaternion.identity, 40f);

            _player.Tick(1f);
            Assert.That(_player.Playback.CurrentShotId, Is.EqualTo("second"));
            AssertCamera(_anchorBPosition, _anchorBRotation, 70f);
        }

        [Test]
        public void AnAnchorMovedDuringTheShotIsFollowed()
        {
            _player.Play(TwoShots());
            _anchorA.transform.position = new Vector3(7f, 0f, 0f);

            _player.Tick(0.5f);

            AssertCamera(new Vector3(7f, 0f, 0f), Quaternion.identity, 40f);
        }

        [Test]
        public void AMissingAnchorIsReportedAndTheCameraHoldsItsPose()
        {
            LogAssert.Expect(LogType.Warning, "[Cutscene] no CutsceneAnchor with id 'gone' for id=intro; the camera holds its last pose");
            var spec = new CutsceneSpec("intro", new[]
            {
                new CameraShot("first", "a", 1f, fov: 40f),
                new CameraShot("second", "gone", 1f),
            });

            _player.Play(spec);
            _player.Tick(1f);

            Assert.That(_player.Playback.MissingAnchorIds, Is.EquivalentTo(new[] { "gone" }));
            AssertCamera(_anchorAPosition, Quaternion.identity, 40f);
        }

        [Test]
        public void AMissingFirstAnchorLeavesTheCameraWhereItWas()
        {
            LogAssert.Expect(LogType.Warning, "[Cutscene] no CutsceneAnchor with id 'gone' for id=intro; the camera holds its last pose");
            var spec = new CutsceneSpec("intro", new[]
            {
                new CameraShot("first", "gone", 1f),
                new CameraShot("second", "a", 1f, fov: 40f),
            });

            _player.Play(spec);
            _player.Tick(0.5f);

            AssertCamera(_cameraPosition, _cameraRotation, _cameraFov);
        }

        [Test]
        public void TheCameraGoesBackToItsPoseWhenTheCutsceneEnds()
        {
            _player.Play(TwoShots());
            _player.Tick(1f);
            Assert.That(_player.IsPlaying, Is.True);

            _player.Tick(2f);

            Assert.That(_player.IsPlaying, Is.False);
            Assert.That(_started, Is.EqualTo(new[] { "intro" }));
            Assert.That(_finished, Is.EqualTo(new[] { CutsceneEndReason.Completed }));
            AssertCamera(_cameraPosition, _cameraRotation, _cameraFov);
        }

        [Test]
        public void TheCameraGoesBackToItsLocalPoseUnderAParent()
        {
            var parent = Create("CameraRig");
            parent.transform.position = new Vector3(0f, 0f, -4f);
            _camera.transform.SetParent(parent.transform, false);
            _camera.transform.localPosition = new Vector3(0f, 1f, 0f);
            _camera.transform.localRotation = Quaternion.identity;

            _player.Play(TwoShots());
            parent.transform.position = new Vector3(0f, 0f, 20f);
            _player.Tick(3f);

            Assert.That(Vector3.Distance(_camera.transform.localPosition, new Vector3(0f, 1f, 0f)), Is.LessThan(_tolerance));
            Assert.That(Vector3.Distance(_camera.transform.position, new Vector3(0f, 1f, 20f)), Is.LessThan(_tolerance));
        }

        [Test]
        public void SkipIsRefusedDuringTheUnskippableSeconds()
        {
            _player.Play(TwoShots());

            Assert.That(_player.CanSkip, Is.False);
            Assert.That(_player.Skip(), Is.False);
            _player.Tick(0.5f);
            Assert.That(_player.Skip(), Is.False);
            Assert.That(_player.IsPlaying, Is.True);
            Assert.That(_finished, Is.Empty);

            _player.Tick(0.5f);
            Assert.That(_player.CanSkip, Is.True);
            Assert.That(_player.Skip(), Is.True);

            Assert.That(_player.IsPlaying, Is.False);
            Assert.That(_finished, Is.EqualTo(new[] { CutsceneEndReason.Skipped }));
            AssertCamera(_cameraPosition, _cameraRotation, _cameraFov);
            Assert.That(_player.Skip(), Is.False);
        }

        [Test]
        public void AnUnskippableCutsceneRefusesSkipToTheEnd()
        {
            _player.Play(TwoShots(skippable: false));
            _player.Tick(2.5f);

            Assert.That(_player.Skip(), Is.False);
            Assert.That(_player.IsPlaying, Is.True);
        }

        [Test]
        public void TheTimeScaleRequestIsWithdrawnWhenTheCutsceneEnds()
        {
            _player.Play(TwoShots());

            Assert.That(TimeScaleArbiter.Requests.Count, Is.EqualTo(1));
            Assert.That(TimeScaleArbiter.Requests[0].Reason, Is.EqualTo("cutscene"));
            Assert.That(TimeScaleArbiter.Requests[0].Scale, Is.EqualTo(CutscenePlayer.DefaultTimeScale));

            _player.Tick(3f);

            Assert.That(TimeScaleArbiter.Requests, Is.Empty);
        }

        [Test]
        public void TheTimeScaleRequestIsWithdrawnWhenTheCutsceneIsSkipped()
        {
            _player.TimeScale = 0.25f;
            _player.Play(TwoShots());
            Assert.That(TimeScaleArbiter.Requests[0].Scale, Is.EqualTo(0.25f));

            _player.Tick(1f);
            _player.Skip();

            Assert.That(TimeScaleArbiter.Requests, Is.Empty);
        }

        [Test]
        public void ACutsceneWithoutATimeScaleReasonLeavesTimeAlone()
        {
            _player.Play(TwoShots(timeScaleReason: ""));

            Assert.That(TimeScaleArbiter.Requests, Is.Empty);
        }

        [Test]
        public void ARefusedTimeScaleRequestStillPlaysTheCutscene()
        {
            TimeScaleArbiter.ApplyRules(SlowMotion.Off, _ruleOwner);
            LogAssert.Expect(LogType.Warning, "[TimeScale] refused reason=cutscene scale=0.001 seconds=3.5 because=slowMotionOff");

            Assert.That(_player.Play(TwoShots()), Is.True);
            _player.Tick(3f);

            Assert.That(TimeScaleArbiter.Requests, Is.Empty);
            Assert.That(_finished, Is.EqualTo(new[] { CutsceneEndReason.Completed }));
        }

        [Test]
        public void ThePlayerDoesNotAdvanceWhilePaused()
        {
            var pause = new StubPause { IsOpen = true };
            TimeScaleArbiter.Pause = pause;
            _player.Play(TwoShots());

            _player.Tick(5f);
            Assert.That(_player.IsPlaying, Is.True);
            Assert.That(_player.Playback.ElapsedSeconds, Is.EqualTo(0f));

            pause.IsOpen = false;
            _player.Tick(3f);
            Assert.That(_player.IsPlaying, Is.False);
        }

        [Test]
        public void SubtitleKeysAreSentOnTime()
        {
            var keys = new List<string>();
            Action<SoundCueSource> onCue = cue => keys.Add(cue.KindId);
            SubtitleFeed.CuePlayed += onCue;
            try
            {
                _player.Play(TwoShots(subtitles: new[]
                {
                    new CutsceneSubtitle("line.b", 1.5f),
                    new CutsceneSubtitle("line.a", 0f),
                }));
                Assert.That(keys, Is.EqualTo(new[] { "line.a" }));

                _player.Tick(1f);
                Assert.That(keys, Is.EqualTo(new[] { "line.a" }));

                _player.Tick(1f);
                Assert.That(keys, Is.EqualTo(new[] { "line.a", "line.b" }));
            }
            finally
            {
                SubtitleFeed.CuePlayed -= onCue;
            }
        }

        [Test]
        public void SkippedSubtitlesAreNotSent()
        {
            var keys = new List<string>();
            Action<SoundCueSource> onCue = cue => keys.Add(cue.KindId);
            SubtitleFeed.CuePlayed += onCue;
            try
            {
                _player.Play(TwoShots(subtitles: new[] { new CutsceneSubtitle("line.late", 2.5f) }));
                _player.Tick(1f);
                _player.Skip();

                Assert.That(keys, Is.Empty);
            }
            finally
            {
                SubtitleFeed.CuePlayed -= onCue;
            }
        }

        [Test]
        public void ReducedMotionReadsTheScaleFromTheAccessibilitySettings()
        {
            _player.Accessibility = AccessibilitySettings.Default
                .WithReduceMotion(true)
                .With(AccessibilityValue.ReducedMotionScale, 40);
            _player.Play(TwoShots());

            Assert.That(_player.Playback.MotionScale, Is.EqualTo(0.4f).Within(_tolerance));
        }

        [Test]
        public void MotionIsNotReducedWhenTheSettingIsOff()
        {
            _player.Accessibility = AccessibilitySettings.Default.With(AccessibilityValue.ReducedMotionScale, 40);
            _player.Play(TwoShots());

            Assert.That(_player.Playback.MotionScale, Is.EqualTo(1f));
        }

        [Test]
        public void PlayIsRefusedWhileAnotherCutsceneIsPlaying()
        {
            LogAssert.Expect(LogType.Warning, "[Cutscene] refused id=intro because id=intro is still playing");
            _player.Play(TwoShots());

            Assert.That(_player.Play(TwoShots()), Is.False);
            Assert.That(_started, Is.EqualTo(new[] { "intro" }));
        }

        [Test]
        public void ANewCutsceneCanStartFromTheFinishedEvent()
        {
            var replays = 0;
            _player.Finished += (spec, reason) =>
            {
                if (replays++ == 0)
                {
                    _player.Play(TwoShots());
                }
            };

            _player.Play(TwoShots());
            _player.Tick(3f);

            Assert.That(_player.IsPlaying, Is.True);
            Assert.That(_started, Is.EqualTo(new[] { "intro", "intro" }));
            Assert.That(TimeScaleArbiter.Requests.Count, Is.EqualTo(1));
        }

        [Test]
        public void PlayWithoutACameraIsRefused()
        {
            _player.TargetCamera = null;
            if (Camera.main != null)
            {
                Assert.Ignore("a MainCamera is open in the scene");
            }

            LogAssert.Expect(LogType.Error, "[Cutscene] no camera to play id=intro; set the camera reference or tag a camera MainCamera");

            Assert.That(_player.Play(TwoShots()), Is.False);
            Assert.That(_player.IsPlaying, Is.False);
            Assert.That(TimeScaleArbiter.Requests, Is.Empty);
        }

        [Test]
        public void PlayIsRefusedWhileThePlayerIsDisabled()
        {
            _player.enabled = false;
            LogAssert.Expect(LogType.Warning, "[Cutscene] refused id=intro because the player is disabled or inactive");

            Assert.That(_player.Play(TwoShots()), Is.False);
            Assert.That(_player.IsPlaying, Is.False);
            Assert.That(TimeScaleArbiter.Requests, Is.Empty);
        }

        [Test]
        public void PlayRejectsANullSpec()
        {
            Assert.Throws<ArgumentNullException>(() => _player.Play(null));
        }

        [Test]
        public void TheTimeScaleMustBeOneTheArbiterAccepts()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _player.TimeScale = 0f);
            Assert.Throws<ArgumentOutOfRangeException>(() => _player.TimeScale = 1.5f);
            Assert.Throws<ArgumentNullException>(() => _player.Accessibility = null);
        }

        [Test]
        public void TheLogTellsTheShotChangesAndTheEnd()
        {
            var spec = TwoShots();

            Assert.That(
                CutsceneLog.ShotChanged(spec, "first", "second", 1f),
                Is.EqualTo("[Cutscene] shot id=intro first -> second at=1"));
            Assert.That(
                CutsceneLog.Finished(spec, CutsceneEndReason.Skipped, 1.25f),
                Is.EqualTo("[Cutscene] finished id=intro reason=Skipped at=1.25"));
            Assert.That(
                CutsceneLog.Started(spec, "Main", 1f, true),
                Is.EqualTo("[Cutscene] started id=intro shots=2 seconds=3 shot=first camera='Main' motionScale=1 stopsTime=true"));
            Assert.That(
                CutsceneLog.SkipRefused(spec, 0.5f),
                Is.EqualTo("[Cutscene] skip refused id=intro at=0.5 because=unskippableSeconds=1"));
        }

        [Test]
        public void FastForwardEndsEvenAnUnskippableCutscene()
        {
            _player.Play(TwoShots(skippable: false));
            _player.Tick(0.5f);

            Assert.That(_player.Skip(), Is.False);
            Assert.That(_player.FastForward(), Is.True);

            Assert.That(_player.IsPlaying, Is.False);
            Assert.That(_finished, Is.EqualTo(new[] { CutsceneEndReason.FastForwarded }));
            Assert.That(TimeScaleArbiter.Requests, Is.Empty);
            AssertCamera(_cameraPosition, _cameraRotation, _cameraFov);
            Assert.That(_player.FastForward(), Is.False);
        }

        [Test]
        public void FastForwardSendsNoMoreSubtitles()
        {
            var keys = new List<string>();
            Action<SoundCueSource> onCue = cue => keys.Add(cue.KindId);
            SubtitleFeed.CuePlayed += onCue;
            try
            {
                _player.Play(TwoShots(subtitles: new[] { new CutsceneSubtitle("line.a", 0f), new CutsceneSubtitle("line.late", 2.5f) }));
                _player.FastForward();

                Assert.That(keys, Is.EqualTo(new[] { "line.a" }));
            }
            finally
            {
                SubtitleFeed.CuePlayed -= onCue;
            }
        }

        [Test]
        public void FastForwardWithoutACutsceneDoesNothing()
        {
            Assert.That(_player.FastForward(), Is.False);
            Assert.That(_finished, Is.Empty);
        }

        [Test]
        public void ARangePlaysOnlyItsShotsAndAsksTimeForThem()
        {
            Assert.That(_player.Play(TwoShots(), new CutscenePlayOptions(fromShotId: "second")), Is.True);

            Assert.That(_player.Playback.CurrentShotId, Is.EqualTo("second"));
            AssertCamera(_anchorBPosition, _anchorBRotation, 70f);
            Assert.That(TimeScaleArbiter.Requests[0].RemainingSeconds, Is.EqualTo(2.5f).Within(_tolerance));

            _player.Tick(1.5f);
            Assert.That(_player.IsPlaying, Is.True);

            _player.Tick(0.5f);
            Assert.That(_player.IsPlaying, Is.False);
            Assert.That(_finished, Is.EqualTo(new[] { CutsceneEndReason.Completed }));
            AssertCamera(_cameraPosition, _cameraRotation, _cameraFov);
        }

        [Test]
        public void AnUnknownShotIsRefusedWithoutStarting()
        {
            Assert.Throws<ArgumentException>(() => _player.Play(TwoShots(), new CutscenePlayOptions(toShotId: "missing")));
            Assert.Throws<ArgumentNullException>(() => _player.Play(TwoShots(), null));

            Assert.That(_player.IsPlaying, Is.False);
            Assert.That(_started, Is.Empty);
            Assert.That(TimeScaleArbiter.Requests, Is.Empty);
            Assert.That(_player.Play(TwoShots()), Is.True);
        }

        [Test]
        public void BlendFromCameraStartsFromWhereTheCameraIs()
        {
            var spec = new CutsceneSpec(
                "intro",
                new[] { new CameraShot("in", "a", 2f, fov: 60f, blend: new CameraBlend(CameraBlendKind.Linear, 1f)) });

            _player.Play(spec, new CutscenePlayOptions(blendFromCamera: true));
            AssertCamera(_cameraPosition, _cameraRotation, _cameraFov);

            _player.Tick(0.5f);
            AssertCamera(Vector3.Lerp(_cameraPosition, _anchorAPosition, 0.5f), Quaternion.Slerp(_cameraRotation, Quaternion.identity, 0.5f), 55f);

            _player.Tick(0.5f);
            AssertCamera(_anchorAPosition, Quaternion.identity, 60f);
        }

        [Test]
        public void HoldKeepsTheLastPoseUntilReleased()
        {
            _player.Play(TwoShots(), new CutscenePlayOptions(hold: true));
            _player.Tick(3f);

            Assert.That(_player.IsPlaying, Is.False);
            Assert.That(_player.IsHolding, Is.True);
            Assert.That(_finished, Is.EqualTo(new[] { CutsceneEndReason.Completed }));
            Assert.That(TimeScaleArbiter.Requests, Is.Empty);
            AssertCamera(_anchorBPosition, _anchorBRotation, 70f);

            Assert.That(_player.Release(), Is.True);
            Assert.That(_player.IsHolding, Is.False);
            AssertCamera(_cameraPosition, _cameraRotation, _cameraFov);
            Assert.That(_player.Release(), Is.False);
        }

        [Test]
        public void AHeldCutsceneSkippedOrFastForwardedStopsAtItsLastPose()
        {
            _player.Play(TwoShots(), new CutscenePlayOptions(hold: true));
            _player.Tick(1f);
            _player.Skip();
            AssertCamera(_anchorBPosition, _anchorBRotation, 70f);

            _player.Play(TwoShots(skippable: false), new CutscenePlayOptions(toShotId: "first", hold: true));
            _player.FastForward();
            AssertCamera(_anchorAPosition, Quaternion.identity, 40f);

            Assert.That(_finished, Is.EqualTo(new[] { CutsceneEndReason.Skipped, CutsceneEndReason.FastForwarded }));
            Assert.That(_player.IsHolding, Is.True);
        }

        [Test]
        public void PlayingOnFromAHoldStillGoesBackToThePoseBeforeTheHold()
        {
            _player.Play(TwoShots(), new CutscenePlayOptions(toShotId: "first", hold: true));
            _player.Tick(1f);
            AssertCamera(_anchorAPosition, Quaternion.identity, 40f);

            _player.Play(TwoShots(), new CutscenePlayOptions(fromShotId: "second", hold: true));
            Assert.That(_player.IsHolding, Is.True);
            _player.Tick(2f);
            AssertCamera(_anchorBPosition, _anchorBRotation, 70f);

            // 保持をやめて流すと、終わりに最初の保持の前の姿勢へ戻る。
            _player.Play(TwoShots(), new CutscenePlayOptions(fromShotId: "second"));
            _player.Tick(2f);

            Assert.That(_player.IsHolding, Is.False);
            AssertCamera(_cameraPosition, _cameraRotation, _cameraFov);
        }

        [Test]
        public void ReleaseIsRefusedWhileACutsceneIsPlaying()
        {
            LogAssert.Expect(LogType.Warning, "[Cutscene] release refused because id=intro is still playing");
            _player.Play(TwoShots(), new CutscenePlayOptions(hold: true));

            Assert.That(_player.Release(), Is.False);
            Assert.That(_player.IsPlaying, Is.True);
        }

        [Test]
        public void HoldAtPutsTheCameraAtTheEndOfTheShot()
        {
            Assert.That(_player.HoldAt(TwoShots(), "second"), Is.True);

            Assert.That(_player.IsHolding, Is.True);
            Assert.That(_player.IsPlaying, Is.False);
            Assert.That(_started, Is.Empty);
            Assert.That(_finished, Is.Empty);
            Assert.That(TimeScaleArbiter.Requests, Is.Empty);
            AssertCamera(_anchorBPosition, _anchorBRotation, 70f);

            Assert.That(_player.HoldAt(TwoShots(), "first"), Is.True);
            AssertCamera(_anchorAPosition, Quaternion.identity, 40f);

            Assert.That(_player.Release(), Is.True);
            AssertCamera(_cameraPosition, _cameraRotation, _cameraFov);
        }

        [Test]
        public void PlayingOnFromHoldAtGoesBackToThePoseBeforeIt()
        {
            _player.HoldAt(TwoShots(), "first");
            _player.Play(TwoShots(), new CutscenePlayOptions(fromShotId: "second"));
            _player.Tick(2f);

            Assert.That(_player.IsHolding, Is.False);
            AssertCamera(_cameraPosition, _cameraRotation, _cameraFov);
        }

        [Test]
        public void HoldAtWithoutItsAnchorLeavesTheCameraAlone()
        {
            LogAssert.Expect(LogType.Warning, "[Cutscene] no CutsceneAnchor with id 'gone' for id=intro; the camera holds its last pose");
            LogAssert.Expect(LogType.Warning, "[Cutscene] could not hold at the end of shot=lost id=intro; the camera stays where it is");
            var spec = new CutsceneSpec("intro", new[] { new CameraShot("lost", "gone", 1f) });

            Assert.That(_player.HoldAt(spec, "lost"), Is.False);

            Assert.That(_player.IsHolding, Is.False);
            AssertCamera(_cameraPosition, _cameraRotation, _cameraFov);
        }

        [Test]
        public void HoldAtIsRefusedWhileACutsceneIsPlaying()
        {
            LogAssert.Expect(LogType.Warning, "[Cutscene] refused id=intro because id=intro is still playing");
            _player.Play(TwoShots());

            Assert.That(_player.HoldAt(TwoShots(), "second"), Is.False);
            Assert.That(_player.IsHolding, Is.False);
        }

        [Test]
        public void HoldAtRejectsAnUnknownShot()
        {
            Assert.Throws<ArgumentNullException>(() => _player.HoldAt(null, "first"));
            Assert.Throws<ArgumentNullException>(() => _player.HoldAt(TwoShots(), null));
            Assert.Throws<ArgumentException>(() => _player.HoldAt(TwoShots(), "missing"));
            Assert.That(_player.IsHolding, Is.False);
        }

        [Test]
        public void ReleasingADestroyedHeldCameraOnlyEndsTheHold()
        {
            LogAssert.Expect(LogType.Warning, "[Cutscene] the held camera was destroyed; there is no pose to put back");
            _player.HoldAt(TwoShots(), "first");
            Object.DestroyImmediate(_camera.gameObject);

            Assert.That(_player.Release(), Is.True);
            Assert.That(_player.IsHolding, Is.False);
        }

        [Test]
        public void TheLogTellsTheRangeAndTheHold()
        {
            var spec = TwoShots();
            var range = new CutscenePlayback(spec, _player.TryGetAnchorPose, fromShotId: "second");

            Assert.That(
                CutsceneLog.Started(range, "Main", true, true, true),
                Is.EqualTo("[Cutscene] started id=intro shots=1 seconds=2 shot=second camera='Main' motionScale=1 stopsTime=true range=second..second blendFromCamera=true hold=true"));
            Assert.That(
                CutsceneLog.Started(new CutscenePlayback(spec, _player.TryGetAnchorPose), "Main", true, false, false),
                Is.EqualTo(CutsceneLog.Started(spec, "Main", 1f, true)));
            Assert.That(
                CutsceneLog.Finished(spec, CutsceneEndReason.FastForwarded, 0.5f),
                Is.EqualTo("[Cutscene] finished id=intro reason=FastForwarded at=0.5"));
            Assert.That(
                CutsceneLog.Holding(spec, "second", "Main"),
                Is.EqualTo("[Cutscene] holding camera='Main' at the end of shot=second id=intro"));
            Assert.That(
                CutsceneLog.Released("Main"),
                Is.EqualTo("[Cutscene] released camera='Main' to its pose before the hold"));
        }

        [Test]
        public void SkippingLeavesTheActorWhereItsMoveEnds()
        {
            var actor = Actor("hero");
            _player.Play(Walk());
            _player.Tick(1.5f);

            Assert.That(Vector3.Distance(actor.transform.position, _anchorBPosition * 0.5f), Is.LessThan(_tolerance), "halfway " + actor.transform.position);

            Assert.That(_player.Skip(), Is.True);

            AssertActor(actor, _anchorBPosition, _anchorBRotation);
            AssertCamera(_cameraPosition, _cameraRotation, _cameraFov);
        }

        [Test]
        public void FastForwardingLeavesTheActorWhereItsMoveEnds()
        {
            var actor = Actor("hero");
            _player.Play(Walk());

            Assert.That(_player.FastForward(), Is.True);

            AssertActor(actor, _anchorBPosition, _anchorBRotation);
        }

        [Test]
        public void ActorsAreLookedUpByIdNotByName()
        {
            var named = Create("hero");
            var actor = Actor("rival");
            CutsceneActor.Mark(named, "unused");
            var spec = new CutsceneSpec("walk", new[] { new CameraShot("only", "a", 1f) }, moves: new[] { new CutsceneActorMove("rival", "b", 0f, 0f) });

            _player.Play(spec);

            AssertActor(actor, _anchorBPosition, _anchorBRotation);
            Assert.That(named.transform.position, Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void AMissingActorIsReportedAndTheCutsceneStillPlays()
        {
            LogAssert.Expect(LogType.Warning, "[Cutscene] no CutsceneActor with id 'hero' for id=walk; it is not moved");

            Assert.That(_player.Play(Walk()), Is.True);
            Assert.That(_player.FastForward(), Is.True);
        }

        [Test]
        public void HoldAtPlacesTheActorsAtTheEndOfTheShot()
        {
            var actor = Actor("hero");
            var spec = new CutsceneSpec(
                "walk",
                new[] { new CameraShot("first", "a", 1f), new CameraShot("second", "a", 2f) },
                moves: new[] { new CutsceneActorMove("hero", "b", 1f, 2f) });

            Assert.That(_player.HoldAt(spec, "first"), Is.True);
            Assert.That(actor.transform.position, Is.EqualTo(Vector3.zero));

            Assert.That(_player.HoldAt(spec, "second"), Is.True);
            AssertActor(actor, _anchorBPosition, _anchorBRotation);

            // カメラを戻しても、役者は動いた後のまま残す。
            Assert.That(_player.Release(), Is.True);
            AssertActor(actor, _anchorBPosition, _anchorBRotation);
        }

        [Test]
        public void PlaceActorsMovesOnlyTheActors()
        {
            var actor = Actor("hero");

            Assert.That(_player.PlaceActors(Walk(), null), Is.EqualTo(1));

            AssertActor(actor, _anchorBPosition, _anchorBRotation);
            AssertCamera(_cameraPosition, _cameraRotation, _cameraFov);
            Assert.That(_player.IsHolding, Is.False);
            Assert.That(_player.IsPlaying, Is.False);
            Assert.That(_started, Is.Empty);
        }

        [Test]
        public void PlaceActorsIsRefusedWhileACutsceneIsPlaying()
        {
            LogAssert.Expect(LogType.Warning, "[Cutscene] refused id=walk because id=intro is still playing");
            var actor = Actor("hero");
            _player.Play(TwoShots());

            Assert.That(_player.PlaceActors(Walk(), null), Is.EqualTo(0));
            Assert.That(actor.transform.position, Is.EqualTo(Vector3.zero));
            Assert.Throws<ArgumentNullException>(() => _player.PlaceActors(null, null));
            Assert.Throws<ArgumentException>(() => _player.PlaceActors(Walk(), "missing"));
        }

        [Test]
        public void TheCameraFollowsAnAnchorOnTheMovedActor()
        {
            var actor = Actor("hero");
            var face = Create("face");
            face.transform.SetParent(actor.transform, false);
            face.transform.localPosition = new Vector3(0f, 1f, 0f);
            CutsceneAnchor.Mark(face, "hero.face");
            var spec = new CutsceneSpec(
                "walk",
                new[] { new CameraShot("only", "a", 3f, lookAtAnchorId: "hero.face") },
                unskippableSeconds: 0f,
                moves: new[] { new CutsceneActorMove("hero", "b", 0f, 3f) });

            _player.Play(spec, new CutscenePlayOptions(hold: true));
            Assert.That(_player.Skip(), Is.True);

            var expected = Quaternion.LookRotation((_anchorBPosition + new Vector3(0f, 1f, 0f)) - _anchorAPosition);
            Assert.That(Quaternion.Angle(_camera.transform.rotation, expected), Is.LessThan(0.01f), "rotation " + _camera.transform.rotation.eulerAngles);
        }

        [Test]
        public void AMotionWithoutAnAnimatorIsReportedOncePerCutscene()
        {
            // 流している間に 1 度、PlaceActors で 1 度。
            LogAssert.Expect(LogType.Warning, "[Cutscene] the CutsceneActor 'hero' has no Animator with a controller; the motion 'Walk' is not played");
            LogAssert.Expect(LogType.Warning, "[Cutscene] the CutsceneActor 'hero' has no Animator with a controller; the motion 'Walk' is not played");
            Actor("hero");
            var spec = new CutsceneSpec(
                "walk",
                new[] { new CameraShot("only", "a", 3f) },
                motions: new[] { new CutsceneActorMotion("hero", "Walk", 0f) });

            _player.Play(spec);
            _player.Tick(1f);
            _player.FastForward();

            Assert.That(_player.PlaceActors(spec, null), Is.EqualTo(1));
        }

        [Test]
        public void TheLogTellsTheActorsAndThePlacing()
        {
            var spec = Walk();

            Assert.That(
                CutsceneLog.MissingActor(spec, "hero"),
                Is.EqualTo("[Cutscene] no CutsceneActor with id 'hero' for id=walk; it is not moved"));
            Assert.That(
                CutsceneLog.DuplicateActor("hero", "Hero A", "Hero B"),
                Is.EqualTo("[Cutscene] two CutsceneActors share the id 'hero'; moving 'Hero A' and ignoring 'Hero B'"));
            Assert.That(
                CutsceneLog.MotionRefused("hero", "Walk", 1, true),
                Is.EqualTo("[Cutscene] the CutsceneActor 'hero' has no state 'Walk' on layer 1; the motion 'Walk' is not played"));
            Assert.That(
                CutsceneLog.ActorsPlaced(spec, null, 2),
                Is.EqualTo("[Cutscene] placed 2 actor(s) at the end of the cutscene id=walk"));
            Assert.That(
                CutsceneLog.ActorsPlaced(spec, "only", 1),
                Is.EqualTo("[Cutscene] placed 1 actor(s) at the end of shot=only id=walk"));
        }

        private static CutsceneSpec Walk()
        {
            return new CutsceneSpec(
                "walk",
                new[] { new CameraShot("only", "a", 3f) },
                unskippableSeconds: 1f,
                moves: new[] { new CutsceneActorMove("hero", "b", 0f, 3f) });
        }

        private CutsceneActor Actor(string actorId)
        {
            return CutsceneActor.Mark(Create("Actor " + actorId), actorId);
        }

        private static void AssertActor(CutsceneActor actor, Vector3 position, Quaternion rotation)
        {
            var t = actor.transform;
            Assert.That(Vector3.Distance(t.position, position), Is.LessThan(_tolerance), "position " + t.position);
            Assert.That(Quaternion.Angle(t.rotation, rotation), Is.LessThan(0.01f), "rotation " + t.rotation.eulerAngles);
        }

        private static CutsceneSpec TwoShots(
            bool skippable = CutsceneSpec.DefaultSkippable,
            string timeScaleReason = CutsceneSpec.DefaultTimeScaleReason,
            IReadOnlyList<CutsceneSubtitle> subtitles = null)
        {
            return new CutsceneSpec(
                "intro",
                new[]
                {
                    new CameraShot("first", "a", 1f, fov: 40f),
                    new CameraShot("second", "b", 2f, fov: 70f),
                },
                skippable: skippable,
                unskippableSeconds: 1f,
                timeScaleReason: timeScaleReason,
                subtitles: subtitles);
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

        private sealed class StubPause : IPauseState
        {
            public bool IsOpen { get; set; }
        }
    }
}
