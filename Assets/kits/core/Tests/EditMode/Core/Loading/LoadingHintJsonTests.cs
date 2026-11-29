using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class LoadingHintJsonTests
    {
        private const string _source = "loading-hints.json";

        private static readonly string[] _expectedItemNames = { "hints" };
        private static readonly string[] _expectedHintItemNames = { "textKey", "tags", "weight" };
        private static readonly string[] _arenaBeginnerTags = { "arena", "beginner" };
        private static readonly string[] _reloadAndRoutesKeys = { "hint.reload", "hint.arena.routes" };
        private static readonly string[] _arenaOnlyTags = { "arena" };

        [Test]
        public void ReadsEveryItem()
        {
            var spec = LoadingHintJson.Parse(
                "{\"hints\": [{\"textKey\": \"hint.reload\"},"
                + " {\"textKey\": \"hint.arena.routes\", \"tags\": [\"arena\", \"beginner\"], \"weight\": 2.5}]}",
                _source);

            Assert.That(spec.Hints.Count, Is.EqualTo(2));
            Assert.That(spec.Hints[0].TextKey, Is.EqualTo("hint.reload"));
            Assert.That(spec.Hints[0].Tags, Is.Empty);
            Assert.That(spec.Hints[0].Weight, Is.EqualTo(1f));
            Assert.That(spec.Hints[1].Tags, Is.EqualTo(_arenaBeginnerTags));
            Assert.That(spec.Hints[1].Weight, Is.EqualTo(2.5f));
            Assert.That(spec.TextKeys, Is.EqualTo(_reloadAndRoutesKeys));
            Assert.That(spec.Find("hint.arena.routes"), Is.SameAs(spec.Hints[1]));
            Assert.That(spec.Find("Hint.Reload"), Is.Null, "keys are matched exactly");
            Assert.That(spec.Find(null), Is.Null);
        }

        [Test]
        public void LeftOutItemsUseTheDefaults()
        {
            var empty = LoadingHintJson.Parse("{}", _source);
            var noHints = LoadingHintJson.Parse("{\"hints\": []}", _source);
            var noTags = LoadingHintJson.Parse("{\"hints\": [{\"textKey\": \"hint.reload\", \"tags\": []}]}", _source);

            Assert.That(empty.Hints, Is.SameAs(LoadingHintSpec.DefaultHints));
            Assert.That(empty.TextKeys, Is.Empty);
            Assert.That(noHints.Hints, Is.Empty);
            Assert.That(noTags.Hints[0].Tags, Is.Empty);
            Assert.That(noTags.Hints[0].Weight, Is.EqualTo(LoadingHint.DefaultWeight));
        }

        [Test]
        public void TheDefaultSpecHoldsTheDefaults()
        {
            var hint = new LoadingHint("hint.reload");

            Assert.That(LoadingHintSpec.Default.Hints, Is.SameAs(LoadingHintSpec.DefaultHints));
            Assert.That(LoadingHint.DefaultWeight, Is.EqualTo(1f));
            Assert.That(hint.Tags, Is.SameAs(LoadingHint.DefaultTags));
            Assert.That(hint.Weight, Is.EqualTo(LoadingHint.DefaultWeight));
        }

        [Test]
        public void TheItemNamesAreTheConstructorArguments()
        {
            Assert.That(LoadingHintJson.ItemNames, Is.EqualTo(_expectedItemNames));
            Assert.That(LoadingHintJson.HintItemNames, Is.EqualTo(_expectedHintItemNames));
            Assert.That(LoadingHintJson.ResourcePath, Is.EqualTo("Tuning/loading-hints"));
        }

        [Test]
        public void ABadValueNamesItsItem()
        {
            var noKey = Reject("{\"hints\": [{\"weight\": 1}]}");
            var blankKey = Reject("{\"hints\": [{\"textKey\": \" \"}]}");
            var zeroWeight = Reject("{\"hints\": [{\"textKey\": \"hint.reload\", \"weight\": 0}]}");
            var negativeWeight = Reject("{\"hints\": [{\"textKey\": \"hint.reload\"}, {\"textKey\": \"hint.cover\", \"weight\": -1}]}");
            var blankTag = Reject("{\"hints\": [{\"textKey\": \"hint.reload\", \"tags\": [\"arena\", \"\"]}]}");
            var twice = Reject("{\"hints\": [{\"textKey\": \"hint.reload\"}, {\"textKey\": \" hint.reload \"}]}");

            Assert.That(noKey.SourceName, Is.EqualTo(_source));
            Assert.That(noKey.Item, Is.EqualTo("hints[0].textKey"));
            Assert.That(noKey.Message, Does.StartWith("loading hint JSON 'loading-hints.json' has no item 'hints[0].textKey'"));
            Assert.That(blankKey.Item, Is.EqualTo("hints[0].textKey"));
            Assert.That(zeroWeight.Item, Is.EqualTo("hints[0].weight"));
            Assert.That(zeroWeight.Message, Does.StartWith("loading hint JSON 'loading-hints.json' item 'hints[0].weight' is invalid: "));
            Assert.That(zeroWeight.InnerException, Is.InstanceOf<ArgumentOutOfRangeException>());
            Assert.That(negativeWeight.Item, Is.EqualTo("hints[1].weight"));
            Assert.That(blankTag.Item, Is.EqualTo("hints[0].tags"));
            Assert.That(twice.Item, Is.EqualTo("hints"));
        }

        [Test]
        public void AnUnknownItemAWrongTypeOrBrokenJsonIsRejected()
        {
            var unknown = Reject("{\"tips\": []}");
            var unknownInHint = Reject("{\"hints\": [{\"textKey\": \"hint.reload\", \"text\": \"Reload often\"}]}");
            var tagNotAList = Reject("{\"hints\": [{\"textKey\": \"hint.reload\", \"tags\": \"arena\"}]}");
            var tagNotText = Reject("{\"hints\": [{\"textKey\": \"hint.reload\", \"tags\": [1]}]}");
            var weightNotNumber = Reject("{\"hints\": [{\"textKey\": \"hint.reload\", \"weight\": \"heavy\"}]}");
            var broken = Reject("{\"hints\": ");

            Assert.That(unknown.Item, Is.EqualTo("tips"));
            Assert.That(unknown.Message, Does.Contain("hints"), "lists the known items");
            Assert.That(unknownInHint.Item, Is.EqualTo("hints[0].text"));
            Assert.That(tagNotAList.Item, Is.EqualTo("hints[0].tags"));
            Assert.That(tagNotText.Item, Is.EqualTo("hints[0].tags[0]"));
            Assert.That(weightNotNumber.Item, Is.EqualTo("hints[0].weight"));
            Assert.That(broken.Item, Is.Null);
            Assert.That(
                Assert.Throws<TuningJsonException>(() => LoadingHintJson.Parse("{\"x\": 1}", null)).SourceName,
                Is.EqualTo("(unnamed loading hint JSON)"));
            Assert.Throws<ArgumentNullException>(() => LoadingHintJson.Parse(null, _source));
        }

        [Test]
        public void TheSpecRefusesBadValues()
        {
            Assert.Throws<ArgumentException>(() => _ = new LoadingHint(null));
            Assert.Throws<ArgumentException>(() => _ = new LoadingHint("hint.reload", new string[] { null }));
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new LoadingHint("hint.reload", weight: float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new LoadingHint("hint.reload", weight: float.PositiveInfinity));
            Assert.Throws<ArgumentException>(() => _ = new LoadingHintSpec(new LoadingHint[] { null }));
            Assert.Throws<ArgumentNullException>(() => new LoadingHint("hint.reload").Matches(null));
        }

        [Test]
        public void TheSpecKeepsItsOwnCopies()
        {
            var tags = new[] { " arena " };
            var hints = new[] { new LoadingHint(" hint.arena.routes ", tags) };
            var spec = new LoadingHintSpec(hints);

            tags[0] = "title";
            hints[0] = new LoadingHint("hint.reload");

            Assert.That(spec.Hints.Count, Is.EqualTo(1));
            Assert.That(spec.Hints[0].TextKey, Is.EqualTo("hint.arena.routes"));
            Assert.That(spec.Hints[0].Tags, Is.EqualTo(_arenaOnlyTags));
        }

        private static TuningJsonException Reject(string json)
        {
            return Assert.Throws<TuningJsonException>(() => LoadingHintJson.Parse(json, _source));
        }
    }
}
