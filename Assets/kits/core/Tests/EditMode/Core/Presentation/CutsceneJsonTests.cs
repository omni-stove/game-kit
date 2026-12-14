using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class CutsceneJsonTests
    {
        private const string _source = "cutscene.json";

        private const string _oneShot = "\"shots\": [{\"id\": \"s\", \"fromAnchorId\": \"a\", \"seconds\": 1}]";

        private static readonly string[] _expectedItemNames =
        {
            "id", "shots", "skippable", "unskippableSeconds", "locksInput", "timeScaleReason", "subtitles", "moves", "motions",
        };

        private static readonly string[] _expectedShotItemNames =
        {
            "id", "fromAnchorId", "seconds", "lookAtAnchorId", "fov", "motion", "blend", "shakeTrauma",
        };

        private static readonly string[] _expectedMotionItemNames = { "kind", "amount" };
        private static readonly string[] _expectedBlendItemNames = { "kind", "seconds" };
        private static readonly string[] _expectedSubtitleItemNames = { "textKey", "atSeconds" };
        private static readonly string[] _expectedMoveItemNames = { "actorId", "toAnchorId", "atSeconds", "seconds" };
        private static readonly string[] _expectedActorMotionItemNames = { "actorId", "state", "atSeconds", "fadeSeconds", "layer" };
        private static readonly string[] _outerItemNames = { "scene" };

        [Test]
        public void ReadsEveryItem()
        {
            var spec = CutsceneJson.Parse(
                "{\"id\": \" intro \", \"skippable\": false, \"unskippableSeconds\": 2, \"locksInput\": false, \"timeScaleReason\": \"story\","
                + " \"shots\": ["
                + "{\"id\": \"wide\", \"fromAnchorId\": \"cam.a\", \"seconds\": 3, \"lookAtAnchorId\": \"hero\", \"fov\": 45,"
                + " \"motion\": {\"kind\": \"Orbit\", \"amount\": 30}, \"blend\": {\"kind\": \"Cut\"}, \"shakeTrauma\": 0.25},"
                + " {\"id\": \"close\", \"fromAnchorId\": \"cam.b\", \"seconds\": 2, \"motion\": {\"kind\": \"Dolly\", \"amount\": -1.5},"
                + " \"blend\": {\"kind\": \"EaseInOut\", \"seconds\": 1.5}}],"
                + " \"subtitles\": [{\"textKey\": \"intro.line2\", \"atSeconds\": 4}, {\"textKey\": \"intro.line1\", \"atSeconds\": 0.5}]}",
                _source);

            Assert.That(spec.Id, Is.EqualTo("intro"));
            Assert.That(spec.Skippable, Is.False);
            Assert.That(spec.UnskippableSeconds, Is.EqualTo(2f));
            Assert.That(spec.LocksInput, Is.False);
            Assert.That(spec.TimeScaleReason, Is.EqualTo("story"));
            Assert.That(spec.StopsTime, Is.True);
            Assert.That(spec.TotalSeconds, Is.EqualTo(5f));
            Assert.That(spec.Shots.Count, Is.EqualTo(2));

            var wide = spec.Shots[0];
            Assert.That(wide.Id, Is.EqualTo("wide"));
            Assert.That(wide.FromAnchorId, Is.EqualTo("cam.a"));
            Assert.That(wide.Seconds, Is.EqualTo(3f));
            Assert.That(wide.LookAtAnchorId, Is.EqualTo("hero"));
            Assert.That(wide.LooksAtAnchor, Is.True);
            Assert.That(wide.Fov, Is.EqualTo(45f));
            Assert.That(wide.Motion.Kind, Is.EqualTo(CameraShotMotionKind.Orbit));
            Assert.That(wide.Motion.Amount, Is.EqualTo(30f));
            Assert.That(wide.Blend.Kind, Is.EqualTo(CameraBlendKind.Cut));
            Assert.That(wide.Blend.Seconds, Is.EqualTo(0f));
            Assert.That(wide.ShakeTrauma, Is.EqualTo(0.25f));

            var close = spec.Shots[1];
            Assert.That(close.Id, Is.EqualTo("close"));
            Assert.That(close.FromAnchorId, Is.EqualTo("cam.b"));
            Assert.That(close.LookAtAnchorId, Is.EqualTo(string.Empty));
            Assert.That(close.LooksAtAnchor, Is.False);
            Assert.That(close.Motion.Kind, Is.EqualTo(CameraShotMotionKind.Dolly));
            Assert.That(close.Motion.Amount, Is.EqualTo(-1.5f));
            Assert.That(close.Blend.Kind, Is.EqualTo(CameraBlendKind.EaseInOut));
            Assert.That(close.Blend.Seconds, Is.EqualTo(1.5f));

            // 書いた順ではなく出す時刻の順に並ぶ。
            Assert.That(spec.Subtitles.Count, Is.EqualTo(2));
            Assert.That(spec.Subtitles[0].TextKey, Is.EqualTo("intro.line1"));
            Assert.That(spec.Subtitles[0].AtSeconds, Is.EqualTo(0.5f));
            Assert.That(spec.Subtitles[1].TextKey, Is.EqualTo("intro.line2"));
            Assert.That(spec.Subtitles[1].AtSeconds, Is.EqualTo(4f));

            Assert.That(spec.FindShot("close"), Is.SameAs(close));
            Assert.That(spec.FindShot("missing"), Is.Null);
            Assert.That(spec.FindShot(null), Is.Null);
        }

        [Test]
        public void LeftOutItemsUseTheDefaults()
        {
            var spec = CutsceneJson.Parse("{\"id\": \"intro\", " + _oneShot + "}", _source);

            Assert.That(spec.Skippable, Is.True);
            Assert.That(spec.UnskippableSeconds, Is.EqualTo(1f));
            Assert.That(spec.LocksInput, Is.True);
            Assert.That(spec.TimeScaleReason, Is.EqualTo("cutscene"));
            Assert.That(spec.StopsTime, Is.True);
            Assert.That(spec.Subtitles, Is.Empty);
            Assert.That(spec.TotalSeconds, Is.EqualTo(1f));

            var shot = spec.Shots[0];
            Assert.That(shot.LookAtAnchorId, Is.EqualTo(string.Empty));
            Assert.That(shot.Fov, Is.EqualTo(60f));
            Assert.That(shot.Motion.Kind, Is.EqualTo(CameraShotMotionKind.Hold));
            Assert.That(shot.Motion.Amount, Is.EqualTo(0f));
            Assert.That(shot.Blend.Kind, Is.EqualTo(CameraBlendKind.Cut));
            Assert.That(shot.Blend.Seconds, Is.EqualTo(0f));
            Assert.That(shot.ShakeTrauma, Is.EqualTo(0f));

            var linear = CutsceneJson.Parse(
                "{\"id\": \"intro\", \"shots\": [{\"id\": \"s\", \"fromAnchorId\": \"a\", \"seconds\": 1, \"blend\": {\"kind\": \"Linear\"},"
                + " \"motion\": {\"kind\": \"Pan\"}}]}",
                _source);
            Assert.That(linear.Shots[0].Blend.Seconds, Is.EqualTo(0.5f));
            Assert.That(linear.Shots[0].Motion.Amount, Is.EqualTo(0f));

            var noTime = CutsceneJson.Parse("{\"id\": \"intro\", \"timeScaleReason\": \" \", " + _oneShot + "}", _source);
            Assert.That(noTime.TimeScaleReason, Is.EqualTo(string.Empty));
            Assert.That(noTime.StopsTime, Is.False);

            Assert.That(CutsceneJson.Parse("{\"id\": \"intro\", \"subtitles\": [], " + _oneShot + "}", _source).Subtitles, Is.Empty);
        }

        [Test]
        public void TheItemNamesAreTheConstructorArguments()
        {
            Assert.That(CutsceneJson.ItemNames, Is.EqualTo(_expectedItemNames));
            Assert.That(CutsceneJson.ShotItemNames, Is.EqualTo(_expectedShotItemNames));
            Assert.That(CutsceneJson.MotionItemNames, Is.EqualTo(_expectedMotionItemNames));
            Assert.That(CutsceneJson.BlendItemNames, Is.EqualTo(_expectedBlendItemNames));
            Assert.That(CutsceneJson.SubtitleItemNames, Is.EqualTo(_expectedSubtitleItemNames));
            Assert.That(CutsceneJson.MoveItemNames, Is.EqualTo(_expectedMoveItemNames));
            Assert.That(CutsceneJson.ActorMotionItemNames, Is.EqualTo(_expectedActorMotionItemNames));
            Assert.That(CutsceneJson.ResourcePath, Is.EqualTo("Tuning/cutscene"));
        }

        [Test]
        public void ReadsTheMovesInTheOrderTheyStart()
        {
            var spec = CutsceneJson.Parse(
                "{\"id\": \"walk\", \"shots\": [{\"id\": \"s\", \"fromAnchorId\": \"a\", \"seconds\": 4}],"
                + " \"moves\": [{\"actorId\": \"hero\", \"toAnchorId\": \"door\", \"atSeconds\": 1, \"seconds\": 2},"
                + " {\"actorId\": \"rival\", \"toAnchorId\": \"gate\", \"seconds\": 0}]}",
                _source);

            Assert.That(spec.Moves.Count, Is.EqualTo(2));
            Assert.That(spec.Moves[0].ActorId, Is.EqualTo("rival"));
            Assert.That(spec.Moves[0].ToAnchorId, Is.EqualTo("gate"));
            Assert.That(spec.Moves[0].AtSeconds, Is.EqualTo(0f));
            Assert.That(spec.Moves[0].Seconds, Is.EqualTo(0f));
            Assert.That(spec.Moves[1].ActorId, Is.EqualTo("hero"));
            Assert.That(spec.Moves[1].ToAnchorId, Is.EqualTo("door"));
            Assert.That(spec.Moves[1].AtSeconds, Is.EqualTo(1f));
            Assert.That(spec.Moves[1].Seconds, Is.EqualTo(2f));
            Assert.That(spec.Moves[1].EndSeconds, Is.EqualTo(3f));
        }

        [Test]
        public void ReadsTheMotionsInTheOrderTheyStart()
        {
            var spec = CutsceneJson.Parse(
                "{\"id\": \"walk\", \"shots\": [{\"id\": \"s\", \"fromAnchorId\": \"a\", \"seconds\": 4}],"
                + " \"motions\": [{\"actorId\": \"hero\", \"state\": \"Idle\", \"atSeconds\": 3, \"fadeSeconds\": 0.5, \"layer\": 1},"
                + " {\"actorId\": \"hero\", \"state\": \"Walk\"}]}",
                _source);

            Assert.That(spec.Motions.Count, Is.EqualTo(2));
            Assert.That(spec.Motions[0].State, Is.EqualTo("Walk"));
            Assert.That(spec.Motions[0].AtSeconds, Is.EqualTo(0f));
            Assert.That(spec.Motions[0].FadeSeconds, Is.EqualTo(CutsceneActorMotion.DefaultFadeSeconds));
            Assert.That(spec.Motions[0].Layer, Is.EqualTo(0));
            Assert.That(spec.Motions[1].ActorId, Is.EqualTo("hero"));
            Assert.That(spec.Motions[1].State, Is.EqualTo("Idle"));
            Assert.That(spec.Motions[1].AtSeconds, Is.EqualTo(3f));
            Assert.That(spec.Motions[1].FadeSeconds, Is.EqualTo(0.5f));
            Assert.That(spec.Motions[1].Layer, Is.EqualTo(1));
            Assert.That(spec.DirectsActors, Is.True);
        }

        [Test]
        public void ABadMotionNamesItsItem()
        {
            Assert.That(Motion("\"actorId\": \"hero\"").Item, Is.EqualTo("motions[0].state"));
            Assert.That(Motion("\"actorId\": \"hero\", \"state\": \"Walk\", \"layer\": -1").Item, Is.EqualTo("motions[0].layer"));
            Assert.That(Motion("\"actorId\": \"hero\", \"state\": \"Walk\", \"atSeconds\": 2").Item, Is.EqualTo("motions"));
        }

        [Test]
        public void ABadMoveNamesItsItem()
        {
            Assert.That(Move("\"actorId\": \"hero\", \"toAnchorId\": \"door\"").Item, Is.EqualTo("moves[0].seconds"));
            Assert.That(Move("\"toAnchorId\": \"door\", \"seconds\": 1").Item, Is.EqualTo("moves[0].actorId"));
            Assert.That(Move("\"actorId\": \"hero\", \"toAnchorId\": \"door\", \"seconds\": -1").Item, Is.EqualTo("moves[0].seconds"));
            Assert.That(Move("\"actorId\": \"hero\", \"toAnchorId\": \"door\", \"atSeconds\": 0.5, \"seconds\": 1").Item, Is.EqualTo("moves"));
        }

        [Test]
        public void ABadValueNamesItsItem()
        {
            Assert.That(Reject("{" + _oneShot + "}").Item, Is.EqualTo("id"));
            Assert.That(Reject("{\"id\": \"intro\"}").Item, Is.EqualTo("shots"));
            Assert.That(Reject("{\"id\": \"intro\", \"shots\": []}").Item, Is.EqualTo("shots"));
            Assert.That(Reject("{\"id\": \"intro\", \"shots\": {}}").Item, Is.EqualTo("shots"));
            Assert.That(
                Reject("{\"id\": \"intro\", \"shots\": [{\"id\": \"s\", \"fromAnchorId\": \"a\", \"seconds\": 1},"
                    + " {\"id\": \"s\", \"fromAnchorId\": \"b\", \"seconds\": 2}]}").Item,
                Is.EqualTo("shots"));
            Assert.That(Shot("\"id\": \"s\", \"seconds\": 1").Item, Is.EqualTo("shots[0].fromAnchorId"));
            Assert.That(Shot("\"fromAnchorId\": \"a\", \"seconds\": 1").Item, Is.EqualTo("shots[0].id"));
            Assert.That(Shot("\"id\": \"s\", \"fromAnchorId\": \"a\"").Item, Is.EqualTo("shots[0].seconds"));

            var zeroSeconds = Shot("\"id\": \"s\", \"fromAnchorId\": \"a\", \"seconds\": 0");
            Assert.That(zeroSeconds.Item, Is.EqualTo("shots[0].seconds"));
            Assert.That(zeroSeconds.InnerException, Is.InstanceOf<ArgumentOutOfRangeException>());

            Assert.That(Shot("\"id\": \"s\", \"fromAnchorId\": \"a\", \"seconds\": 1, \"fov\": 180").Item, Is.EqualTo("shots[0].fov"));
            Assert.That(Shot("\"id\": \"s\", \"fromAnchorId\": \"a\", \"seconds\": 1, \"fov\": 0").Item, Is.EqualTo("shots[0].fov"));
            Assert.That(Shot("\"id\": \"s\", \"fromAnchorId\": \"a\", \"seconds\": 1, \"shakeTrauma\": 1.5").Item, Is.EqualTo("shots[0].shakeTrauma"));
            Assert.That(Shot("\"id\": \"s\", \"fromAnchorId\": \"a\", \"seconds\": 1, \"speed\": 2").Item, Is.EqualTo("shots[0].speed"));
            Assert.That(
                Shot("\"id\": \"s\", \"fromAnchorId\": \"a\", \"seconds\": 1, \"motion\": {\"kind\": \"Zoom\"}").Item,
                Is.EqualTo("shots[0].motion.kind"));
            Assert.That(
                Shot("\"id\": \"s\", \"fromAnchorId\": \"a\", \"seconds\": 1, \"motion\": {\"amount\": 1}").Item,
                Is.EqualTo("shots[0].motion.kind"));
            Assert.That(
                Shot("\"id\": \"s\", \"fromAnchorId\": \"a\", \"seconds\": 1, \"motion\": {\"kind\": \"Hold\", \"amount\": 1}").Item,
                Is.EqualTo("shots[0].motion.amount"));
            Assert.That(
                Shot("\"id\": \"s\", \"fromAnchorId\": \"a\", \"seconds\": 1, \"motion\": {\"kind\": \"Pan\", \"speed\": 1}").Item,
                Is.EqualTo("shots[0].motion.speed"));
            Assert.That(
                Shot("\"id\": \"s\", \"fromAnchorId\": \"a\", \"seconds\": 1, \"motion\": {\"kind\": \"Orbit\", \"amount\": 90}").Item,
                Is.EqualTo("shots[0].lookAtAnchorId"));
            Assert.That(
                Shot("\"id\": \"s\", \"fromAnchorId\": \"a\", \"seconds\": 1, \"blend\": {\"kind\": \"Cut\", \"seconds\": 1}").Item,
                Is.EqualTo("shots[0].blend.seconds"));
            Assert.That(
                Shot("\"id\": \"s\", \"fromAnchorId\": \"a\", \"seconds\": 1, \"blend\": {\"kind\": \"Linear\", \"seconds\": 0}").Item,
                Is.EqualTo("shots[0].blend.seconds"));
            Assert.That(
                Shot("\"id\": \"s\", \"fromAnchorId\": \"a\", \"seconds\": 1, \"blend\": {\"kind\": \"Linear\", \"seconds\": 2}").Item,
                Is.EqualTo("shots[0].blend"));
            Assert.That(Reject("{\"id\": \"intro\", \"unskippableSeconds\": -1, " + _oneShot + "}").Item, Is.EqualTo("unskippableSeconds"));
            Assert.That(Reject("{\"id\": \"intro\", \"skippable\": \"yes\", " + _oneShot + "}").Item, Is.EqualTo("skippable"));
            Assert.That(Reject("{\"id\": \"intro\", \"locksInput\": 1, " + _oneShot + "}").Item, Is.EqualTo("locksInput"));
            Assert.That(Reject("{\"id\": \"intro\", \"timeScaleReason\": 3, " + _oneShot + "}").Item, Is.EqualTo("timeScaleReason"));
            Assert.That(
                Reject("{\"id\": \"intro\", \"subtitles\": [{\"atSeconds\": 0}], " + _oneShot + "}").Item,
                Is.EqualTo("subtitles[0].textKey"));
            Assert.That(
                Reject("{\"id\": \"intro\", \"subtitles\": [{\"textKey\": \"k\"}], " + _oneShot + "}").Item,
                Is.EqualTo("subtitles[0].atSeconds"));
            Assert.That(
                Reject("{\"id\": \"intro\", \"subtitles\": [{\"textKey\": \"k\", \"atSeconds\": -1}], " + _oneShot + "}").Item,
                Is.EqualTo("subtitles[0].atSeconds"));
            Assert.That(
                Reject("{\"id\": \"intro\", \"subtitles\": [{\"textKey\": \"k\", \"atSeconds\": 1.5}], " + _oneShot + "}").Item,
                Is.EqualTo("subtitles"));
            Assert.That(Reject("{\"id\": \"intro\", \"shot\": [], " + _oneShot + "}").Item, Is.EqualTo("shot"));
        }

        [Test]
        public void ReadFieldsReadsOneCutsceneInsideOtherJson()
        {
            var root = ServerDataJson.ParseDocument(
                "{\"scene\": {\"id\": \"intro\", \"unskippableSeconds\": 0, " + _oneShot + "}}", _source, "story JSON");
            var outer = new ServerDataJson.Fields(_source, "story JSON", root, string.Empty, _outerItemNames);

            var spec = CutsceneJson.ReadFields(outer.Object("scene", CutsceneJson.ItemNames));

            Assert.That(spec.Id, Is.EqualTo("intro"));
            Assert.That(spec.UnskippableSeconds, Is.EqualTo(0f));
            Assert.That(spec.Shots[0].Id, Is.EqualTo("s"));

            var bad = ServerDataJson.ParseDocument("{\"scene\": {\"id\": \"intro\", \"shots\": []}}", _source, "story JSON");
            var badOuter = new ServerDataJson.Fields(_source, "story JSON", bad, string.Empty, _outerItemNames);
            var rejected = Assert.Throws<ServerDataJsonException>(() => CutsceneJson.ReadFields(badOuter.Object("scene", CutsceneJson.ItemNames)));
            Assert.That(rejected.Item, Is.EqualTo("scene.shots"));

            Assert.Throws<ArgumentNullException>(() => CutsceneJson.ReadFields(null));
        }

        [Test]
        public void BrokenJsonIsRefused()
        {
            Assert.Throws<TuningJsonException>(() => CutsceneJson.Parse("{\"shots\": [", _source));
            Assert.Throws<TuningJsonException>(() => CutsceneJson.Parse("[]", _source));
            Assert.Throws<ArgumentNullException>(() => CutsceneJson.Parse(null, _source));
        }

        [Test]
        public void TheSpecRefusesBadValues()
        {
            var shot = new CameraShot("s", "a", 1f);

            Assert.Throws<ArgumentException>(() => new CutsceneSpec(" ", new[] { shot }));
            Assert.Throws<ArgumentNullException>(() => new CutsceneSpec("intro", null));
            Assert.Throws<ArgumentException>(() => new CutsceneSpec("intro", Array.Empty<CameraShot>()));
            Assert.Throws<ArgumentException>(() => new CutsceneSpec("intro", new CameraShot[] { null }));
            Assert.Throws<ArgumentException>(() => new CutsceneSpec("intro", new[] { shot, new CameraShot("s", "b", 2f) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CutsceneSpec("intro", new[] { shot }, unskippableSeconds: float.NaN));
            Assert.Throws<ArgumentException>(() => new CutsceneSpec("intro", new[] { shot }, subtitles: new CutsceneSubtitle[] { null }));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new CutsceneSpec("intro", new[] { shot }, subtitles: new[] { new CutsceneSubtitle("k", 1.01f) }));

            Assert.Throws<ArgumentException>(() => new CameraShot(null, "a", 1f));
            Assert.Throws<ArgumentException>(() => new CameraShot("s", " ", 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CameraShot("s", "a", float.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CameraShot("s", "a", 1f, fov: float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CameraShot("s", "a", 1f, shakeTrauma: -0.1f));
            Assert.Throws<ArgumentException>(() => new CameraShot("s", "a", 1f, motion: new CameraShotMotion(CameraShotMotionKind.Orbit, 10f)));

            Assert.Throws<ArgumentOutOfRangeException>(() => new CameraShotMotion((CameraShotMotionKind)99));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CameraShotMotion(CameraShotMotionKind.Dolly, float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CameraBlend((CameraBlendKind)99, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CameraBlend(CameraBlendKind.EaseInOut, float.PositiveInfinity));

            Assert.Throws<ArgumentException>(() => new CutsceneSpec("intro", new[] { shot }, moves: new CutsceneActorMove[] { null }));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new CutsceneSpec("intro", new[] { shot }, moves: new[] { new CutsceneActorMove("hero", "door", 0.5f, 0.51f) }));
            Assert.Throws<ArgumentException>(
                () => new CutsceneSpec(
                    "intro",
                    new[] { shot },
                    moves: new[] { new CutsceneActorMove("hero", "door", 0f, 0.6f), new CutsceneActorMove("hero", "gate", 0.5f, 0.5f) }));

            Assert.Throws<ArgumentException>(() => new CutsceneSpec("intro", new[] { shot }, motions: new CutsceneActorMotion[] { null }));
            Assert.Throws<ArgumentException>(
                () => new CutsceneSpec(
                    "intro",
                    new[] { shot },
                    motions: new[] { new CutsceneActorMotion("hero", "Walk", 0.5f), new CutsceneActorMotion("hero", "Run", 0.5f) }));
            Assert.That(
                new CutsceneSpec(
                    "intro",
                    new[] { shot },
                    motions: new[] { new CutsceneActorMotion("hero", "Walk", 0.5f), new CutsceneActorMotion("hero", "Wave", 0.5f, layer: 1) }).Motions.Count,
                Is.EqualTo(2));
            Assert.That(new CutsceneSpec("intro", new[] { shot }).DirectsActors, Is.False);

            Assert.Throws<ArgumentException>(() => new CutsceneActorMotion("hero", " ", 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CutsceneActorMotion("hero", "Walk", -0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CutsceneActorMotion("hero", "Walk", 0f, float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CutsceneActorMotion("hero", "Walk", 0f, layer: -1));

            Assert.Throws<ArgumentException>(() => new CutsceneActorMove(" ", "door", 0f, 1f));
            Assert.Throws<ArgumentException>(() => new CutsceneActorMove("hero", null, 0f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CutsceneActorMove("hero", "door", -1f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CutsceneActorMove("hero", "door", 0f, float.NaN));

            Assert.Throws<ArgumentException>(() => new CutsceneSubtitle(string.Empty, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CutsceneSubtitle("k", float.NaN));
        }

        [Test]
        public void TheBlendWeightFollowsItsKind()
        {
            var linear = new CameraBlend(CameraBlendKind.Linear, 1f);
            var ease = new CameraBlend(CameraBlendKind.EaseInOut, 1f);

            Assert.That(linear.Weight(0.25f), Is.EqualTo(0.25f));
            Assert.That(linear.Weight(-1f), Is.EqualTo(0f));
            Assert.That(linear.Weight(2f), Is.EqualTo(1f));

            // 0.25 * 0.25 * (3 - 0.5) = 0.15625、0.5 * 0.5 * (3 - 1) = 0.5
            Assert.That(ease.Weight(0.25f), Is.EqualTo(0.15625f));
            Assert.That(ease.Weight(0.5f), Is.EqualTo(0.5f));
            Assert.That(ease.Weight(1f), Is.EqualTo(1f));
            Assert.That(CameraBlend.Cut.Weight(0f), Is.EqualTo(1f));
        }

        private static TuningJsonException Motion(string items)
        {
            return Reject("{\"id\": \"intro\", " + _oneShot + ", \"motions\": [{" + items + "}]}");
        }

        private static TuningJsonException Move(string items)
        {
            return Reject("{\"id\": \"intro\", " + _oneShot + ", \"moves\": [{" + items + "}]}");
        }

        private static TuningJsonException Shot(string items)
        {
            return Reject("{\"id\": \"intro\", \"shots\": [{" + items + "}]}");
        }

        private static TuningJsonException Reject(string json)
        {
            return Assert.Throws<TuningJsonException>(() => CutsceneJson.Parse(json, _source));
        }
    }
}
