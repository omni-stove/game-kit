using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Tactics.Core.Tests
{
    public sealed class TacticsContentJsonTests
    {
        private const string _rules = "{ \"minDamage\": 2, \"turnLimit\": 5 }";
        private const string _terrain = "{ \"terrain\": [ { \"id\": \"road\" }, { \"id\": \"rock\", \"passable\": false } ] }";
        private const string _units = "{ \"units\": [ { \"id\": \"knight\", \"aiId\": \"brute\" }, { \"id\": \"healer\", \"aiId\": \"brute\" } ] }";
        private const string _ai = "{ \"profiles\": [ { \"id\": \"brute\", \"killWeight\": 40 } ] }";
        private const string _map = "{ \"rows\": [\"..r\"], \"legend\": { \".\": \"road\", \"r\": \"rock\" },"
            + " \"units\": [ { \"unitId\": \"healer\", \"team\": \"Player\", \"cell\": [0, 0] }, { \"unitId\": \"knight\", \"team\": \"Enemy\", \"cell\": [1, 0] } ] }";

        [Test]
        public void FilesThatFitTogetherAreAllUsedWithoutAProblem()
        {
            var problems = new List<string>();

            var content = Read(_rules, _terrain, _units, _ai, _map, problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content, Is.Not.SameAs(TacticsContent.Default));
            Assert.That(content.Rules.MinDamage, Is.EqualTo(2));
            Assert.That(content.Rules.TurnLimit, Is.EqualTo(5));
            Assert.That(content.Terrain.Contains("rock"), Is.True);
            Assert.That(content.Terrain.Contains(TacticsTerrainCatalog.PlainId), Is.False);
            Assert.That(content.Units.Find("knight").AiId, Is.EqualTo("brute"));
            Assert.That(content.AiOf(content.Units.Find("knight")).KillWeight, Is.EqualTo(40f));
            Assert.That(content.Map.Width, Is.EqualTo(3));
            Assert.That(content.TerrainAt(new TacticsCell(2, 0)).Passable, Is.False);
        }

        [Test]
        public void TheGameIsBuiltFromTheFilesNotTheDefaults()
        {
            var content = Read(_rules, _terrain, _units, _ai, _map, new List<string>());
            var game = new TacticsGame(content, new TacticsTestPlanner());
            game.Start();

            Assert.That(game.Units, Has.Count.EqualTo(2));
            Assert.That(game.Units[0].Kind.Id, Is.EqualTo("healer"));
            Assert.That(game.Units[0].Health.Max, Is.EqualTo(TacticsUnitSpec.DefaultMaxHealth), "the file left maxHealth out");
            Assert.That(game.Rules.TurnLimit, Is.EqualTo(5));
        }

        [Test]
        public void EmptyFilesGiveTheDefaultsWithoutAProblem()
        {
            var problems = new List<string>();

            var content = Read("{}", "{}", "{}", "{}", "{}", problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content.Terrain, Is.SameAs(TacticsTerrainCatalog.Default));
            Assert.That(content.Units, Is.SameAs(TacticsUnitCatalog.Default));
            Assert.That(content.Ai, Is.SameAs(TacticsAiCatalog.Default));
            Assert.That(content.Rules.MinDamage, Is.EqualTo(TacticsRulesSpec.DefaultMinDamage));
            Assert.That(content.Map.Rows, Is.EqualTo(TacticsMapSpec.DefaultRows));
        }

        [Test]
        public void EveryMissingFileIsReportedByName()
        {
            var problems = new List<string>();

            var content = TacticsContentJson.Read(
                new TacticsSource(null, "rules.json"),
                new TacticsSource(null, "terrain.json"),
                new TacticsSource(null, "units.json"),
                new TacticsSource(null, "ai.json"),
                new TacticsSource(null, "map.json"),
                problems);

            Assert.That(content.Rules, Is.SameAs(TacticsRulesSpec.Default));
            Assert.That(content.Map, Is.SameAs(TacticsMapSpec.Default));
            Assert.That(problems, Is.EqualTo(new[]
            {
                TacticsLog.SourceMissing("rules.json"),
                TacticsLog.SourceMissing("terrain.json"),
                TacticsLog.SourceMissing("units.json"),
                TacticsLog.SourceMissing("ai.json"),
                TacticsLog.SourceMissing("map.json"),
            }));
        }

        [Test]
        public void ABrokenFileFallsBackAloneAndTheOthersAreKept()
        {
            var problems = new List<string>();

            var content = Read("{ \"minDamage\": ", _terrain, _units, _ai, _map, problems);

            Assert.That(content.Rules, Is.SameAs(TacticsRulesSpec.Default));
            Assert.That(content.Units.Contains("knight"), Is.True, "the units file still counts");
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.StartWith(TacticsLog.Tag).And.Contain("rules.json"));
        }

        [Test]
        public void AFileFallingBackCanBreakTheReferencesOfTheOthers()
        {
            var problems = new List<string>();

            // ai が既定に戻ると、units の "brute" を引けなくなる。
            var content = Read(_rules, _terrain, _units, "{ \"profiles\": [ { \"id\": \"brute\", \"killWeight\": -1 } ] }", _map, problems);

            Assert.That(content, Is.SameAs(TacticsContent.Default));
            Assert.That(problems, Has.Count.EqualTo(2));
            Assert.That(problems[0], Does.Contain("ai.json").And.Contain("killWeight"));
            Assert.That(problems[1], Does.StartWith(TacticsLog.Tag).And.Contain("brute"));
        }

        [Test]
        public void AMapPlacingAUnitOnImpassableTerrainSendsEveryFileBackToTheDefaults()
        {
            var problems = new List<string>();
            var onRock = "{ \"rows\": [\"..r\"], \"legend\": { \".\": \"road\", \"r\": \"rock\" },"
                + " \"units\": [ { \"unitId\": \"healer\", \"team\": \"Player\", \"cell\": [0, 0] }, { \"unitId\": \"knight\", \"team\": \"Enemy\", \"cell\": [2, 0] } ] }";

            var content = Read(_rules, _terrain, _units, _ai, onRock, problems);

            Assert.That(content, Is.SameAs(TacticsContent.Default));
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.Contain("units[1]").And.Contain("rock"));
        }

        [Test]
        public void AnEmptyUnitListLeavesTheDefaultMapWithoutItsKinds()
        {
            var problems = new List<string>();

            var content = Read("{}", "{}", "{ \"units\": [] }", "{}", "{}", problems);

            Assert.That(content, Is.SameAs(TacticsContent.Default));
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.Contain(TacticsUnitCatalog.SwordsmanId));
        }

        [Test]
        public void ProblemsHaveToBeCollectedSomewhere()
        {
            Assert.Throws<ArgumentNullException>(() => Read("{}", "{}", "{}", "{}", "{}", null));
        }

        private static TacticsContent Read(string rules, string terrain, string units, string ai, string map, ICollection<string> problems)
        {
            return TacticsContentJson.Read(
                new TacticsSource(rules, "rules.json"),
                new TacticsSource(terrain, "terrain.json"),
                new TacticsSource(units, "units.json"),
                new TacticsSource(ai, "ai.json"),
                new TacticsSource(map, "map.json"),
                problems);
        }
    }
}
