using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.TestTools;
using UnityEngine.Timeline;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Timeline.Tests
{
    // JSON 版の CutscenePlayback と同じ姿勢になることを、Timeline を PlayableDirector.Evaluate で進めて確かめる。
    public sealed class CameraShotMixerTests
    {
        private const float _tolerance = 1e-3f;
        private const string _directorName = "CameraShotDirector";

        // 1 本目は 2 秒動いてから 1 秒かけて 2 本目へ移る。JSON 版は 2 本目の頭の 1 秒のブレンドで同じことを書く。
        private const double _firstStart = 0d;
        private const double _firstDuration = 3d;
        private const double _secondStart = 2d;
        private const double _secondDuration = 2d;
        private const double _overlap = _firstStart + _firstDuration - _secondStart;
        private const double _halfOverlap = _secondStart + (_overlap / 2d);

        private const string _json =
            "{\"id\": \"intro\", \"shots\": ["
            + " {\"id\": \"first\", \"fromAnchorId\": \"a\", \"seconds\": 2, \"fov\": 40,"
            + " \"motion\": {\"kind\": \"Dolly\", \"amount\": 4}, \"shakeTrauma\": 0.2},"
            + " {\"id\": \"second\", \"fromAnchorId\": \"b\", \"lookAtAnchorId\": \"a\", \"seconds\": 2, \"fov\": 70,"
            + " \"motion\": {\"kind\": \"Pan\", \"amount\": 40}, \"blend\": {\"kind\": \"Linear\", \"seconds\": 1}, \"shakeTrauma\": 0.6}"
            + "]}";

        private static readonly Vector3 _cameraPosition = new Vector3(1f, 2f, 3f);
        private static readonly Quaternion _cameraRotation = Quaternion.Euler(10f, 20f, 0f);
        private const float _cameraFov = 50f;

        private static readonly Vector3 _anchorAPosition = new Vector3(5f, 0f, 0f);
        private static readonly Quaternion _anchorARotation = Quaternion.Euler(0f, 30f, 0f);
        private static readonly Vector3 _anchorBPosition = new Vector3(0f, 3f, 10f);
        private static readonly Quaternion _anchorBRotation = Quaternion.Euler(0f, 90f, 0f);

        private readonly List<Object> _created = new List<Object>();
        private readonly Dictionary<string, CutsceneAnchor> _anchors = new Dictionary<string, CutsceneAnchor>();

        private AccessibilitySettings _accessibilityBefore;
        private Camera _camera;

        [SetUp]
        public void SetUp()
        {
            _accessibilityBefore = CameraShotTrack.Accessibility;
            CameraShotTrack.Accessibility = AccessibilitySettings.Default;

            var cameraObject = Create("CameraShotCamera");
            cameraObject.transform.SetPositionAndRotation(_cameraPosition, _cameraRotation);
            _camera = cameraObject.AddComponent<Camera>();
            _camera.fieldOfView = _cameraFov;

            // 名前と Id を入れ違えておき、名前で引いていたら別の目印を撮ってしまうようにする。
            var anchorAObject = Create("b");
            anchorAObject.transform.SetPositionAndRotation(_anchorAPosition, _anchorARotation);
            _anchors["a"] = CutsceneAnchor.Mark(anchorAObject, "a");

            var anchorBObject = Create("a");
            anchorBObject.transform.SetPositionAndRotation(_anchorBPosition, _anchorBRotation);
            _anchors["b"] = CutsceneAnchor.Mark(anchorBObject, "b");
        }

        [TearDown]
        public void TearDown()
        {
            // 後に作った Director から壊し、グラフがカメラと目印より先に片付くようにする。
            for (var i = _created.Count - 1; i >= 0; i--)
            {
                if (_created[i] != null)
                {
                    Object.DestroyImmediate(_created[i]);
                }
            }

            _created.Clear();
            _anchors.Clear();
            CameraShotTrack.Accessibility = _accessibilityBefore;
        }

        [Test]
        public void HalfwayThroughTheOverlapMatchesTheJsonPlayback()
        {
            var director = Director(Clip("a", 40f, CameraShotMotionKind.Dolly, 4f, 0.2f), Clip("b", 70f, CameraShotMotionKind.Pan, 40f, 0.6f, "a"));

            Evaluate(director, _halfOverlap);

            AssertCameraMatches(Playback(_halfOverlap, 1f));
        }

        [Test]
        public void HalfwayThroughTheOverlapIsBetweenTheTwoAnchors()
        {
            var director = Director(Clip("a", 40f), Clip("b", 70f));

            Evaluate(director, _halfOverlap);

            AssertPosition((_anchorAPosition + _anchorBPosition) * 0.5f);
            Assert.That(_camera.fieldOfView, Is.EqualTo(55f).Within(_tolerance));
        }

        [Test]
        public void BeforeTheOverlapTheFirstClipAloneMatchesTheJsonPlayback()
        {
            var director = Director(Clip("a", 40f, CameraShotMotionKind.Dolly, 4f, 0.2f), Clip("b", 70f, CameraShotMotionKind.Pan, 40f, 0.6f, "a"));

            Evaluate(director, 1d);

            AssertCameraMatches(Playback(1d, 1f));
        }

        [Test]
        public void AfterTheOverlapTheSecondClipAloneMatchesTheJsonPlayback()
        {
            var director = Director(Clip("a", 40f, CameraShotMotionKind.Dolly, 4f, 0.2f), Clip("b", 70f, CameraShotMotionKind.Pan, 40f, 0.6f, "a"));

            Evaluate(director, 3.5d);

            AssertCameraMatches(Playback(3.5d, 1f));
        }

        [Test]
        public void ReducedMotionScalesTheMotionLikeTheJsonPlayback()
        {
            var accessibility = AccessibilitySettings.Default.WithReduceMotion(true);
            CameraShotTrack.Accessibility = accessibility;
            var director = Director(Clip("a", 40f, CameraShotMotionKind.Dolly, 4f, 0.2f), Clip("b", 70f, CameraShotMotionKind.Pan, 40f, 0.6f, "a"));

            Evaluate(director, _halfOverlap);

            Assert.That(accessibility.MotionScale, Is.LessThan(1f));
            AssertCameraMatches(Playback(_halfOverlap, accessibility.MotionScale));
        }

        [Test]
        public void AnAnchorMovedWhileScrubbingIsFollowed()
        {
            var director = Director(Clip("a", 40f), Clip("b", 70f));
            Evaluate(director, 1d);
            AssertPosition(_anchorAPosition);

            _anchors["a"].transform.position = new Vector3(7f, 0f, 0f);
            Evaluate(director, 1.5d);

            AssertPosition(new Vector3(7f, 0f, 0f));
        }

        [Test]
        public void AMissingAnchorLeavesTheClipOutOfTheBlendLikeTheJsonPlayback()
        {
            LogAssert.Expect(LogType.Warning, "[Cutscene] no CutsceneAnchor with id 'gone' for the timeline on '" + _directorName + "'; the clip is left out of the blend");
            var director = Director(Clip("a", 40f, CameraShotMotionKind.Dolly, 4f), Clip("gone", 70f));
            var spec = new CutsceneSpec("intro", new[]
            {
                new CameraShot("first", "a", 2f, fov: 40f, motion: new CameraShotMotion(CameraShotMotionKind.Dolly, 4f)),
                new CameraShot("second", "gone", 2f, fov: 70f, blend: new CameraBlend(CameraBlendKind.Linear, 1f)),
            });

            Evaluate(director, _halfOverlap);

            var playback = new CutscenePlayback(spec, LookUp, 1f);
            playback.Advance((float)_halfOverlap);
            AssertCameraMatches(playback);
        }

        [Test]
        public void WithNoAnchorAtAllTheCameraKeepsItsPose()
        {
            LogAssert.Expect(LogType.Warning, "[Cutscene] no CutsceneAnchor with id 'gone' for the timeline on '" + _directorName + "'; the clip is left out of the blend");
            var director = Director(Clip("gone", 40f), Clip("gone", 70f));

            Evaluate(director, 1d);

            AssertPosition(_cameraPosition);
            Assert.That(Quaternion.Angle(_camera.transform.rotation, _cameraRotation), Is.LessThan(0.01f));
            Assert.That(_camera.fieldOfView, Is.EqualTo(_cameraFov));
        }

        [Test]
        public void AnOrbitWithoutALookAtAnchorIsRefusedAndLeftOut()
        {
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex(@"^\[Cutscene\] the camera shot clip '.*' is left out of the blend: lookAtAnchorId must be set for an Orbit motion"));
            var director = Director(Clip("a", 40f), Clip("b", 70f, CameraShotMotionKind.Orbit, 90f));

            Evaluate(director, 3.5d);

            AssertPosition(_cameraPosition);
        }

        [Test]
        public void TheMixerBlendsByTheInputWeightsAndMixesTheShake()
        {
            var graph = PlayableGraph.Create("CameraShotMixerTests");
            try
            {
                var first = Clip("a", 40f, CameraShotMotionKind.Dolly, 4f, 0.2f);
                var second = Clip("b", 70f, CameraShotMotionKind.Pan, 40f, 0.6f, "a");
                first.SetTiming(_firstDuration - _overlap, 0d, 1d);
                second.SetTiming(_secondDuration, 0d, 1d);

                var mixerPlayable = ScriptPlayable<CameraShotMixer>.Create(graph, 2);
                var mixer = mixerPlayable.GetBehaviour();
                mixer.MotionScale = 0.5f;
                Connect(graph, mixerPlayable, 0, first, _halfOverlap - _firstStart, 0.25f);
                Connect(graph, mixerPlayable, 1, second, _halfOverlap - _secondStart, 0.75f);

                mixer.ProcessFrame(mixerPlayable, default, _camera);

                Assert.That(mixer.HasPose, Is.True);
                Assert.That(mixer.ShakeTrauma, Is.EqualTo(((0.2f * 0.25f) + (0.6f * 0.75f)) * 0.5f).Within(_tolerance));

                var firstPose = Pose(first.CreateShot((float)(_firstDuration - _overlap), out _), (float)(_halfOverlap - _firstStart), 0.5f);
                var secondPose = Pose(second.CreateShot((float)_secondDuration, out _), (float)(_halfOverlap - _secondStart), 0.5f);
                var expected = CameraPose.Lerp(firstPose, secondPose, 0.75f);
                AssertCameraMatches(expected);
                Assert.That(mixer.Current.Fov, Is.EqualTo(expected.Fov).Within(_tolerance));
            }
            finally
            {
                graph.Destroy();
            }
        }

        [Test]
        public void ALoneEasingClipBlendsFromTheCameraPose()
        {
            var graph = PlayableGraph.Create("CameraShotMixerTests");
            try
            {
                var clip = Clip("a", 40f);
                clip.SetTiming(1d, 0d, 1d);
                var mixerPlayable = ScriptPlayable<CameraShotMixer>.Create(graph, 1);
                Connect(graph, mixerPlayable, 0, clip, 0d, 0.5f);

                mixerPlayable.GetBehaviour().ProcessFrame(mixerPlayable, default, _camera);

                AssertPosition((_cameraPosition + _anchorAPosition) * 0.5f);
                Assert.That(_camera.fieldOfView, Is.EqualTo((_cameraFov + 40f) * 0.5f).Within(_tolerance));
            }
            finally
            {
                graph.Destroy();
            }
        }

        [Test]
        public void TheAccessibilityAndTheMotionScaleRefuseBadValues()
        {
            Assert.Throws<System.ArgumentNullException>(() => CameraShotTrack.Accessibility = null);

            var mixer = new CameraShotMixer();
            Assert.Throws<System.ArgumentOutOfRangeException>(() => mixer.MotionScale = 1.5f);
            Assert.Throws<System.ArgumentOutOfRangeException>(() => mixer.MotionScale = -0.1f);
        }

        [Test]
        public void TheTimingIsValidated()
        {
            var clip = Clip("a", 40f);

            Assert.Throws<System.ArgumentOutOfRangeException>(() => clip.SetTiming(-1d, 0d, 1d));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => clip.SetTiming(double.NaN, 0d, 1d));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => clip.SetTiming(1d, double.PositiveInfinity, 1d));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => clip.SetTiming(1d, 0d, 0d));

            var revision = clip.Revision;
            clip.SetTiming(1d, 0d, 1d);
            Assert.That(clip.Revision, Is.Not.EqualTo(revision));
            revision = clip.Revision;
            clip.SetTiming(1d, 0d, 1d);
            Assert.That(clip.Revision, Is.EqualTo(revision));
        }

        [Test]
        public void HoldIgnoresALeftOverAmount()
        {
            var clip = Clip("a", 40f, CameraShotMotionKind.Dolly, 4f);
            clip.Motion = CameraShotMotionKind.Hold;

            var shot = clip.CreateShot(1f, out var error);

            Assert.That(error, Is.Null);
            Assert.That(shot.Motion.Kind, Is.EqualTo(CameraShotMotionKind.Hold));
            Assert.That(shot.Motion.Amount, Is.EqualTo(0f));
        }

        private CutscenePlayback Playback(double seconds, float motionScale)
        {
            var playback = new CutscenePlayback(CutsceneJson.Parse(_json, "CameraShotMixerTests"), LookUp, motionScale);
            playback.Advance((float)seconds);
            return playback;
        }

        private PlayableDirector Director(CameraShotClip first, CameraShotClip second)
        {
            var timeline = ScriptableObject.CreateInstance<TimelineAsset>();
            _created.Add(timeline);
            var track = timeline.CreateTrack<CameraShotTrack>(null, "Camera");
            _created.Add(track);

            Place(track, first, _firstStart, _firstDuration);
            Place(track, second, _secondStart, _secondDuration);
            var clips = new List<TimelineClip>(track.GetClips());
            clips[0].blendOutDuration = _overlap;
            clips[1].blendInDuration = _overlap;

            var director = Create(_directorName).AddComponent<PlayableDirector>();
            director.playOnAwake = false;
            director.playableAsset = timeline;
            director.SetGenericBinding(track, _camera);
            director.RebuildGraph();
            return director;
        }

        private void Place(CameraShotTrack track, CameraShotClip asset, double start, double duration)
        {
            var clip = track.CreateClip<CameraShotClip>();
            _created.Add(clip.asset as Object);
            var placed = (CameraShotClip)clip.asset;
            placed.FromAnchorId = asset.FromAnchorId;
            placed.LookAtAnchorId = asset.LookAtAnchorId;
            placed.Fov = asset.Fov;
            placed.Motion = asset.Motion;
            placed.MotionAmount = asset.MotionAmount;
            placed.ShakeTrauma = asset.ShakeTrauma;
            clip.start = start;
            clip.duration = duration;
        }

        private CameraShotClip Clip(
            string fromAnchorId,
            float fov,
            CameraShotMotionKind motion = CameraShotMotionKind.Hold,
            float amount = 0f,
            float shakeTrauma = 0f,
            string lookAtAnchorId = "")
        {
            var clip = ScriptableObject.CreateInstance<CameraShotClip>();
            _created.Add(clip);
            clip.FromAnchorId = fromAnchorId;
            clip.LookAtAnchorId = lookAtAnchorId;
            clip.Fov = fov;
            clip.Motion = motion;
            clip.MotionAmount = amount;
            clip.ShakeTrauma = shakeTrauma;
            return clip;
        }

        private static void Connect(PlayableGraph graph, Playable mixer, int port, CameraShotClip clip, double localSeconds, float weight)
        {
            var input = clip.CreatePlayable(graph, null);
            input.SetTime(localSeconds);
            graph.Connect(input, 0, mixer, port);
            mixer.SetInputWeight(port, weight);
        }

        private static void Evaluate(PlayableDirector director, double seconds)
        {
            director.time = seconds;
            director.Evaluate();
        }

        private CameraPose Pose(CameraShot shot, float localSeconds, float motionScale)
        {
            Assert.That(shot, Is.Not.Null);
            Assert.That(CameraShotPose.TryEvaluate(shot, localSeconds, motionScale, LookUp, out var pose), Is.True);
            return pose;
        }

        private bool LookUp(string anchorId, out CutsceneAnchorPose pose)
        {
            if (anchorId != null && _anchors.TryGetValue(anchorId, out var anchor))
            {
                pose = anchor.Pose;
                return true;
            }

            pose = default;
            return false;
        }

        private void AssertCameraMatches(CutscenePlayback playback)
        {
            Assert.That(playback.HasPose, Is.True);
            AssertCameraMatches(playback.Current);
        }

        private void AssertCameraMatches(CameraPose expected)
        {
            AssertPosition(new Vector3(expected.Position.X, expected.Position.Y, expected.Position.Z));
            var rotation = new Quaternion(expected.Rotation.X, expected.Rotation.Y, expected.Rotation.Z, expected.Rotation.W);
            Assert.That(Quaternion.Angle(_camera.transform.rotation, rotation), Is.LessThan(0.01f));
            Assert.That(_camera.fieldOfView, Is.EqualTo(expected.Fov).Within(_tolerance));
        }

        private void AssertPosition(Vector3 expected)
        {
            var position = _camera.transform.position;
            Assert.That(position.x, Is.EqualTo(expected.x).Within(_tolerance));
            Assert.That(position.y, Is.EqualTo(expected.y).Within(_tolerance));
            Assert.That(position.z, Is.EqualTo(expected.z).Within(_tolerance));
        }

        private GameObject Create(string name)
        {
            var created = new GameObject(name);
            _created.Add(created);
            return created;
        }
    }
}
