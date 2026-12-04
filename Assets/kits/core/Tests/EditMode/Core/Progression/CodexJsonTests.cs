using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class CodexJsonTests
    {
        private const string _source = "codex.json";

        private static readonly string[] _expectedItemNames = { "stages", "entries" };
        private static readonly string[] _expectedEntryItemNames = { "id", "category", "nameKey", "descriptionKey", "iconId", "completeStage" };
        private static readonly string[] _gameStages = { "seen", "defeated", "obtained" };
        private static readonly string[] _defaultStages = { "seen", "obtained" };
        private static readonly string[] _categoriesInOrder = { "monsters", "items" };

        [Test]
        public void ReadsEveryItem()
        {
            var spec = CodexJson.Parse(
                "{\"stages\": [\"seen\", \" defeated \", \"obtained\"], \"entries\": ["
                + "{\"id\": \"slime\", \"category\": \" monsters \", \"nameKey\": \"codex.slime\", \"descriptionKey\": \"codex.slime.text\","
                + " \"iconId\": \" icon-slime \", \"completeStage\": \"defeated\"},"
                + " {\"id\": \"potion\", \"category\": \"items\"},"
                + " {\"id\": \"bat\", \"category\": \"monsters\", \"completeStage\": \"defeated\"}]}",
                _source);

            Assert.That(spec.Stages, Is.EqualTo(_gameStages), "stages are trimmed and kept in order");
            Assert.That(spec.Entries.Count, Is.EqualTo(3));
            var slime = spec.Entries[0];
            Assert.That(slime.Id, Is.EqualTo("slime"));
            Assert.That(slime.Category, Is.EqualTo("monsters"));
            Assert.That(slime.DisplayNameKey, Is.EqualTo("codex.slime"));
            Assert.That(slime.DescriptionKey, Is.EqualTo("codex.slime.text"));
            Assert.That(slime.IconId, Is.EqualTo("icon-slime"));
            Assert.That(slime.CompleteStage, Is.EqualTo("defeated"));
            Assert.That(spec.CompleteStageIndex(slime), Is.EqualTo(1));
            var potion = spec.Entries[1];
            Assert.That(potion.DisplayNameKey, Is.EqualTo(string.Empty));
            Assert.That(potion.DescriptionKey, Is.EqualTo(string.Empty));
            Assert.That(potion.IconId, Is.EqualTo(string.Empty));
            Assert.That(potion.CompleteStage, Is.EqualTo(string.Empty));
            Assert.That(spec.CompleteStageIndex(potion), Is.EqualTo(2), "an entry without a complete stage completes at the last stage");
            Assert.That(spec.Categories, Is.EqualTo(_categoriesInOrder), "categories keep the order they first appear in");
            Assert.That(spec.Find("bat"), Is.SameAs(spec.Entries[2]));
            Assert.That(spec.Find("missing"), Is.Null);
            Assert.That(spec.Find(null), Is.Null);
            Assert.That(spec.StageIndex("obtained"), Is.EqualTo(2));
            Assert.That(spec.StageIndex("caught"), Is.EqualTo(-1));
            Assert.That(spec.StageIndex(null), Is.EqualTo(-1));
        }

        [Test]
        public void LeftOutItemsUseTheGenreFreeDefaults()
        {
            var spec = CodexJson.Parse("{}", _source);

            Assert.That(spec.Stages, Is.SameAs(CodexSpec.DefaultStages));
            Assert.That(spec.Stages, Is.EqualTo(_defaultStages));
            Assert.That(spec.Entries, Is.SameAs(CodexSpec.DefaultEntries));
            Assert.That(spec.Entries, Is.Empty);
            Assert.That(spec.Categories, Is.Empty);
        }

        [Test]
        public void TheItemNamesAreTheConstructorArguments()
        {
            Assert.That(CodexJson.ItemNames, Is.EqualTo(_expectedItemNames));
            Assert.That(CodexJson.EntryItemNames, Is.EqualTo(_expectedEntryItemNames));
            Assert.That(CodexJson.ResourcePath, Is.EqualTo("Tuning/codex"));
        }

        [Test]
        public void ABadValueNamesItsItem()
        {
            var noCategory = Reject("{\"entries\": [{\"id\": \"a\"}]}");
            var blankCategory = Reject("{\"entries\": [{\"id\": \"a\", \"category\": \" \"}]}");
            var blankId = Reject("{\"entries\": [{\"id\": \" \", \"category\": \"c\"}]}");
            var twice = Reject("{\"entries\": [{\"id\": \"a\", \"category\": \"c\"}, {\"id\": \"a\", \"category\": \"d\"}]}");
            var unknownStage = Reject("{\"entries\": [{\"id\": \"a\", \"category\": \"c\", \"completeStage\": \"caught\"}]}");
            var unknownKey = Reject("{\"entries\": [{\"id\": \"a\", \"category\": \"c\", \"icon\": \"x\"}]}");
            var noStages = Reject("{\"stages\": []}");
            var stageTwice = Reject("{\"stages\": [\"seen\", \"seen\"]}");
            var blankStage = Reject("{\"stages\": [\"seen\", \" \"]}");
            var numberStage = Reject("{\"stages\": [1]}");

            Assert.That(noCategory.Item, Is.EqualTo("entries[0].category"));
            Assert.That(blankCategory.Item, Is.EqualTo("entries[0].category"));
            Assert.That(blankCategory.Message, Does.StartWith("codex JSON 'codex.json' item 'entries[0].category' is invalid: "));
            Assert.That(blankId.Item, Is.EqualTo("entries[0].id"));
            Assert.That(twice.Item, Is.EqualTo("entries"));
            Assert.That(twice.Message, Does.Contain("'a' twice"));
            Assert.That(unknownStage.Item, Is.EqualTo("entries"));
            Assert.That(unknownStage.Message, Does.Contain("'caught'"));
            Assert.That(unknownKey.Item, Is.EqualTo("entries[0].icon"));
            Assert.That(noStages.Item, Is.EqualTo("stages"));
            Assert.That(stageTwice.Item, Is.EqualTo("stages"));
            Assert.That(stageTwice.Message, Does.Contain("'seen' twice"));
            Assert.That(blankStage.Item, Is.EqualTo("stages"));
            Assert.That(numberStage.Item, Is.EqualTo("stages[0]"));
            Assert.That(
                Assert.Throws<TuningJsonException>(() => CodexJson.Parse("{\"x\": 1}", null)).SourceName,
                Is.EqualTo("(unnamed codex JSON)"));
        }

        [Test]
        public void TheSpecRefusesBadValuesInCode()
        {
            Assert.Throws<ArgumentException>(() => new CodexEntryDefinition("a", null, null, null));
            Assert.Throws<ArgumentException>(() => new CodexSpec(null, Array.Empty<string>()));
            Assert.Throws<ArgumentException>(() => new CodexSpec(new CodexEntryDefinition[] { null }));
            Assert.Throws<ArgumentNullException>(() => CodexSpec.Default.CompleteStageIndex(null));
        }

        private static TuningJsonException Reject(string json)
        {
            return Assert.Throws<TuningJsonException>(() => CodexJson.Parse(json, _source));
        }
    }
}
