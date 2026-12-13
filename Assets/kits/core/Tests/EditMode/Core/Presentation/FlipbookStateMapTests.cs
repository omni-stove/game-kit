using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class FlipbookStateMapTests
    {
        private const string _source = "flipbook-states.json";
        private const string _parentKind = "test view JSON";
        private static readonly string[] _expectedItemNames = { "states", "fallbackClipId" };
        private static readonly string[] _expectedStateItemNames = { "stateKey", "clipId" };
        private static readonly string[] _parentItemNames = { "flipbook" };

        [Test]
        public void EachStateLeadsToItsClip()
        {
            var map = new FlipbookStateMap(
                new[] { new FlipbookStateClip("moving", "run"), new FlipbookStateClip(" airborne ", " jump ") },
                "idle");

            Assert.That(map.ClipFor("moving"), Is.EqualTo("run"));
            Assert.That(map.ClipFor("airborne"), Is.EqualTo("jump"));
            Assert.That(map.ClipFor("stunned"), Is.EqualTo("idle"));
            Assert.That(map.ClipFor(null), Is.EqualTo("idle"));
            Assert.That(map.HasFallback, Is.True);
            Assert.That(map.TryGet("stunned", out _), Is.False);
            Assert.That(map.States.Count, Is.EqualTo(2));
        }

        [Test]
        public void WithoutAFallbackAnUnlistedStateGivesNoClip()
        {
            var map = new FlipbookStateMap(new[] { new FlipbookStateClip("moving", "run") });

            Assert.That(map.ClipFor("stunned"), Is.Empty);
            Assert.That(map.HasFallback, Is.False);
            Assert.That(FlipbookStateMap.Empty.ClipFor("moving"), Is.Empty);
        }

        [Test]
        public void TheMapRejectsBadEntries()
        {
            Assert.Throws<ArgumentNullException>(() => new FlipbookStateMap(null));
            Assert.Throws<ArgumentException>(() => new FlipbookStateMap(new FlipbookStateClip[] { null }));
            Assert.Throws<ArgumentException>(() => new FlipbookStateMap(
                new[] { new FlipbookStateClip("moving", "run"), new FlipbookStateClip("moving", "walk") }));
            Assert.Throws<ArgumentException>(() => new FlipbookStateClip(" ", "run"));
            Assert.Throws<ArgumentException>(() => new FlipbookStateClip("moving", ""));
        }

        [Test]
        public void TheJsonReadsTheTableAndTheFallback()
        {
            var map = FlipbookStateMapJson.Parse(
                "{\"fallbackClipId\": \"idle\", \"states\": ["
                + "{\"stateKey\": \"moving\", \"clipId\": \"run\"},"
                + "{\"stateKey\": \"airborne\", \"clipId\": \"jump\"}]}",
                _source);

            Assert.That(FlipbookStateMapJson.ResourcePath, Is.EqualTo("Tuning/flipbook-states"));
            Assert.That(FlipbookStateMapJson.ItemNames, Is.EqualTo(_expectedItemNames));
            Assert.That(FlipbookStateMapJson.StateItemNames, Is.EqualTo(_expectedStateItemNames));
            Assert.That(map.ClipFor("moving"), Is.EqualTo("run"));
            Assert.That(map.ClipFor("airborne"), Is.EqualTo("jump"));
            Assert.That(map.ClipFor("stunned"), Is.EqualTo("idle"));
            Assert.That(FlipbookStateMapJson.Parse("{\"states\": []}", _source).HasFallback, Is.False);
        }

        [Test]
        public void ATableWrittenInsideAnotherFileIsReadFromItsItem()
        {
            var fallback = new FlipbookStateMap(new[] { new FlipbookStateClip("moving", "walk") });

            var map = ReadInside("{\"flipbook\": {\"fallbackClipId\": \"idle\", \"states\": [{\"stateKey\": \"moving\", \"clipId\": \"run\"}]}}", fallback);
            Assert.That(map.ClipFor("moving"), Is.EqualTo("run"));
            Assert.That(map.ClipFor("stunned"), Is.EqualTo("idle"));
            Assert.That(ReadInside("{}", fallback), Is.SameAs(fallback), "without the item the fallback table is kept");

            Assert.That(Assert.Throws<TuningJsonException>(() => ReadInside("{\"flipbook\": {}}", fallback)).Item, Is.EqualTo("flipbook.states"));
            Assert.That(
                Assert.Throws<TuningJsonException>(() => ReadInside("{\"flipbook\": {\"states\": [{\"stateKey\": \"moving\"}]}}", fallback)).Item,
                Is.EqualTo("flipbook.states[0].clipId"));
            Assert.That(Assert.Throws<TuningJsonException>(() => ReadInside("{\"flipbook\": 3}", fallback)).Item, Is.EqualTo("flipbook"));
        }

        [Test]
        public void ReadingInsideAnotherFileRejectsMissingArguments()
        {
            Assert.Throws<ArgumentNullException>(() => FlipbookStateMapJson.Read(null, "flipbook", FlipbookStateMap.Empty));
            Assert.Throws<ArgumentException>(() => SpecJsonReader.Read(
                "{}", _source, _parentKind, _parentItemNames, fields => FlipbookStateMapJson.Read(fields, "", FlipbookStateMap.Empty)));
            Assert.Throws<ArgumentNullException>(() => SpecJsonReader.Read(
                "{}", _source, _parentKind, _parentItemNames, fields => FlipbookStateMapJson.Read(fields, "flipbook", null)));
        }

        [TestCase("{}", "states")]
        [TestCase("{\"states\": [{\"clipId\": \"run\"}]}", "states[0].stateKey")]
        [TestCase("{\"states\": [{\"stateKey\": \"moving\"}]}", "states[0].clipId")]
        [TestCase("{\"states\": [{\"stateKey\": \"moving\", \"clipId\": \" \"}]}", "states[0].clipId")]
        [TestCase("{\"states\": [{\"stateKey\": \"moving\", \"clipId\": \"run\"}, {\"stateKey\": \"moving\", \"clipId\": \"walk\"}]}", "states[1].stateKey")]
        [TestCase("{\"states\": [], \"fallbackClipId\": 3}", "fallbackClipId")]
        [TestCase("{\"states\": [], \"fallback\": \"idle\"}", "fallback")]
        public void AWrongItemIsRejectedAtItsPlace(string json, string item)
        {
            var rejected = Assert.Throws<TuningJsonException>(() => FlipbookStateMapJson.Parse(json, _source));

            Assert.That(rejected.SourceName, Is.EqualTo(_source));
            Assert.That(rejected.Item, Is.EqualTo(item));
            Assert.That(rejected.Message, Does.StartWith("flipbook state map JSON '" + _source + "'"));
        }

        private static FlipbookStateMap ReadInside(string json, FlipbookStateMap fallback)
        {
            return SpecJsonReader.Read(json, _source, _parentKind, _parentItemNames, fields => FlipbookStateMapJson.Read(fields, "flipbook", fallback));
        }
    }
}
