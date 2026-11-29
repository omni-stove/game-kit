using System;
using GameKit.Core;
using NUnit.Framework;

namespace Tactics.Core.Tests
{
    public sealed class TacticsUnitJsonTests
    {
        private const string _source = "units.json";

        [Test]
        public void EachEntryBecomesOneKindInTheOrderWritten()
        {
            var catalog = TacticsUnitJson.Parse(
                "{ \"units\": [ { \"id\": \"healer\", \"maxHealth\": 15, \"aiId\": \"support\" }, { \"id\": \"knight\", \"move\": 6, \"attack\": 12, \"defense\": 5 } ] }",
                _source);

            Assert.That(catalog.Kinds, Has.Count.EqualTo(2));
            Assert.That(catalog.Kinds[0].Id, Is.EqualTo("healer"));
            Assert.That(catalog.Kinds[0].MaxHealth, Is.EqualTo(15));
            Assert.That(catalog.Kinds[0].AiId, Is.EqualTo("support"), "the unit file does not check the ai; TacticsContent does");
            Assert.That(catalog.Kinds[1].Id, Is.EqualTo("knight"));
            Assert.That(catalog.Kinds[1].Move, Is.EqualTo(6));
            Assert.That(catalog.Kinds[1].Attack, Is.EqualTo(12));
            Assert.That(catalog.Kinds[1].Defense, Is.EqualTo(5));
        }

        [Test]
        public void TheBoundaryValuesOfAKindAreAccepted()
        {
            var catalog = TacticsUnitJson.Parse(
                "{ \"units\": [ { \"id\": \" statue \", \"nameKey\": \" game.statue \", \"maxHealth\": 1, \"move\": 0, \"attack\": 0, \"defense\": 0, \"minRange\": 1, \"maxRange\": 1, \"aiId\": \"  \" },"
                + " { \"id\": \"mortar\", \"minRange\": 3, \"maxRange\": 3, \"aiId\": \" defensive \" } ] }",
                _source);

            var statue = catalog.Find("statue");
            Assert.That(statue.NameKey, Is.EqualTo("game.statue"));
            Assert.That(statue.MaxHealth, Is.EqualTo(1));
            Assert.That(statue.Move, Is.EqualTo(0), "a kind that cannot move");
            Assert.That(statue.Attack, Is.EqualTo(0));
            Assert.That(statue.Defense, Is.EqualTo(0));
            Assert.That(statue.AiId, Is.EqualTo(TacticsUnitSpec.DefaultAiId), "a blank aiId uses the default ai");

            var mortar = catalog.Find("mortar");
            Assert.That(mortar.MinRange, Is.EqualTo(3));
            Assert.That(mortar.MaxRange, Is.EqualTo(3), "maxRange may equal minRange");
            Assert.That(mortar.AiId, Is.EqualTo(TacticsAiCatalog.DefensiveId));
        }

        [TestCase("{ \"units\": [ { \"id\": \"\" } ] }", "units[0].id")]
        [TestCase("{ \"units\": [ { \"id\": \"a\" }, { \"id\": \"a \" } ] }", "units[1].id")]
        [TestCase("{ \"units\": [ { \"id\": \"a\", \"maxHealth\": -1 } ] }", "units[0].maxHealth")]
        [TestCase("{ \"units\": [ { \"id\": \"a\", \"move\": 1.5 } ] }", "units[0].move")]
        [TestCase("{ \"units\": [ { \"id\": \"a\", \"minRange\": 3 } ] }", "units[0].maxRange")]
        [TestCase("{ \"units\": [ { \"id\": \"a\", \"nameKey\": 5 } ] }", "units[0].nameKey")]
        [TestCase("{ \"units\": [ { \"id\": \"a\", \"visualId\": false } ] }", "units[0].visualId")]
        [TestCase("{ \"units\": [ { \"id\": \"a\", \"name\": \"A\" } ] }", "units[0].name")]
        [TestCase("{ \"units\": { \"id\": \"a\" } }", "units")]
        public void AnEntryJustPastItsLimitIsRefusedAtItsItem(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => TacticsUnitJson.Parse(json, _source));

            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.SourceName, Is.EqualTo(_source));
        }

        [TestCase("{")]
        [TestCase("{ \"units\": [ { \"id\" \"a\" } ] }")]
        [TestCase("[]")]
        public void TextThatIsNotAJsonObjectIsRefused(string json)
        {
            var e = Assert.Throws<TuningJsonException>(() => TacticsUnitJson.Parse(json, _source));

            Assert.That(e.SourceName, Is.EqualTo(_source));
        }

        [Test]
        public void NoTextIsTheCallersMistake()
        {
            Assert.Throws<ArgumentNullException>(() => TacticsUnitJson.Parse(null, _source));
        }
    }
}
