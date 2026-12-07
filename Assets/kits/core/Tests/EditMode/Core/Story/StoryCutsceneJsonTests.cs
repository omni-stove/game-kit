using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class StoryCutsceneJsonTests
    {
        private const string _source = "story-cutscene.json";

        private static readonly string[] _expectedItemNames = { "locksInput", "timeScaleReason", "eventSkippable" };

        [Test]
        public void ReadsEveryItem()
        {
            var spec = StoryCutsceneJson.Parse("{\"locksInput\": false, \"timeScaleReason\": \" movie \", \"eventSkippable\": false}", _source);

            Assert.That(spec.LocksInput, Is.False);
            Assert.That(spec.TimeScaleReason, Is.EqualTo("movie"));
            Assert.That(spec.StopsTime, Is.True);
            Assert.That(spec.EventSkippable, Is.False);
        }

        [Test]
        public void LeftOutItemsUseTheDefaults()
        {
            var spec = StoryCutsceneJson.Parse("{}", _source);

            Assert.That(spec.LocksInput, Is.True);
            Assert.That(spec.TimeScaleReason, Is.EqualTo("story"));
            Assert.That(spec.StopsTime, Is.True);
            Assert.That(spec.EventSkippable, Is.True);

            Assert.That(StoryCutsceneSpec.Default.LocksInput, Is.True);
            Assert.That(StoryCutsceneSpec.Default.TimeScaleReason, Is.EqualTo("story"));
            Assert.That(StoryCutsceneSpec.Default.EventSkippable, Is.True);
        }

        [Test]
        public void AnEmptyReasonDoesNotStopTime()
        {
            var spec = StoryCutsceneJson.Parse("{\"timeScaleReason\": \"\"}", _source);

            Assert.That(spec.TimeScaleReason, Is.EqualTo(string.Empty));
            Assert.That(spec.StopsTime, Is.False);
            Assert.That(new StoryCutsceneSpec(timeScaleReason: null).StopsTime, Is.False);
        }

        [Test]
        public void TheItemNamesAreTheConstructorArguments()
        {
            Assert.That(StoryCutsceneJson.ItemNames, Is.EqualTo(_expectedItemNames));
            Assert.That(StoryCutsceneJson.ResourcePath, Is.EqualTo("Tuning/story-cutscene"));
        }

        [Test]
        public void ABadValueNamesItsItem()
        {
            Assert.That(Reject("{\"locksInput\": 1}").Item, Is.EqualTo("locksInput"));
            Assert.That(Reject("{\"timeScaleReason\": 3}").Item, Is.EqualTo("timeScaleReason"));
            Assert.That(Reject("{\"eventSkippable\": \"yes\"}").Item, Is.EqualTo("eventSkippable"));
            Assert.That(Reject("{\"skippable\": true}").Item, Is.EqualTo("skippable"));
        }

        [Test]
        public void BrokenJsonIsRefused()
        {
            Assert.Throws<TuningJsonException>(() => StoryCutsceneJson.Parse("{\"locksInput\": ", _source));
            Assert.Throws<TuningJsonException>(() => StoryCutsceneJson.Parse("[]", _source));
            Assert.Throws<ArgumentNullException>(() => StoryCutsceneJson.Parse(null, _source));
        }

        private static TuningJsonException Reject(string json)
        {
            return Assert.Throws<TuningJsonException>(() => StoryCutsceneJson.Parse(json, _source));
        }
    }
}
