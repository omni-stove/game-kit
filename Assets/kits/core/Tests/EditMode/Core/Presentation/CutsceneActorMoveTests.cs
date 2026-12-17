using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class CutsceneActorMoveTests
    {
        private const float _tolerance = 1e-4f;

        private static readonly string[] _heroThenRival = { "hero", "rival" };
        private static readonly string[] _goneOnly = { "gone" };
        private static readonly string[] _ghostOnly = { "ghost" };

        // sin 45° = cos 45°
        private const float _half = 0.70710678f;

        private static readonly Dictionary<string, CutsceneAnchorPose> _anchors = new Dictionary<string, CutsceneAnchorPose>(StringComparer.Ordinal)
        {
            ["cam"] = new CutsceneAnchorPose(new Vector3(0f, 0f, -10f), Quaternion.Identity),
            ["door"] = new CutsceneAnchorPose(new Vector3(10f, 0f, 0f), Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI * 0.5f)),
            ["gate"] = new CutsceneAnchorPose(new Vector3(10f, 0f, 10f), Quaternion.Identity),
        };

        private static readonly CutsceneAnchorPose _origin = new CutsceneAnchorPose(Vector3.Zero, Quaternion.Identity);

        [Test]
        public void TheActorWalksToTheAnchorOverItsSeconds()
        {
            var spec = Spec(new CutsceneActorMove("hero", "door", 1f, 2f));

            Assert.That(CutsceneActorPoses.TryPoseAt(spec, "hero", 0.5f, _origin, Lookup, out _), Is.False);

            Assert.That(CutsceneActorPoses.TryPoseAt(spec, "hero", 2f, _origin, Lookup, out var halfway), Is.True);
            AssertVector(new Vector3(5f, 0f, 0f), halfway.Position);

            // 前は +Z、行き先は +X を向くので、中間は 45° 回った向き。
            AssertVector(new Vector3(_half, 0f, _half), Vector3.Transform(Vector3.UnitZ, halfway.Rotation));

            Assert.That(CutsceneActorPoses.TryPoseAt(spec, "hero", 3f, _origin, Lookup, out var end), Is.True);
            AssertVector(new Vector3(10f, 0f, 0f), end.Position);
            AssertVector(Vector3.UnitX, Vector3.Transform(Vector3.UnitZ, end.Rotation));
        }

        [Test]
        public void TheNextMoveStartsFromTheEndOfThePreviousOne()
        {
            var spec = Spec(new CutsceneActorMove("hero", "door", 0f, 1f), new CutsceneActorMove("hero", "gate", 2f, 2f));

            // 2 つ目の移動の始まりは、始まりの姿勢でなく 1 つ目の行き先 (10, 0, 0) から数える。
            Assert.That(CutsceneActorPoses.TryPoseAt(spec, "hero", 3f, _origin, Lookup, out var pose), Is.True);
            AssertVector(new Vector3(10f, 0f, 5f), pose.Position);

            Assert.That(CutsceneActorPoses.TryPoseAt(spec, "hero", 1.5f, _origin, Lookup, out var between), Is.True);
            AssertVector(new Vector3(10f, 0f, 0f), between.Position);
        }

        [Test]
        public void AMoveInProgressAtTheStartContinuesFromTheStartPose()
        {
            var spec = Spec(new CutsceneActorMove("hero", "door", 1f, 2f));
            var atTwo = new CutsceneAnchorPose(new Vector3(5f, 0f, 0f), Quaternion.Identity);

            // 時刻 2 に (5, 0, 0) に居る役者は、時刻 2.5 に進み 0.75 の (7.5, 0, 0) へ向かう途中に居て、飛ばない。
            Assert.That(CutsceneActorPoses.TryPoseAt(spec, "hero", 2f, atTwo, Lookup, out var same, null, 2f), Is.True);
            AssertVector(new Vector3(5f, 0f, 0f), same.Position);

            Assert.That(CutsceneActorPoses.TryPoseAt(spec, "hero", 2.5f, atTwo, Lookup, out var next, null, 2f), Is.True);
            AssertVector(new Vector3(7.5f, 0f, 0f), next.Position);

            Assert.That(CutsceneActorPoses.TryPoseAt(spec, "hero", 3f, atTwo, Lookup, out var end, null, 2f), Is.True);
            AssertVector(new Vector3(10f, 0f, 0f), end.Position);
        }

        [Test]
        public void AZeroSecondMovePlacesTheActorAtOnce()
        {
            var spec = Spec(new CutsceneActorMove("hero", "door", 1f, 0f));

            Assert.That(CutsceneActorPoses.TryPoseAt(spec, "hero", 1f, _origin, Lookup, out var pose), Is.True);
            AssertVector(new Vector3(10f, 0f, 0f), pose.Position);
        }

        [Test]
        public void AMissingAnchorStopsTheActorBeforeThatMove()
        {
            var spec = Spec(new CutsceneActorMove("hero", "door", 0f, 1f), new CutsceneActorMove("hero", "gone", 1f, 1f));
            var missing = new List<string>();

            Assert.That(CutsceneActorPoses.TryPoseAt(spec, "hero", 4f, _origin, Lookup, out var pose, missing), Is.True);
            AssertVector(new Vector3(10f, 0f, 0f), pose.Position);
            Assert.That(missing, Is.EqualTo(_goneOnly));
        }

        [Test]
        public void TheHelpersReadTheSpec()
        {
            var spec = Spec(
                new CutsceneActorMove("rival", "gate", 1f, 1f),
                new CutsceneActorMove("hero", "door", 0f, 1f),
                new CutsceneActorMove("hero", "gate", 2f, 1f));

            Assert.That(CutsceneActorPoses.ActorIds(spec), Is.EqualTo(_heroThenRival));
            Assert.That(CutsceneActorPoses.IsSettled(spec, "hero", 2.9f), Is.False);
            Assert.That(CutsceneActorPoses.IsSettled(spec, "hero", 3f), Is.True);
            Assert.That(CutsceneActorPoses.IsSettled(spec, "nobody", 0f), Is.True);

            Assert.That(CutsceneActorPoses.ShotEndSeconds(spec, "first"), Is.EqualTo(2f));
            Assert.That(CutsceneActorPoses.ShotEndSeconds(spec, "second"), Is.EqualTo(4f));
            Assert.That(CutsceneActorPoses.ShotEndSeconds(spec, null), Is.EqualTo(4f));
            Assert.Throws<ArgumentException>(() => CutsceneActorPoses.ShotEndSeconds(spec, "third"));
            Assert.Throws<ArgumentNullException>(() => CutsceneActorPoses.ActorIds(null));
        }

        [Test]
        public void ThePlaybackMovesTheActorAsItAdvances()
        {
            var actors = new FakeActors();
            var playback = new CutscenePlayback(Spec(new CutsceneActorMove("hero", "door", 1f, 2f)), Lookup, actors: actors);

            Assert.That(actors.Placed, Is.Empty);

            playback.Advance(2f);
            AssertVector(new Vector3(5f, 0f, 0f), actors.Poses["hero"].Position);

            playback.Advance(1.5f);
            AssertVector(new Vector3(10f, 0f, 0f), actors.Poses["hero"].Position);
            var placedAtEnd = actors.Placed.Count;

            // 動き終えた役者を置き直すと、カットの残りの間にゲームが動かした分を書き戻してしまう。
            actors.Poses["hero"] = new CutsceneAnchorPose(new Vector3(-1f, 0f, 0f), Quaternion.Identity);
            playback.Advance(0.25f);
            Assert.That(actors.Placed.Count, Is.EqualTo(placedAtEnd));
            AssertVector(new Vector3(-1f, 0f, 0f), actors.Poses["hero"].Position);
        }

        [Test]
        public void SkippingLeavesTheActorWhereTheMoveEnds()
        {
            var actors = new FakeActors();
            var playback = new CutscenePlayback(
                Spec(new CutsceneActorMove("hero", "door", 1f, 1f), new CutsceneActorMove("hero", "gate", 2f, 2f)),
                Lookup,
                actors: actors);

            playback.Advance(1.5f);
            Assert.That(playback.Skip(), Is.True);

            AssertVector(new Vector3(10f, 0f, 10f), actors.Poses["hero"].Position);
        }

        [Test]
        public void FastForwardingLeavesTheActorWhereTheMoveEnds()
        {
            var actors = new FakeActors();
            var playback = new CutscenePlayback(Spec(new CutsceneActorMove("hero", "door", 0f, 4f)), Lookup, actors: actors);

            Assert.That(playback.FastForward(), Is.True);

            AssertVector(new Vector3(10f, 0f, 0f), actors.Poses["hero"].Position);
        }

        [Test]
        public void StartingFromALaterShotFinishesTheEarlierMoves()
        {
            var actors = new FakeActors();
            var spec = Spec(new CutsceneActorMove("hero", "door", 0f, 1f), new CutsceneActorMove("hero", "gate", 2f, 2f));

            var playback = new CutscenePlayback(spec, Lookup, fromShotId: "second", toShotId: "second", actors: actors);
            AssertVector(new Vector3(10f, 0f, 0f), actors.Poses["hero"].Position);

            playback.Advance(1f);
            AssertVector(new Vector3(10f, 0f, 5f), actors.Poses["hero"].Position);
        }

        [Test]
        public void EndingAtAnEarlierShotLeavesTheLaterMovesUndone()
        {
            var actors = new FakeActors();
            var spec = Spec(new CutsceneActorMove("hero", "door", 0f, 1f), new CutsceneActorMove("hero", "gate", 2f, 2f));

            var playback = new CutscenePlayback(spec, Lookup, toShotId: "first", actors: actors);
            Assert.That(playback.FastForward(), Is.True);

            AssertVector(new Vector3(10f, 0f, 0f), actors.Poses["hero"].Position);
        }

        [Test]
        public void AMissingActorIsNamedAndNotMoved()
        {
            var actors = new FakeActors();
            var playback = new CutscenePlayback(
                Spec(new CutsceneActorMove("hero", "door", 0f, 1f), new CutsceneActorMove("ghost", "door", 0f, 1f)),
                Lookup,
                actors: actors);

            playback.FastForward();

            Assert.That(playback.MissingActorIds, Is.EqualTo(_ghostOnly));
            Assert.That(actors.Placed, Has.Member("hero"));
            Assert.That(actors.Placed, Has.No.Member("ghost"));
        }

        [Test]
        public void AMissingDestinationIsNamedWithTheAnchors()
        {
            var actors = new FakeActors();
            var playback = new CutscenePlayback(Spec(new CutsceneActorMove("hero", "gone", 0f, 1f)), Lookup, actors: actors);

            playback.FastForward();

            Assert.That(playback.MissingAnchorIds, Has.Member("gone"));
            Assert.That(actors.Poses["hero"].Position, Is.EqualTo(Vector3.Zero));
        }

        [Test]
        public void TheMotionStartsWithAFadeAsThePlaybackReachesIt()
        {
            var actors = new FakeActors();
            var playback = new CutscenePlayback(Motions(new CutsceneActorMotion("hero", "Walk", 1f, 0.5f)), Lookup, actors: actors);

            playback.Advance(0.5f);
            Assert.That(actors.Animated, Is.Empty);

            playback.Advance(0.6f);
            Assert.That(actors.Animated.Count, Is.EqualTo(1));
            Assert.That(actors.Animated[0].Motion.State, Is.EqualTo("Walk"));
            Assert.That(actors.Animated[0].Offset, Is.EqualTo(0.1f).Within(_tolerance));
            Assert.That(actors.Animated[0].Blend, Is.True);

            playback.Advance(1f);
            Assert.That(actors.Animated.Count, Is.EqualTo(1));
        }

        [Test]
        public void SkippingSwitchesToTheLastMotionPartWayThrough()
        {
            var actors = new FakeActors();
            var playback = new CutscenePlayback(
                Motions(
                    new CutsceneActorMotion("hero", "Walk", 0.5f),
                    new CutsceneActorMotion("hero", "Wave", 1f, layer: 1),
                    new CutsceneActorMotion("hero", "Idle", 3f)),
                Lookup,
                actors: actors);

            Assert.That(playback.FastForward(), Is.True);

            // Walk は Idle に替わるので流さず、レイヤーの違う Wave は残す。
            Assert.That(actors.Animated.Count, Is.EqualTo(2));
            Assert.That(actors.Animated[0].Motion.State, Is.EqualTo("Idle"));
            Assert.That(actors.Animated[0].Offset, Is.EqualTo(1f).Within(_tolerance));
            Assert.That(actors.Animated[0].Blend, Is.False);
            Assert.That(actors.Animated[1].Motion.State, Is.EqualTo("Wave"));
            Assert.That(actors.Animated[1].Offset, Is.EqualTo(3f).Within(_tolerance));
            Assert.That(actors.Animated[1].Blend, Is.False);
        }

        [Test]
        public void AMotionOnAShotBoundaryBelongsToTheLaterShot()
        {
            var spec = Motions(new CutsceneActorMotion("hero", "Walk", 2f), new CutsceneActorMotion("hero", "Idle", 4f));
            var actors = new FakeActors();

            new CutscenePlayback(spec, Lookup, toShotId: "first", actors: actors).FastForward();
            Assert.That(actors.Animated, Is.Empty);

            new CutscenePlayback(spec, Lookup, fromShotId: "second", actors: actors).FastForward();
            Assert.That(actors.Animated.Count, Is.EqualTo(1));
            Assert.That(actors.Animated[0].Motion.State, Is.EqualTo("Idle"));
            Assert.That(actors.Animated[0].Offset, Is.EqualTo(0f).Within(_tolerance));
        }

        [Test]
        public void StartingFromALaterShotSwitchesToTheMotionAlreadyUnderWay()
        {
            var actors = new FakeActors();
            var playback = new CutscenePlayback(Motions(new CutsceneActorMotion("hero", "Walk", 1f, 0.2f)), Lookup, fromShotId: "second", actors: actors);

            Assert.That(playback.ElapsedSeconds, Is.EqualTo(0f));
            Assert.That(actors.Animated.Count, Is.EqualTo(1));
            Assert.That(actors.Animated[0].Offset, Is.EqualTo(1f).Within(_tolerance));
            Assert.That(actors.Animated[0].Blend, Is.False);
        }

        [Test]
        public void TheLatestMotionsAreOnePerActorAndLayer()
        {
            var spec = Motions(
                new CutsceneActorMotion("hero", "Walk", 0f),
                new CutsceneActorMotion("rival", "Walk", 1f),
                new CutsceneActorMotion("hero", "Idle", 2f));

            var atTwo = CutsceneActorPoses.LatestMotions(spec, 2f);
            Assert.That(atTwo.Count, Is.EqualTo(2));
            Assert.That(atTwo[0].State, Is.EqualTo("Walk"));
            Assert.That(atTwo[0].ActorId, Is.EqualTo("hero"));
            Assert.That(atTwo[1].ActorId, Is.EqualTo("rival"));

            var atEnd = CutsceneActorPoses.LatestMotions(spec, 4f);
            Assert.That(atEnd[0].State, Is.EqualTo("Idle"));

            Assert.That(CutsceneActorPoses.IsDue(spec, new CutsceneActorMotion("hero", "Idle", 4f), 4f), Is.True);
            Assert.That(CutsceneActorPoses.IsDue(spec, new CutsceneActorMotion("hero", "Idle", 2f), 2f), Is.False);
            Assert.That(CutsceneActorPoses.ActorIds(spec), Is.EqualTo(_heroThenRival));
        }

        [Test]
        public void AMissingActorGetsNoMotion()
        {
            var actors = new FakeActors();
            var playback = new CutscenePlayback(Motions(new CutsceneActorMotion("ghost", "Walk", 0f)), Lookup, actors: actors);

            playback.FastForward();

            Assert.That(playback.MissingActorIds, Is.EqualTo(_ghostOnly));
            Assert.That(actors.Animated, Is.Empty);
        }

        private static CutsceneSpec Motions(params CutsceneActorMotion[] motions)
        {
            return new CutsceneSpec(
                "walk",
                new[] { new CameraShot("first", "cam", 2f), new CameraShot("second", "cam", 2f) },
                motions: motions);
        }

        private static CutsceneSpec Spec(params CutsceneActorMove[] moves)
        {
            return new CutsceneSpec(
                "walk",
                new[] { new CameraShot("first", "cam", 2f), new CameraShot("second", "cam", 2f) },
                moves: moves);
        }

        private static bool Lookup(string anchorId, out CutsceneAnchorPose pose)
        {
            return _anchors.TryGetValue(anchorId, out pose);
        }

        private static void AssertVector(Vector3 expected, Vector3 actual)
        {
            Assert.That(actual.X, Is.EqualTo(expected.X).Within(_tolerance));
            Assert.That(actual.Y, Is.EqualTo(expected.Y).Within(_tolerance));
            Assert.That(actual.Z, Is.EqualTo(expected.Z).Within(_tolerance));
        }

        private sealed class FakeActors : ICutsceneActors
        {
            public Dictionary<string, CutsceneAnchorPose> Poses { get; } = new Dictionary<string, CutsceneAnchorPose>(StringComparer.Ordinal)
            {
                ["hero"] = _origin,
            };

            public List<string> Placed { get; } = new List<string>();

            public List<Animation> Animated { get; } = new List<Animation>();

            public bool TryGetPose(string actorId, out CutsceneAnchorPose pose)
            {
                return Poses.TryGetValue(actorId, out pose);
            }

            public void Place(string actorId, CutsceneAnchorPose pose)
            {
                Poses[actorId] = pose;
                Placed.Add(actorId);
            }

            public void Animate(string actorId, CutsceneActorMotion motion, float offsetSeconds, bool blend)
            {
                Animated.Add(new Animation(motion, offsetSeconds, blend));
            }
        }

        private sealed class Animation
        {
            public Animation(CutsceneActorMotion motion, float offset, bool blend)
            {
                Motion = motion;
                Offset = offset;
                Blend = blend;
            }

            public CutsceneActorMotion Motion { get; }

            public float Offset { get; }

            public bool Blend { get; }
        }
    }
}
