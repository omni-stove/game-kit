using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class CameraShotPoseTests
    {
        private const float _tolerance = 1e-4f;
        private static readonly string[] _goneIds = { "gone" };

        private static readonly Dictionary<string, CutsceneAnchorPose> _anchors = new Dictionary<string, CutsceneAnchorPose>(StringComparer.Ordinal)
        {
            ["a"] = new CutsceneAnchorPose(Vector3.Zero, Quaternion.Identity),
            ["t"] = new CutsceneAnchorPose(new Vector3(10f, 0f, 0f), Quaternion.Identity),
        };

        [Test]
        public void TheDollyMovesInProportionToTheTimeIntoTheShot()
        {
            var shot = new CameraShot("dolly", "a", 2f, fov: 45f, motion: new CameraShotMotion(CameraShotMotionKind.Dolly, 4f));

            Assert.That(CameraShotPose.TryEvaluate(shot, 1f, 1f, LookUp, out var pose), Is.True);

            AssertPosition(new Vector3(0f, 0f, 2f), pose);
            Assert.That(pose.Fov, Is.EqualTo(45f));
        }

        [Test]
        public void TheMotionStopsAtTheEndOfTheShot()
        {
            var shot = new CameraShot("dolly", "a", 2f, motion: new CameraShotMotion(CameraShotMotionKind.Dolly, 4f));

            Assert.That(CameraShotPose.TryEvaluate(shot, 5f, 1f, LookUp, out var pose), Is.True);

            AssertPosition(new Vector3(0f, 0f, 4f), pose);
        }

        [Test]
        public void TheMotionScaleShortensTheMotion()
        {
            var shot = new CameraShot("dolly", "a", 2f, motion: new CameraShotMotion(CameraShotMotionKind.Dolly, 4f));

            Assert.That(CameraShotPose.TryEvaluate(shot, 1f, 0.5f, LookUp, out var pose), Is.True);

            AssertPosition(new Vector3(0f, 0f, 1f), pose);
        }

        [Test]
        public void ItLooksAtTheLookAtAnchor()
        {
            var shot = new CameraShot("look", "a", 1f, lookAtAnchorId: "t");

            Assert.That(CameraShotPose.TryEvaluate(shot, 0f, 1f, LookUp, out var pose), Is.True);

            var forward = pose.Forward;
            Assert.That(forward.X, Is.EqualTo(1f).Within(_tolerance));
            Assert.That(forward.Y, Is.EqualTo(0f).Within(_tolerance));
            Assert.That(forward.Z, Is.EqualTo(0f).Within(_tolerance));
        }

        [Test]
        public void AMissingAnchorGivesNoPoseAndIsCollected()
        {
            var missing = new HashSet<string>(StringComparer.Ordinal);

            Assert.That(CameraShotPose.TryEvaluate(new CameraShot("gone", "gone", 1f), 0f, 1f, LookUp, out _, missing), Is.False);
            Assert.That(CameraShotPose.TryEvaluate(new CameraShot("look", "a", 1f, lookAtAnchorId: "gone"), 0f, 1f, LookUp, out _, missing), Is.False);

            Assert.That(missing, Is.EquivalentTo(_goneIds));
        }

        [Test]
        public void ItMatchesThePlaybackAtTheSameTime()
        {
            var shot = new CameraShot("orbit", "a", 2f, lookAtAnchorId: "t", fov: 50f, motion: new CameraShotMotion(CameraShotMotionKind.Orbit, 90f));
            var playback = new CutscenePlayback(new CutsceneSpec("intro", new[] { shot }), LookUp, 0.5f);
            playback.Advance(1.5f);

            Assert.That(CameraShotPose.TryEvaluate(shot, 1.5f, 0.5f, LookUp, out var pose), Is.True);

            AssertPosition(playback.Current.Position, pose);
            Assert.That(pose.Fov, Is.EqualTo(playback.Current.Fov));
            Assert.That(Math.Abs(Quaternion.Dot(pose.Rotation, playback.Current.Rotation)), Is.EqualTo(1f).Within(_tolerance));
        }

        [Test]
        public void BadArgumentsAreRefused()
        {
            var shot = new CameraShot("hold", "a", 1f);

            Assert.Throws<ArgumentNullException>(() => CameraShotPose.TryEvaluate(null, 0f, 1f, LookUp, out _));
            Assert.Throws<ArgumentNullException>(() => CameraShotPose.TryEvaluate(shot, 0f, 1f, null, out _));
            Assert.Throws<ArgumentOutOfRangeException>(() => CameraShotPose.TryEvaluate(shot, float.NaN, 1f, LookUp, out _));
            Assert.Throws<ArgumentOutOfRangeException>(() => CameraShotPose.TryEvaluate(shot, 0f, 1.5f, LookUp, out _));
        }

        private static bool LookUp(string anchorId, out CutsceneAnchorPose pose)
        {
            return _anchors.TryGetValue(anchorId, out pose);
        }

        private static void AssertPosition(Vector3 expected, CameraPose pose)
        {
            Assert.That(pose.Position.X, Is.EqualTo(expected.X).Within(_tolerance));
            Assert.That(pose.Position.Y, Is.EqualTo(expected.Y).Within(_tolerance));
            Assert.That(pose.Position.Z, Is.EqualTo(expected.Z).Within(_tolerance));
        }
    }
}
