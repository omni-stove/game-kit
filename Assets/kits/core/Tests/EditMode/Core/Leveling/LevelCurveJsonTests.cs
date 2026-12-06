using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class LevelCurveJsonTests
    {
        private const string _source = "level-curve.json";

        private static readonly string[] _expectedItemNames = { "maxLevel", "baseExperience", "exponent", "experienceTable", "growth" };
        private static readonly string[] _expectedGrowthItemNames = { "statId", "gains" };
        private static readonly int[] _table = { 100, 200, 300 };
        private static readonly float[] _hpGains = { 5f, 6f, 7f };

        [Test]
        public void ReadsTheFormula()
        {
            var curve = LevelCurveJson.Parse(
                "{\"maxLevel\": 50, \"baseExperience\": 100, \"exponent\": 1.5, \"growth\": [{\"statId\": \" hp \", \"gains\": [3]}]}",
                _source);

            Assert.That(curve.MaxLevel, Is.EqualTo(50));
            Assert.That(curve.BaseExperience, Is.EqualTo(100f));
            Assert.That(curve.Exponent, Is.EqualTo(1.5f));
            Assert.That(curve.UsesTable, Is.False);
            Assert.That(curve.ExperienceToNext(2), Is.EqualTo(283L));
            Assert.That(curve.GrowthBetween("hp", 1, 50), Is.EqualTo(147f));
        }

        [Test]
        public void ReadsTheTableAndTakesTheMaxLevelFromIt()
        {
            var curve = LevelCurveJson.Parse(
                "{\"experienceTable\": [100, 200, 300], \"growth\": [{\"statId\": \"hp\", \"gains\": [5, 6, 7]}]}",
                _source);

            Assert.That(curve.MaxLevel, Is.EqualTo(4));
            Assert.That(curve.UsesTable, Is.True);
            Assert.That(curve.ExperienceTable, Is.EqualTo(_table));
            Assert.That(curve.FindGrowth("hp").Gains, Is.EqualTo(_hpGains));

            var progress = new LevelProgress(curve);
            Assert.That(progress.AddExperience(300), Is.EqualTo(2));
        }

        [Test]
        public void ATableWithAMatchingMaxLevelIsRead()
        {
            var curve = LevelCurveJson.Parse("{\"maxLevel\": 4, \"experienceTable\": [100, 200, 300]}", _source);

            Assert.That(curve.TotalExperienceFor(4), Is.EqualTo(600L));
        }

        [Test]
        public void LeftOutItemsUseTheDefaults()
        {
            var curve = LevelCurveJson.Parse("{}", _source);

            Assert.That(curve.MaxLevel, Is.EqualTo(LevelCurveSpec.DefaultMaxLevel));
            Assert.That(curve.BaseExperience, Is.EqualTo(LevelCurveSpec.DefaultBaseExperience));
            Assert.That(curve.Exponent, Is.EqualTo(LevelCurveSpec.DefaultExponent));
            Assert.That(curve.UsesTable, Is.False);
            Assert.That(curve.Growth, Is.Empty);
        }

        [Test]
        public void TheItemNamesAreTheConstructorArguments()
        {
            Assert.That(LevelCurveJson.ItemNames, Is.EqualTo(_expectedItemNames));
            Assert.That(LevelCurveJson.GrowthItemNames, Is.EqualTo(_expectedGrowthItemNames));
        }

        [Test]
        public void ABadValueNamesItsItem()
        {
            Assert.That(Reject("{\"maxLevel\": 0}").Item, Is.EqualTo("maxLevel"));
            Assert.That(Reject("{\"baseExperience\": 0}").Item, Is.EqualTo("baseExperience"));
            Assert.That(Reject("{\"exponent\": -1}").Item, Is.EqualTo("exponent"));
            Assert.That(Reject("{\"maxLevel\": 5, \"experienceTable\": [100, 200, 300]}").Item, Is.EqualTo("experienceTable"));
            Assert.That(Reject("{\"experienceTable\": [100, 0]}").Item, Is.EqualTo("experienceTable"));
            Assert.That(Reject("{\"experienceTable\": [100, 1.5]}").Item, Is.EqualTo("experienceTable[1]"));
            Assert.That(Reject("{\"experienceTable\": [100], \"exponent\": 2}").Item, Is.EqualTo("exponent"));
            Assert.That(Reject("{\"experienceTable\": [100], \"baseExperience\": 5}").Item, Is.EqualTo("baseExperience"));
            Assert.That(Reject("{\"maxLevel\": 4, \"growth\": [{\"statId\": \"hp\", \"gains\": [1, 2]}]}").Item, Is.EqualTo("growth"));
            Assert.That(Reject("{\"growth\": [{\"statId\": \"hp\", \"gains\": []}]}").Item, Is.EqualTo("growth[0].gains"));
            Assert.That(Reject("{\"growth\": [{\"statId\": \"hp\"}]}").Item, Is.EqualTo("growth[0].gains"));
            Assert.That(Reject("{\"growth\": [{\"gains\": [1]}]}").Item, Is.EqualTo("growth[0].statId"));
            Assert.That(Reject("{\"growth\": [{\"statId\": \"hp\", \"gains\": [\"1\"]}]}").Item, Is.EqualTo("growth[0].gains[0]"));

            var unknownItem = Reject("{\"levels\": 10}");
            Assert.That(unknownItem.Item, Is.EqualTo("levels"));
            Assert.That(unknownItem.SourceName, Is.EqualTo(_source));
        }

        [Test]
        public void TextThatIsNotAnObjectIsRefused()
        {
            Assert.Throws<TuningJsonException>(() => LevelCurveJson.Parse("{", _source));
            Assert.Throws<TuningJsonException>(() => LevelCurveJson.Parse("[]", _source));
            Assert.Throws<ArgumentNullException>(() => LevelCurveJson.Parse(null, _source));
        }

        private static TuningJsonException Reject(string json)
        {
            return Assert.Throws<TuningJsonException>(() => LevelCurveJson.Parse(json, _source));
        }
    }
}
