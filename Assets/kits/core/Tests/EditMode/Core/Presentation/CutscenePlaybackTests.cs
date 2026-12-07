using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class CutscenePlaybackTests
    {
        private const float _tolerance = 1e-4f;
        private static readonly string[] _lineA = { "line.a" };
        private static readonly string[] _lineB = { "line.b" };
        private static readonly string[] _goneIds = { "gone" };
        private static readonly string[] _at05 = { "at.0.5" };
        private static readonly string[] _at1 = { "at.1" };
        private static readonly string[] _at25 = { "at.2.5" };
        private static readonly string[] _at3 = { "at.3" };
        private static readonly string[] _at4 = { "at.4" };

        // sin 45° = cos 45°
        private const float _half = 0.70710678f;

        private static readonly Dictionary<string, CutsceneAnchorPose> _anchors = new Dictionary<string, CutsceneAnchorPose>(StringComparer.Ordinal)
        {
            ["a"] = new CutsceneAnchorPose(Vector3.Zero, Quaternion.Identity),
            ["b"] = new CutsceneAnchorPose(new Vector3(10f, 0f, 0f), Quaternion.Identity),
            ["t"] = new CutsceneAnchorPose(new Vector3(0f, 0f, 10f), Quaternion.Identity),
        };

        [Test]
        public void HalfwayThroughTheBlendIsBetweenTheTwoShots()
        {
            var playback = Play(Spec(
                new CameraShot("first", "a", 1f, fov: 40f),
                new CameraShot("second", "b", 2f, fov: 60f, blend: new CameraBlend(CameraBlendKind.Linear, 1f))));

            Assert.That(playback.CurrentShotId, Is.EqualTo("first"));
            AssertPosition(Vector3.Zero, playback.Current);
            Assert.That(playback.Current.Fov, Is.EqualTo(40f));

            playback.Advance(1f);
            Assert.That(playback.CurrentShotId, Is.EqualTo("second"));
            Assert.That(playback.IsBlending, Is.True);
            AssertPosition(Vector3.Zero, playback.Current);
            Assert.That(playback.Current.Fov, Is.EqualTo(40f).Within(_tolerance));

            playback.Advance(0.5f);
            Assert.That(playback.CurrentShotId, Is.EqualTo("second"));
            Assert.That(playback.IsBlending, Is.True);
            AssertPosition(new Vector3(5f, 0f, 0f), playback.Current);
            AssertForward(Vector3.UnitZ, playback.Current);
            Assert.That(playback.Current.Fov, Is.EqualTo(50f).Within(_tolerance));

            playback.Advance(0.5f);
            Assert.That(playback.IsBlending, Is.False);
            AssertPosition(new Vector3(10f, 0f, 0f), playback.Current);
            Assert.That(playback.Current.Fov, Is.EqualTo(60f).Within(_tolerance));
            Assert.That(playback.IsFinished, Is.False);

            Assert.That(playback.Skip(), Is.True);
            Assert.That(playback.IsFinished, Is.True);
            Assert.That(playback.WasSkipped, Is.True);
            Assert.That(playback.ElapsedSeconds, Is.EqualTo(3f));
            AssertPosition(new Vector3(10f, 0f, 0f), playback.Current);
        }

        [Test]
        public void TheBlendTurnsHalfway()
        {
            var playback = Play(Spec(
                new CameraShot("first", "a", 1f),
                new CameraShot("second", "a", 2f, lookAtAnchorId: "b", blend: new CameraBlend(CameraBlendKind.Linear, 1f))));

            playback.Advance(1.5f);

            // 前は +Z、後は b (+X) を見るので、中間は 45° 回った向き。
            AssertForward(new Vector3(_half, 0f, _half), playback.Current);

            playback.Advance(0.5f);
            AssertForward(Vector3.UnitX, playback.Current);
        }

        [Test]
        public void EaseInOutMovesSlowlyAtFirst()
        {
            var playback = Play(Spec(
                new CameraShot("first", "a", 1f),
                new CameraShot("second", "b", 2f, blend: new CameraBlend(CameraBlendKind.EaseInOut, 1f))));

            playback.Advance(1.25f);

            // 0.25 * 0.25 * (3 - 2 * 0.25) = 0.15625 なので 10 * 0.15625。
            AssertPosition(new Vector3(1.5625f, 0f, 0f), playback.Current);
        }

        [Test]
        public void ACutJumpsToTheNextShot()
        {
            var playback = Play(Spec(new CameraShot("first", "a", 1f), new CameraShot("second", "b", 2f)));

            playback.Advance(1f);

            Assert.That(playback.IsBlending, Is.False);
            AssertPosition(new Vector3(10f, 0f, 0f), playback.Current);
        }

        [Test]
        public void TheFirstShotIgnoresItsBlend()
        {
            var playback = Play(Spec(new CameraShot("first", "b", 2f, blend: new CameraBlend(CameraBlendKind.Linear, 1f))));

            playback.Advance(0.5f);

            Assert.That(playback.IsBlending, Is.False);
            AssertPosition(new Vector3(10f, 0f, 0f), playback.Current);
        }

        [Test]
        public void DollyMovesAlongTheAnchorFacing()
        {
            var shot = new CameraShot("push", "a", 2f, motion: new CameraShotMotion(CameraShotMotionKind.Dolly, 4f));

            var full = Play(Spec(shot));
            full.Advance(1f);
            AssertPosition(new Vector3(0f, 0f, 2f), full.Current);
            AssertForward(Vector3.UnitZ, full.Current);

            var reduced = Play(Spec(shot), 0.5f);
            reduced.Advance(1f);
            AssertPosition(new Vector3(0f, 0f, 1f), reduced.Current);
        }

        [Test]
        public void DollyMovesTowardTheLookAtAnchor()
        {
            var playback = Play(Spec(new CameraShot("push", "a", 2f, lookAtAnchorId: "b", motion: new CameraShotMotion(CameraShotMotionKind.Dolly, 4f))));

            playback.Advance(1f);

            AssertPosition(new Vector3(2f, 0f, 0f), playback.Current);
            AssertForward(Vector3.UnitX, playback.Current);
        }

        [Test]
        public void OrbitCirclesTheLookAtAnchor()
        {
            var playback = Play(Spec(new CameraShot("circle", "a", 1f, lookAtAnchorId: "t", motion: new CameraShotMotion(CameraShotMotionKind.Orbit, 90f))));

            playback.Advance(0.5f);

            // t (0, 0, 10) から見た a は (0, 0, -10)。上の軸で 45° 回すと (-10 sin 45°, 0, -10 cos 45°)。
            AssertPosition(new Vector3(-10f * _half, 0f, 10f - (10f * _half)), playback.Current);
            AssertForward(new Vector3(_half, 0f, _half), playback.Current);

            playback.Advance(0.5f);
            Assert.That(playback.IsFinished, Is.True);
            AssertPosition(new Vector3(-10f, 0f, 10f), playback.Current);
            AssertForward(Vector3.UnitX, playback.Current);
        }

        [Test]
        public void PanTurnsInPlaceAndReducedMotionTurnsLess()
        {
            var shot = new CameraShot("look", "a", 2f, motion: new CameraShotMotion(CameraShotMotionKind.Pan, 90f));

            var full = Play(Spec(shot));
            full.Advance(1f);
            AssertPosition(Vector3.Zero, full.Current);
            AssertForward(new Vector3(_half, 0f, _half), full.Current);

            // 90 * 0.5 * 0.5 = 22.5°
            var reduced = Play(Spec(shot), 0.5f);
            reduced.Advance(1f);
            AssertForward(new Vector3(0.38268343f, 0f, 0.92387953f), reduced.Current);

            var still = Play(Spec(shot), 0f);
            still.Advance(1f);
            AssertForward(Vector3.UnitZ, still.Current);
        }

        [Test]
        public void ShakeFollowsTheShotAndIsScaledByReducedMotion()
        {
            var spec = Spec(
                new CameraShot("calm", "a", 1f),
                new CameraShot("quake", "a", 2f, blend: new CameraBlend(CameraBlendKind.Linear, 1f), shakeTrauma: 0.8f));

            var full = Play(spec);
            Assert.That(full.ShakeTrauma, Is.EqualTo(0f));
            full.Advance(1.5f);
            Assert.That(full.ShakeTrauma, Is.EqualTo(0.4f).Within(_tolerance));
            full.Advance(0.5f);
            Assert.That(full.ShakeTrauma, Is.EqualTo(0.8f).Within(_tolerance));

            var reduced = Play(spec, 0.5f);
            reduced.Advance(1.5f);
            Assert.That(reduced.ShakeTrauma, Is.EqualTo(0.2f).Within(_tolerance));
            reduced.Advance(0.5f);
            Assert.That(reduced.ShakeTrauma, Is.EqualTo(0.4f).Within(_tolerance));
        }

        [Test]
        public void SkipWaitsForTheUnskippableSeconds()
        {
            var playback = Play(new CutsceneSpec("intro", new[] { new CameraShot("only", "a", 3f) }, unskippableSeconds: 1f));

            playback.Advance(0.5f);
            Assert.That(playback.CanSkip, Is.False);
            Assert.That(playback.Skip(), Is.False);
            Assert.That(playback.IsFinished, Is.False);

            playback.Advance(0.5f);
            Assert.That(playback.CanSkip, Is.True);
            Assert.That(playback.Skip(), Is.True);
            Assert.That(playback.IsFinished, Is.True);
            Assert.That(playback.CanSkip, Is.False);
            Assert.That(playback.Skip(), Is.False);
        }

        [Test]
        public void AnUnskippableCutsceneIgnoresSkip()
        {
            var playback = Play(new CutsceneSpec("intro", new[] { new CameraShot("only", "a", 3f) }, skippable: false, unskippableSeconds: 0f));

            playback.Advance(2f);

            Assert.That(playback.Skip(), Is.False);
            Assert.That(playback.IsFinished, Is.False);
            Assert.That(playback.WasSkipped, Is.False);
        }

        [Test]
        public void ItFinishesAtTheEndOfTheLastShot()
        {
            var playback = Play(Spec(new CameraShot("first", "a", 1f), new CameraShot("second", "b", 2f)));

            playback.Advance(2.5f);
            Assert.That(playback.IsFinished, Is.False);

            playback.Advance(10f);
            Assert.That(playback.IsFinished, Is.True);
            Assert.That(playback.WasSkipped, Is.False);
            Assert.That(playback.ElapsedSeconds, Is.EqualTo(3f));
            Assert.That(playback.ShotIndex, Is.EqualTo(1));
            Assert.That(playback.CurrentShotId, Is.EqualTo("second"));

            playback.Advance(1f);
            Assert.That(playback.ElapsedSeconds, Is.EqualTo(3f));
        }

        [Test]
        public void SubtitlesComeDueAtTheirTime()
        {
            var spec = new CutsceneSpec(
                "intro",
                new[] { new CameraShot("only", "a", 3f) },
                unskippableSeconds: 0f,
                subtitles: new[] { new CutsceneSubtitle("line.b", 1.5f), new CutsceneSubtitle("line.a", 0f) });
            var playback = Play(spec);

            Assert.That(playback.DueSubtitles, Is.Empty);

            playback.Advance(0f);
            Assert.That(KeysOf(playback.DueSubtitles), Is.EqualTo(_lineA));

            playback.Advance(1f);
            Assert.That(playback.DueSubtitles, Is.Empty);

            playback.Advance(1f);
            Assert.That(KeysOf(playback.DueSubtitles), Is.EqualTo(_lineB));

            var skipped = Play(spec);
            Assert.That(skipped.Skip(), Is.True);
            Assert.That(skipped.DueSubtitles, Is.Empty);
            skipped.Advance(1f);
            Assert.That(skipped.DueSubtitles, Is.Empty);
        }

        [Test]
        public void AMissingAnchorKeepsTheLastPose()
        {
            var playback = Play(Spec(new CameraShot("first", "a", 1f, fov: 40f), new CameraShot("second", "gone", 2f, fov: 70f)));

            Assert.That(playback.MissingAnchorIds, Is.Empty);

            playback.Advance(1.5f);

            Assert.That(playback.CurrentShotId, Is.EqualTo("second"));
            AssertPosition(Vector3.Zero, playback.Current);
            Assert.That(playback.Current.Fov, Is.EqualTo(40f));
            Assert.That(playback.MissingAnchorIds, Is.EquivalentTo(_goneIds));
        }

        [Test]
        public void HasPoseStaysFalseUntilAnAnchorIsResolved()
        {
            var missing = Play(Spec(new CameraShot("first", "gone", 1f), new CameraShot("second", "a", 1f)));

            Assert.That(missing.HasPose, Is.False);

            missing.Advance(1.5f);

            Assert.That(missing.HasPose, Is.True);
            Assert.That(Play(Spec(new CameraShot("only", "a", 1f))).HasPose, Is.True);
        }

        [Test]
        public void BadArgumentsAreRefused()
        {
            var spec = Spec(new CameraShot("only", "a", 1f));

            Assert.Throws<ArgumentNullException>(() => new CutscenePlayback(null, Lookup));
            Assert.Throws<ArgumentNullException>(() => new CutscenePlayback(spec, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CutscenePlayback(spec, Lookup, 1.5f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CutscenePlayback(spec, Lookup, float.NaN));

            var playback = Play(spec);
            Assert.Throws<ArgumentOutOfRangeException>(() => playback.Advance(-0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => playback.Advance(float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => playback.Advance(float.PositiveInfinity));
        }

        [Test]
        public void TheWholeCutsceneIsTheDefaultRange()
        {
            var playback = Play(ThreeShots());

            Assert.That(playback.FirstShotIndex, Is.EqualTo(0));
            Assert.That(playback.LastShotIndex, Is.EqualTo(2));
            Assert.That(playback.StartSeconds, Is.EqualTo(0f));
            Assert.That(playback.DurationSeconds, Is.EqualTo(4f));
        }

        [Test]
        public void ARangePlaysOnlyItsShots()
        {
            var playback = new CutscenePlayback(ThreeShots(), Lookup, fromShotId: "second", toShotId: "second");

            Assert.That(playback.FirstShotIndex, Is.EqualTo(1));
            Assert.That(playback.LastShotIndex, Is.EqualTo(1));
            Assert.That(playback.StartSeconds, Is.EqualTo(1f));
            Assert.That(playback.DurationSeconds, Is.EqualTo(2f));
            Assert.That(playback.ElapsedSeconds, Is.EqualTo(0f));
            Assert.That(playback.ShotIndex, Is.EqualTo(1));
            Assert.That(playback.CurrentShotId, Is.EqualTo("second"));
            AssertPosition(new Vector3(10f, 0f, 0f), playback.Current);
            Assert.That(playback.Current.Fov, Is.EqualTo(70f));

            playback.Advance(1.5f);
            Assert.That(playback.IsFinished, Is.False);
            Assert.That(playback.CurrentShotId, Is.EqualTo("second"));

            playback.Advance(1f);
            Assert.That(playback.IsFinished, Is.True);
            Assert.That(playback.ElapsedSeconds, Is.EqualTo(2f));
            Assert.That(playback.CurrentShotId, Is.EqualTo("second"));
            AssertPosition(new Vector3(10f, 0f, 0f), playback.Current);
        }

        [Test]
        public void ARangeLeftOpenRunsToTheEndOrFromTheStart()
        {
            var tail = new CutscenePlayback(ThreeShots(), Lookup, fromShotId: "second");
            Assert.That(tail.LastShotIndex, Is.EqualTo(2));
            Assert.That(tail.DurationSeconds, Is.EqualTo(3f));
            tail.Advance(2f);
            Assert.That(tail.CurrentShotId, Is.EqualTo("third"));

            var head = new CutscenePlayback(ThreeShots(), Lookup, toShotId: "second");
            Assert.That(head.FirstShotIndex, Is.EqualTo(0));
            Assert.That(head.DurationSeconds, Is.EqualTo(3f));
            head.Advance(5f);
            Assert.That(head.IsFinished, Is.True);
            Assert.That(head.CurrentShotId, Is.EqualTo("second"));
        }

        [Test]
        public void TheFirstShotOfARangeDoesNotBlendFromTheShotBeforeIt()
        {
            var spec = Spec(
                new CameraShot("first", "a", 1f),
                new CameraShot("second", "b", 2f, blend: new CameraBlend(CameraBlendKind.Linear, 1f), shakeTrauma: 0.6f));

            var playback = new CutscenePlayback(spec, Lookup, fromShotId: "second");

            Assert.That(playback.IsBlending, Is.False);
            AssertPosition(new Vector3(10f, 0f, 0f), playback.Current);
            Assert.That(playback.ShakeTrauma, Is.EqualTo(0.6f).Within(_tolerance));
        }

        [Test]
        public void ARangeSendsOnlyTheSubtitlesOfItsShots()
        {
            // 境目ちょうどの字幕は後ろのショットのもの。カットの終わりちょうどの字幕は最後のショットのもの。
            var spec = new CutsceneSpec(
                "test",
                ThreeShots().Shots,
                unskippableSeconds: 0f,
                subtitles: new[]
                {
                    new CutsceneSubtitle("at.0.5", 0.5f),
                    new CutsceneSubtitle("at.1", 1f),
                    new CutsceneSubtitle("at.2.5", 2.5f),
                    new CutsceneSubtitle("at.3", 3f),
                    new CutsceneSubtitle("at.4", 4f),
                });

            var middle = new CutscenePlayback(spec, Lookup, fromShotId: "second", toShotId: "second");
            middle.Advance(0f);
            Assert.That(KeysOf(middle.DueSubtitles), Is.EqualTo(_at1));
            middle.Advance(1f);
            Assert.That(middle.DueSubtitles, Is.Empty);
            middle.Advance(0.5f);
            Assert.That(KeysOf(middle.DueSubtitles), Is.EqualTo(_at25));
            middle.Advance(5f);
            Assert.That(middle.IsFinished, Is.True);
            Assert.That(middle.DueSubtitles, Is.Empty);

            var last = new CutscenePlayback(spec, Lookup, fromShotId: "third");
            last.Advance(0f);
            Assert.That(KeysOf(last.DueSubtitles), Is.EqualTo(_at3));
            last.Advance(1f);
            Assert.That(KeysOf(last.DueSubtitles), Is.EqualTo(_at4));

            var first = new CutscenePlayback(spec, Lookup, toShotId: "first");
            first.Advance(1f);
            Assert.That(KeysOf(first.DueSubtitles), Is.EqualTo(_at05));
            Assert.That(first.IsFinished, Is.True);
        }

        [Test]
        public void ABadRangeIsRefused()
        {
            var spec = ThreeShots();

            var unknownFrom = Assert.Throws<ArgumentException>(() => new CutscenePlayback(spec, Lookup, fromShotId: "missing"));
            Assert.That(unknownFrom.ParamName, Is.EqualTo("fromShotId"));

            var unknownTo = Assert.Throws<ArgumentException>(() => new CutscenePlayback(spec, Lookup, toShotId: "Second"));
            Assert.That(unknownTo.ParamName, Is.EqualTo("toShotId"));

            var reversed = Assert.Throws<ArgumentException>(() => new CutscenePlayback(spec, Lookup, fromShotId: "third", toShotId: "first"));
            Assert.That(reversed.ParamName, Is.EqualTo("toShotId"));
        }

        [Test]
        public void AStartPoseBlendsIntoTheFirstShotWithItsBlend()
        {
            var spec = Spec(new CameraShot("only", "b", 2f, blend: new CameraBlend(CameraBlendKind.Linear, 1f), shakeTrauma: 0.8f));
            var start = new CameraPose(new Vector3(0f, 0f, -10f), Quaternion.Identity, 30f);

            var playback = new CutscenePlayback(spec, Lookup, startPose: start);

            Assert.That(playback.HasPose, Is.True);
            Assert.That(playback.IsBlending, Is.True);
            AssertPosition(new Vector3(0f, 0f, -10f), playback.Current);
            Assert.That(playback.Current.Fov, Is.EqualTo(30f).Within(_tolerance));
            Assert.That(playback.ShakeTrauma, Is.EqualTo(0f).Within(_tolerance));

            playback.Advance(0.5f);
            AssertPosition(new Vector3(5f, 0f, -5f), playback.Current);
            Assert.That(playback.Current.Fov, Is.EqualTo(45f).Within(_tolerance));
            Assert.That(playback.ShakeTrauma, Is.EqualTo(0.4f).Within(_tolerance));

            playback.Advance(0.5f);
            Assert.That(playback.IsBlending, Is.False);
            AssertPosition(new Vector3(10f, 0f, 0f), playback.Current);
            Assert.That(playback.Current.Fov, Is.EqualTo(60f).Within(_tolerance));
            Assert.That(playback.ShakeTrauma, Is.EqualTo(0.8f).Within(_tolerance));
        }

        [Test]
        public void AStartPoseBlendsIntoTheFirstShotOfARange()
        {
            var spec = Spec(
                new CameraShot("first", "a", 1f),
                new CameraShot("second", "b", 2f, blend: new CameraBlend(CameraBlendKind.Linear, 1f)));
            var start = new CameraPose(new Vector3(0f, 0f, -10f), Quaternion.Identity, 60f);

            var playback = new CutscenePlayback(spec, Lookup, fromShotId: "second", startPose: start);
            playback.Advance(0.5f);

            AssertPosition(new Vector3(5f, 0f, -5f), playback.Current);
        }

        [Test]
        public void AStartPoseIsCutAwayFromWhenTheShotCuts()
        {
            var start = new CameraPose(new Vector3(0f, 0f, -10f), Quaternion.Identity, 30f);

            var playback = new CutscenePlayback(Spec(new CameraShot("only", "b", 2f, fov: 70f)), Lookup, startPose: start);

            Assert.That(playback.IsBlending, Is.False);
            AssertPosition(new Vector3(10f, 0f, 0f), playback.Current);
            Assert.That(playback.Current.Fov, Is.EqualTo(70f));
        }

        [Test]
        public void AStartPoseIsHeldWhileTheFirstAnchorIsMissing()
        {
            var start = new CameraPose(new Vector3(0f, 0f, -10f), Quaternion.Identity, 30f);
            var spec = Spec(new CameraShot("only", "gone", 2f, blend: new CameraBlend(CameraBlendKind.Linear, 1f)));

            var playback = new CutscenePlayback(spec, Lookup, startPose: start);
            playback.Advance(0.5f);

            Assert.That(playback.HasPose, Is.True);
            AssertPosition(new Vector3(0f, 0f, -10f), playback.Current);
            Assert.That(playback.MissingAnchorIds, Is.EquivalentTo(_goneIds));
        }

        [Test]
        public void FastForwardEndsAtTheLastPoseEvenWhenSkipIsRefused()
        {
            var spec = new CutsceneSpec(
                "test",
                ThreeShots().Shots,
                skippable: false,
                unskippableSeconds: 4f,
                subtitles: new[] { new CutsceneSubtitle("line.a", 0f), new CutsceneSubtitle("line.b", 3f) });
            var playback = Play(spec);
            playback.Advance(0f);
            Assert.That(KeysOf(playback.DueSubtitles), Is.EqualTo(_lineA));

            Assert.That(playback.Skip(), Is.False);
            Assert.That(playback.FastForward(), Is.True);

            Assert.That(playback.IsFinished, Is.True);
            Assert.That(playback.WasSkipped, Is.False);
            Assert.That(playback.WasFastForwarded, Is.True);
            Assert.That(playback.ElapsedSeconds, Is.EqualTo(4f));
            Assert.That(playback.CurrentShotId, Is.EqualTo("third"));
            AssertPosition(new Vector3(0f, 0f, 10f), playback.Current);
            Assert.That(playback.DueSubtitles, Is.Empty);

            playback.Advance(1f);
            Assert.That(playback.DueSubtitles, Is.Empty);
            Assert.That(playback.FastForward(), Is.False);
        }

        [Test]
        public void FastForwardStopsAtTheEndOfTheRange()
        {
            var playback = new CutscenePlayback(ThreeShots(), Lookup, toShotId: "second");

            Assert.That(playback.FastForward(), Is.True);

            Assert.That(playback.ElapsedSeconds, Is.EqualTo(3f));
            Assert.That(playback.CurrentShotId, Is.EqualTo("second"));
            AssertPosition(new Vector3(10f, 0f, 0f), playback.Current);
        }

        [Test]
        public void ASkippedPlaybackIsNotFastForwarded()
        {
            var playback = Play(ThreeShots());

            Assert.That(playback.Skip(), Is.True);

            Assert.That(playback.WasSkipped, Is.True);
            Assert.That(playback.WasFastForwarded, Is.False);
            Assert.That(playback.FastForward(), Is.False);
        }

        [Test]
        public void TheShotEndPoseIsWhereThatShotStops()
        {
            var spec = Spec(
                new CameraShot("first", "b", 1f),
                new CameraShot("push", "a", 2f, motion: new CameraShotMotion(CameraShotMotionKind.Dolly, 4f), blend: new CameraBlend(CameraBlendKind.Linear, 1f), fov: 35f),
                new CameraShot("after", "t", 1f));

            Assert.That(CutscenePlayback.TryShotEndPose(spec, "push", Lookup, out var pose), Is.True);
            AssertPosition(new Vector3(0f, 0f, 4f), pose);
            AssertForward(Vector3.UnitZ, pose);
            Assert.That(pose.Fov, Is.EqualTo(35f));

            Assert.That(CutscenePlayback.TryShotEndPose(spec, "push", Lookup, out var reduced, 0.5f), Is.True);
            AssertPosition(new Vector3(0f, 0f, 2f), reduced);

            // 再生してそのショットで終えたときの姿勢と同じ。
            var played = new CutscenePlayback(spec, Lookup, toShotId: "push");
            played.Advance(3f);
            AssertPosition(pose.Position, played.Current);
        }

        [Test]
        public void TheShotEndPoseIsNotFoundWithoutItsAnchor()
        {
            var spec = Spec(new CameraShot("first", "a", 1f), new CameraShot("lost", "gone", 1f));
            var missing = new HashSet<string>(StringComparer.Ordinal);

            Assert.That(CutscenePlayback.TryShotEndPose(spec, "lost", Lookup, out _, missingAnchorIds: missing), Is.False);
            Assert.That(missing, Is.EquivalentTo(_goneIds));
        }

        [Test]
        public void TheShotEndPoseRefusesBadArguments()
        {
            var spec = ThreeShots();

            Assert.Throws<ArgumentNullException>(() => CutscenePlayback.TryShotEndPose(null, "first", Lookup, out _));
            Assert.Throws<ArgumentNullException>(() => CutscenePlayback.TryShotEndPose(spec, null, Lookup, out _));
            Assert.Throws<ArgumentNullException>(() => CutscenePlayback.TryShotEndPose(spec, "first", null, out _));
            Assert.Throws<ArgumentOutOfRangeException>(() => CutscenePlayback.TryShotEndPose(spec, "first", Lookup, out _, 2f));

            var unknown = Assert.Throws<ArgumentException>(() => CutscenePlayback.TryShotEndPose(spec, "missing", Lookup, out _));
            Assert.That(unknown.ParamName, Is.EqualTo("shotId"));
        }

        [Test]
        public void LookRotationPutsForwardOnTheGivenDirection()
        {
            AssertForward(Vector3.UnitZ, new CameraPose(Vector3.Zero, CutscenePlayback.LookRotation(new Vector3(0f, 0f, 5f)), 60f));
            AssertForward(Vector3.UnitX, new CameraPose(Vector3.Zero, CutscenePlayback.LookRotation(new Vector3(3f, 0f, 0f)), 60f));
            AssertForward(-Vector3.UnitZ, new CameraPose(Vector3.Zero, CutscenePlayback.LookRotation(new Vector3(0f, 0f, -1f)), 60f));
            AssertForward(Vector3.UnitY, new CameraPose(Vector3.Zero, CutscenePlayback.LookRotation(Vector3.UnitY), 60f));

            // 上の軸は世界の +Y に沿わせるので、水平に見る向きは傾かない。
            var level = CutscenePlayback.LookRotation(new Vector3(1f, 0f, 1f));
            AssertVector(Vector3.UnitY, Vector3.Transform(Vector3.UnitY, level));

            Assert.Throws<ArgumentOutOfRangeException>(() => CutscenePlayback.LookRotation(Vector3.Zero));
            Assert.Throws<ArgumentOutOfRangeException>(() => CutscenePlayback.LookRotation(new Vector3(float.NaN, 0f, 0f)));
        }

        private static bool Lookup(string anchorId, out CutsceneAnchorPose pose)
        {
            return _anchors.TryGetValue(anchorId, out pose);
        }

        private static CutsceneSpec Spec(params CameraShot[] shots)
        {
            return new CutsceneSpec("test", shots, unskippableSeconds: 0f);
        }

        private static CutsceneSpec ThreeShots()
        {
            return Spec(
                new CameraShot("first", "a", 1f, fov: 40f),
                new CameraShot("second", "b", 2f, fov: 70f),
                new CameraShot("third", "t", 1f));
        }

        private static CutscenePlayback Play(CutsceneSpec spec, float motionScale = 1f)
        {
            return new CutscenePlayback(spec, Lookup, motionScale);
        }

        private static string[] KeysOf(IReadOnlyList<CutsceneSubtitle> subtitles)
        {
            var keys = new string[subtitles.Count];
            for (var i = 0; i < keys.Length; i++)
            {
                keys[i] = subtitles[i].TextKey;
            }

            return keys;
        }

        private static void AssertPosition(Vector3 expected, CameraPose pose)
        {
            AssertVector(expected, pose.Position);
        }

        private static void AssertForward(Vector3 expected, CameraPose pose)
        {
            AssertVector(expected, pose.Forward);
        }

        private static void AssertVector(Vector3 expected, Vector3 actual)
        {
            Assert.That(actual.X, Is.EqualTo(expected.X).Within(_tolerance), "x of " + actual);
            Assert.That(actual.Y, Is.EqualTo(expected.Y).Within(_tolerance), "y of " + actual);
            Assert.That(actual.Z, Is.EqualTo(expected.Z).Within(_tolerance), "z of " + actual);
        }
    }
}
