using GameKit.Core;
using NUnit.Framework;

namespace Rts.Core.Tests
{
    public sealed class RulesJsonTests
    {
        private const string _source = "Rts/rules";

        [Test]
        public void EveryItemIsRead()
        {
            var rules = Parse(Json.Of(
                "{ 'ticksPerSecond': 30, 'maxCatchUpTicks': 3, 'startingStock': { 'ore': 75 }, "
                + "'defeat': [ { 'kind': 'everythingLost' }, { 'kind': 'typesLost', 'ids': ['worker', 'headquarters'] } ] }"));

            Assert.That(rules.TicksPerSecond, Is.EqualTo(30));
            Assert.That(rules.TickSeconds, Is.EqualTo(1f / 30f));
            Assert.That(rules.MaxCatchUpTicks, Is.EqualTo(3));
            Assert.That(rules.StartingStock[ResourceSpec.OreId], Is.EqualTo(75));
            Assert.That(rules.Defeat, Has.Count.EqualTo(2));
            Assert.That(rules.Defeat[0].Kind, Is.EqualTo(DefeatKinds.EverythingLostId));
            Assert.That(rules.Defeat[0].Ids, Is.Empty);
            Assert.That(rules.Defeat[1].Kind, Is.EqualTo(DefeatKinds.TypesLostId));
            Assert.That(rules.Defeat[1].Ids, Is.EqualTo(new[] { UnitSpec.WorkerId, BuildingSpec.HeadquartersId }));
        }

        [Test]
        public void ItemsLeftOutKeepTheirDefaults()
        {
            var rules = Parse("{}");

            Assert.That(rules.TicksPerSecond, Is.EqualTo(RulesSpec.DefaultTicksPerSecond));
            Assert.That(rules.MaxCatchUpTicks, Is.EqualTo(RulesSpec.DefaultMaxCatchUpTicks));
            Assert.That(rules.StartingStock[ResourceSpec.OreId], Is.EqualTo(RulesSpec.DefaultStartingOre));
            Assert.That(rules.Defeat[0].Kind, Is.EqualTo(DefeatKinds.BasesLostId));
        }

        [TestCase("{ 'ticksPerSecond': 0 }", "ticksPerSecond")]
        [TestCase("{ 'maxCatchUpTicks': 0 }", "maxCatchUpTicks")]
        [TestCase("{ 'ticksPerSecond': 20.5 }", "ticksPerSecond")]
        [TestCase("{ 'startingStock': { 'ore': -1 } }", "startingStock.ore")]
        [TestCase("{ 'startingStock': [] }", "startingStock")]
        [TestCase("{ 'defeat': [] }", "defeat")]
        [TestCase("{ 'defeat': [ { 'ids': ['worker'] } ] }", "defeat[0].kind")]
        [TestCase("{ 'defeat': [ { 'kind': 'basesLost', 'ids': ['worker'] } ] }", "defeat[0]")]
        [TestCase("{ 'timeLimit': 60 }", "timeLimit")]
        public void ABadItemIsRefusedAtItsPlace(string text, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => Parse(Json.Of(text)));

            Assert.That(e.SourceName, Is.EqualTo(_source));
            Assert.That(e.Item, Is.EqualTo(item));
        }

        private static RulesSpec Parse(string text)
        {
            return RulesJson.Parse(text, _source, ResourceSpec.Defaults, UnitSpec.Defaults, BuildingSpec.Defaults, DefeatKinds.Standard());
        }
    }
}
