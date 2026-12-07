using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Navigation;
using NUnit.Framework;

namespace Tactics.Core.Tests
{
    public sealed class ContentJsonTests
    {
        private const string _rules = "{ \"minDamage\": 2, \"turnLimit\": 5 }";
        private const string _terrain = "{ \"terrain\": [ { \"id\": \"road\" }, { \"id\": \"rock\", \"passable\": false } ] }";
        private const string _units = "{ \"units\": [ { \"id\": \"knight\", \"aiId\": \"brute\" }, { \"id\": \"healer\", \"aiId\": \"brute\" } ] }";
        private const string _ai = "{ \"profiles\": [ { \"id\": \"brute\", \"killWeight\": 40 } ] }";
        private const string _map = "{ \"rows\": [\"..r\"], \"legend\": { \".\": \"road\", \"r\": \"rock\" },"
            + " \"units\": [ { \"unitId\": \"healer\", \"team\": \"Player\", \"cell\": [0, 0] }, { \"unitId\": \"knight\", \"team\": \"Enemy\", \"cell\": [1, 0] } ] }";

        private static readonly string[] _expectedMissingProblems =
        {
            "[Tactics] no 'rules.json' was found; using the built-in defaults",
            "[Tactics] no 'terrain.json' was found; using the built-in defaults",
            "[Tactics] no 'units.json' was found; using the built-in defaults",
            "[Tactics] no 'ai.json' was found; using the built-in defaults",
            "[Tactics] no 'map.json' was found; using the built-in defaults",
        };

        [Test]
        public void FilesThatFitTogetherAreAllUsedWithoutAProblem()
        {
            var problems = new List<string>();

            var content = Read(_rules, _terrain, _units, _ai, _map, problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content, Is.Not.SameAs(Content.Default));
            Assert.That(content.Rules.MinDamage, Is.EqualTo(2));
            Assert.That(content.Rules.TurnLimit, Is.EqualTo(5));
            Assert.That(content.Terrain.Contains("rock"), Is.True);
            Assert.That(content.Terrain.Contains(TerrainCatalog.PlainId), Is.False);
            Assert.That(content.Units.Find("knight").AiId, Is.EqualTo("brute"));
            Assert.That(content.AiOf(content.Units.Find("knight")).KillWeight, Is.EqualTo(40f));
            Assert.That(content.Map.Width, Is.EqualTo(3));
            Assert.That(content.TerrainAt(new Cell(2, 0)).Passable, Is.False);
        }

        [Test]
        public void TheGameIsBuiltFromTheFilesNotTheDefaults()
        {
            var content = Read(_rules, _terrain, _units, _ai, _map, new List<string>());
            var game = new Game(content, new TestPlanner());
            game.Start();

            Assert.That(game.Units, Has.Count.EqualTo(2));
            Assert.That(game.Units[0].Kind.Id, Is.EqualTo("healer"));
            Assert.That(game.Units[0].Health.Max, Is.EqualTo(UnitSpec.DefaultMaxHealth), "the file left maxHealth out");
            Assert.That(game.Rules.TurnLimit, Is.EqualTo(5));
        }

        [Test]
        public void EmptyFilesGiveTheDefaultsWithoutAProblem()
        {
            var problems = new List<string>();

            var content = Read("{}", "{}", "{}", "{}", "{}", problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content.Terrain, Is.SameAs(TerrainCatalog.Default));
            Assert.That(content.Units, Is.SameAs(UnitCatalog.Default));
            Assert.That(content.Ai, Is.SameAs(AiCatalog.Default));
            Assert.That(content.Rules.MinDamage, Is.EqualTo(RulesSpec.DefaultMinDamage));
            Assert.That(content.Map.Rows, Is.EqualTo(MapSpec.DefaultRows));
        }

        [Test]
        public void EveryMissingFileIsReportedByName()
        {
            var problems = new List<string>();

            var content = ContentJson.Read(
                new ContentSource(null, "rules.json"),
                new ContentSource(null, "terrain.json"),
                new ContentSource(null, "units.json"),
                new ContentSource(null, "ai.json"),
                new ContentSource(null, "map.json"),
                problems);

            Assert.That(content.Rules, Is.SameAs(RulesSpec.Default));
            Assert.That(content.Map, Is.SameAs(MapSpec.Default));
            Assert.That(problems, Is.EqualTo(_expectedMissingProblems));
        }

        [Test]
        public void ABrokenFileFallsBackAloneAndTheOthersAreKept()
        {
            var problems = new List<string>();

            var content = Read("{ \"minDamage\": ", _terrain, _units, _ai, _map, problems);

            Assert.That(content.Rules, Is.SameAs(RulesSpec.Default));
            Assert.That(content.Units.Contains("knight"), Is.True, "the units file still counts");
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.StartWith("[Tactics] ").And.Contain("rules.json").And.EndWith("; using the built-in defaults"));
        }

        [Test]
        public void AFileFallingBackCanBreakTheReferencesOfTheOthers()
        {
            var problems = new List<string>();

            // ai が既定に戻ると、units の "brute" を引けなくなる。
            var content = Read(_rules, _terrain, _units, "{ \"profiles\": [ { \"id\": \"brute\", \"killWeight\": -1 } ] }", _map, problems);

            Assert.That(content, Is.SameAs(Content.Default));
            Assert.That(problems, Has.Count.EqualTo(2));
            Assert.That(problems[0], Does.Contain("ai.json").And.Contain("killWeight"));
            Assert.That(problems[1], Does.StartWith(Log.Tag).And.Contain("brute"));
        }

        [Test]
        public void AMapPlacingAUnitOnImpassableTerrainSendsEveryFileBackToTheDefaults()
        {
            var problems = new List<string>();
            var onRock = "{ \"rows\": [\"..r\"], \"legend\": { \".\": \"road\", \"r\": \"rock\" },"
                + " \"units\": [ { \"unitId\": \"healer\", \"team\": \"Player\", \"cell\": [0, 0] }, { \"unitId\": \"knight\", \"team\": \"Enemy\", \"cell\": [2, 0] } ] }";

            var content = Read(_rules, _terrain, _units, _ai, onRock, problems);

            Assert.That(content, Is.SameAs(Content.Default));
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.Contain("units[1]").And.Contain("rock"));
        }

        [Test]
        public void AnEmptyUnitListLeavesTheDefaultMapWithoutItsKinds()
        {
            var problems = new List<string>();

            var content = Read("{}", "{}", "{ \"units\": [] }", "{}", "{}", problems);

            Assert.That(content, Is.SameAs(Content.Default));
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.Contain(UnitCatalog.SwordsmanId));
            Assert.That(
                problems[0],
                Does.StartWith("[Tactics] the JSON files do not fit together (").And.EndWith("); using the built-in defaults for all of them"));
        }

        [Test]
        public void ProblemsHaveToBeCollectedSomewhere()
        {
            Assert.Throws<ArgumentNullException>(() => Read("{}", "{}", "{}", "{}", "{}", null));
        }

        private static Content Read(string rules, string terrain, string units, string ai, string map, ICollection<string> problems)
        {
            return ContentJson.Read(
                new ContentSource(rules, "rules.json"),
                new ContentSource(terrain, "terrain.json"),
                new ContentSource(units, "units.json"),
                new ContentSource(ai, "ai.json"),
                new ContentSource(map, "map.json"),
                problems);
        }
    }
}
