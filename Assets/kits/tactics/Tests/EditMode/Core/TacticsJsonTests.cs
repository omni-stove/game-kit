using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;
using NUnit.Framework;

namespace Tactics.Core.Tests
{
    // Unity の EditMode テストと dotnet/Tactics.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class TacticsJsonTests
    {
        private const string _oneRow = "\"rows\": [\"...\"], \"legend\": { \".\": \"plain\" }";
        private static readonly string[] _plainRows = { "..." };
        private static readonly string[] _lavaRows = { ".l." };
        private static readonly string[] _waterRows = { "~.." };
        private static readonly string[] _twoRows = { "..f", "#.." };

        [Test]
        public void AnEmptyRulesFileGivesTheDefaults()
        {
            var rules = TacticsRulesJson.Parse("{}", "rules.json");

            Assert.That(rules.MinDamage, Is.EqualTo(TacticsRulesSpec.DefaultMinDamage));
            Assert.That(rules.CounterAttack, Is.EqualTo(TacticsRulesSpec.DefaultCounterAttack));
            Assert.That(rules.CounterMultiplier, Is.EqualTo(TacticsRulesSpec.DefaultCounterMultiplier));
            Assert.That(rules.TurnLimit, Is.EqualTo(TacticsRulesSpec.DefaultTurnLimit));
            Assert.That(rules.HasTurnLimit, Is.False, "a turn limit of 0 means no limit");
            Assert.That(rules.AutoEndTurn, Is.EqualTo(TacticsRulesSpec.DefaultAutoEndTurn));
            Assert.That(rules.EnemyStepSeconds, Is.EqualTo(TacticsRulesSpec.DefaultEnemyStepSeconds));
            Assert.That(rules.UnitMoveSpeed, Is.EqualTo(TacticsRulesSpec.DefaultUnitMoveSpeed));
            Assert.That(rules.CursorRepeatDelaySeconds, Is.EqualTo(TacticsRulesSpec.DefaultCursorRepeatDelaySeconds));
            Assert.That(rules.CursorRepeatIntervalSeconds, Is.EqualTo(TacticsRulesSpec.DefaultCursorRepeatIntervalSeconds));
            Assert.That(rules.CellSize, Is.EqualTo(TacticsRulesSpec.DefaultCellSize));
            Assert.That(rules.CellThickness, Is.EqualTo(TacticsRulesSpec.DefaultCellThickness));
            Assert.That(rules.UnitRadius, Is.EqualTo(TacticsRulesSpec.DefaultUnitRadius));
            Assert.That(rules.UnitHeight, Is.EqualTo(TacticsRulesSpec.DefaultUnitHeight));
            Assert.That(rules.CameraOffset, Is.EqualTo(TacticsRulesSpec.DefaultCameraOffset));
        }

        [Test]
        public void TheRulesFileOverridesWhatItWrites()
        {
            var rules = TacticsRulesJson.Parse(
                "{ \"minDamage\": 0, \"counterAttack\": false, \"counterMultiplier\": 0.5, \"turnLimit\": 20, \"autoEndTurn\": false, \"cellSize\": 2, \"unitRadius\": 0.8, \"unitHeight\": 2, \"cameraOffset\": [1, 12, -6] }",
                "rules.json");

            Assert.That(rules.MinDamage, Is.EqualTo(0));
            Assert.That(rules.CounterAttack, Is.False);
            Assert.That(rules.CounterMultiplier, Is.EqualTo(0.5f));
            Assert.That(rules.TurnLimit, Is.EqualTo(20));
            Assert.That(rules.HasTurnLimit, Is.True);
            Assert.That(rules.AutoEndTurn, Is.False);
            Assert.That(rules.CellSize, Is.EqualTo(2f));
            Assert.That(rules.UnitRadius, Is.EqualTo(0.8f));
            Assert.That(rules.UnitHeight, Is.EqualTo(2f));
            Assert.That(rules.CameraOffset, Is.EqualTo(new Vector3(1f, 12f, -6f)));
            Assert.That(rules.EnemyStepSeconds, Is.EqualTo(TacticsRulesSpec.DefaultEnemyStepSeconds), "an item not written keeps its default");
        }

        [TestCase("{ \"speed\": 1 }", "speed")]
        [TestCase("{ \"minDamage\": -1 }", "minDamage")]
        [TestCase("{ \"counterAttack\": 1 }", "counterAttack")]
        [TestCase("{ \"counterMultiplier\": -0.5 }", "counterMultiplier")]
        [TestCase("{ \"turnLimit\": 1.5 }", "turnLimit")]
        [TestCase("{ \"turnLimit\": -1 }", "turnLimit")]
        [TestCase("{ \"unitMoveSpeed\": 0 }", "unitMoveSpeed")]
        [TestCase("{ \"cursorRepeatIntervalSeconds\": 0 }", "cursorRepeatIntervalSeconds")]
        [TestCase("{ \"cellThickness\": 0 }", "cellThickness")]
        [TestCase("{ \"unitRadius\": 0.6 }", "unitRadius")]
        [TestCase("{ \"unitHeight\": 0.4 }", "unitHeight")]
        [TestCase("{ \"cameraOffset\": [0, -1, 0] }", "cameraOffset")]
        [TestCase("{ \"cameraOffset\": [0, 1] }", "cameraOffset")]
        public void TheRulesFileNamesTheItemItRefuses(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => TacticsRulesJson.Parse(json, "rules.json"));

            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.SourceName, Is.EqualTo("rules.json"));
        }

        [Test]
        public void TheTerrainFileListsKindsByIdAndFallsBackToTheDefaults()
        {
            var catalog = TacticsTerrainJson.Parse(
                "{ \"terrain\": [ { \"id\": \"swamp\", \"moveCost\": 3, \"defense\": -1, \"visualId\": \"terrain.swamp\" }, { \"id\": \"lava\", \"passable\": false } ] }",
                "terrain.json");

            Assert.That(catalog.Terrain, Has.Count.EqualTo(2));
            var swamp = catalog.Find("swamp");
            Assert.That(swamp.MoveCost, Is.EqualTo(3));
            Assert.That(swamp.Defense, Is.EqualTo(-1));
            Assert.That(swamp.Passable, Is.EqualTo(TacticsTerrainSpec.DefaultPassable));
            Assert.That(swamp.VisualId, Is.EqualTo("terrain.swamp"));
            var lava = catalog.Find("lava");
            Assert.That(lava.Passable, Is.False);
            Assert.That(lava.MoveCost, Is.EqualTo(TacticsTerrainSpec.DefaultMoveCost));
            Assert.That(lava.Defense, Is.EqualTo(TacticsTerrainSpec.DefaultDefense));
            Assert.That(lava.VisualId, Is.Empty);
            Assert.That(catalog.Contains("plain"), Is.False);

            Assert.That(TacticsTerrainJson.Parse("{}", "terrain.json"), Is.SameAs(TacticsTerrainCatalog.Default));
            Assert.That(TacticsTerrainJson.Parse("{ \"terrain\": [] }", "terrain.json").Terrain, Is.Empty);
        }

        [TestCase("{ \"tiles\": [] }", "tiles")]
        [TestCase("{ \"terrain\": {} }", "terrain")]
        [TestCase("{ \"terrain\": [ { \"moveCost\": 1 } ] }", "terrain[0].id")]
        [TestCase("{ \"terrain\": [ { \"id\": \"a\" }, { \"id\": \"a\" } ] }", "terrain[1].id")]
        [TestCase("{ \"terrain\": [ { \"id\": \"a\", \"moveCost\": 0 } ] }", "terrain[0].moveCost")]
        [TestCase("{ \"terrain\": [ { \"id\": \"a\", \"passable\": \"no\" } ] }", "terrain[0].passable")]
        [TestCase("{ \"terrain\": [ { \"id\": \"a\", \"defense\": 0.5 } ] }", "terrain[0].defense")]
        [TestCase("{ \"terrain\": [ { \"id\": \"a\", \"height\": 1 } ] }", "terrain[0].height")]
        public void TheTerrainFileNamesTheItemItRefuses(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => TacticsTerrainJson.Parse(json, "terrain.json"));

            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.SourceName, Is.EqualTo("terrain.json"));
        }

        [Test]
        public void TheUnitFileListsKindsByIdAndFallsBackToTheDefaults()
        {
            var catalog = TacticsUnitJson.Parse(
                "{ \"units\": [ { \"id\": \"mage\", \"nameKey\": \"game.mage\", \"visualId\": \"unit.mage\", \"maxHealth\": 14, \"move\": 3, \"attack\": 11, \"defense\": 0, \"minRange\": 1, \"maxRange\": 3, \"aiId\": \"defensive\" }, { \"id\": \"scout\" } ] }",
                "units.json");

            Assert.That(catalog.Kinds, Has.Count.EqualTo(2));
            var mage = catalog.Find("mage");
            Assert.That(mage.NameKey, Is.EqualTo("game.mage"));
            Assert.That(mage.VisualId, Is.EqualTo("unit.mage"));
            Assert.That(mage.MaxHealth, Is.EqualTo(14));
            Assert.That(mage.Move, Is.EqualTo(3));
            Assert.That(mage.Attack, Is.EqualTo(11));
            Assert.That(mage.Defense, Is.EqualTo(0));
            Assert.That(mage.MinRange, Is.EqualTo(1));
            Assert.That(mage.MaxRange, Is.EqualTo(3));
            Assert.That(mage.AiId, Is.EqualTo("defensive"));

            var scout = catalog.Find("scout");
            Assert.That(scout.MaxHealth, Is.EqualTo(TacticsUnitSpec.DefaultMaxHealth));
            Assert.That(scout.Move, Is.EqualTo(TacticsUnitSpec.DefaultMove));
            Assert.That(scout.Attack, Is.EqualTo(TacticsUnitSpec.DefaultAttack));
            Assert.That(scout.Defense, Is.EqualTo(TacticsUnitSpec.DefaultDefense));
            Assert.That(scout.MinRange, Is.EqualTo(TacticsUnitSpec.DefaultMinRange));
            Assert.That(scout.MaxRange, Is.EqualTo(TacticsUnitSpec.DefaultMaxRange));
            Assert.That(scout.AiId, Is.EqualTo(TacticsUnitSpec.DefaultAiId), "without an aiId the kind uses the default ai");
            Assert.That(scout.NameKey, Is.Empty);

            Assert.That(TacticsUnitJson.Parse("{}", "units.json"), Is.SameAs(TacticsUnitCatalog.Default));
            Assert.That(TacticsUnitJson.Parse("{ \"units\": [] }", "units.json").Kinds, Is.Empty);
        }

        [TestCase("{ \"kinds\": [] }", "kinds")]
        [TestCase("{ \"units\": [ { \"maxHealth\": 3 } ] }", "units[0].id")]
        [TestCase("{ \"units\": [ { \"id\": \"a\" }, { \"id\": \"a\" } ] }", "units[1].id")]
        [TestCase("{ \"units\": [ { \"id\": \"a\", \"maxHealth\": 0 } ] }", "units[0].maxHealth")]
        [TestCase("{ \"units\": [ { \"id\": \"a\", \"move\": -1 } ] }", "units[0].move")]
        [TestCase("{ \"units\": [ { \"id\": \"a\", \"attack\": -1 } ] }", "units[0].attack")]
        [TestCase("{ \"units\": [ { \"id\": \"a\", \"defense\": -1 } ] }", "units[0].defense")]
        [TestCase("{ \"units\": [ { \"id\": \"a\", \"minRange\": 0 } ] }", "units[0].minRange")]
        [TestCase("{ \"units\": [ { \"id\": \"a\", \"minRange\": 2, \"maxRange\": 1 } ] }", "units[0].maxRange")]
        [TestCase("{ \"units\": [ { \"id\": \"a\", \"aiId\": 3 } ] }", "units[0].aiId")]
        public void TheUnitFileNamesTheItemItRefuses(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => TacticsUnitJson.Parse(json, "units.json"));

            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.SourceName, Is.EqualTo("units.json"));
        }

        [Test]
        public void TheAiFileListsProfilesByIdAndFallsBackToTheDefaults()
        {
            var catalog = TacticsAiJson.Parse(
                "{ \"profiles\": [ { \"id\": \"coward\", \"damageWeight\": 0.5, \"killWeight\": 2, \"dangerWeight\": 4, \"approachWeight\": 0, \"waitUntilInRange\": true }, { \"id\": \"plain\" } ] }",
                "ai.json");

            Assert.That(catalog.Profiles, Has.Count.EqualTo(2));
            var coward = catalog.Find("coward");
            Assert.That(coward.DamageWeight, Is.EqualTo(0.5f));
            Assert.That(coward.KillWeight, Is.EqualTo(2f));
            Assert.That(coward.DangerWeight, Is.EqualTo(4f));
            Assert.That(coward.ApproachWeight, Is.EqualTo(0f));
            Assert.That(coward.WaitUntilInRange, Is.True);

            var plain = catalog.Find("plain");
            Assert.That(plain.DamageWeight, Is.EqualTo(TacticsAiSpec.DefaultDamageWeight));
            Assert.That(plain.KillWeight, Is.EqualTo(TacticsAiSpec.DefaultKillWeight));
            Assert.That(plain.DangerWeight, Is.EqualTo(TacticsAiSpec.DefaultDangerWeight));
            Assert.That(plain.ApproachWeight, Is.EqualTo(TacticsAiSpec.DefaultApproachWeight));
            Assert.That(plain.WaitUntilInRange, Is.EqualTo(TacticsAiSpec.DefaultWaitUntilInRange));

            Assert.That(TacticsAiJson.Parse("{}", "ai.json"), Is.SameAs(TacticsAiCatalog.Default));
            Assert.That(TacticsAiJson.Parse("{ \"profiles\": [] }", "ai.json").Profiles, Is.Empty);
        }

        [TestCase("{ \"ai\": [] }", "ai")]
        [TestCase("{ \"profiles\": [ { \"killWeight\": 1 } ] }", "profiles[0].id")]
        [TestCase("{ \"profiles\": [ { \"id\": \"a\" }, { \"id\": \"a\" } ] }", "profiles[1].id")]
        [TestCase("{ \"profiles\": [ { \"id\": \"a\", \"damageWeight\": -1 } ] }", "profiles[0].damageWeight")]
        [TestCase("{ \"profiles\": [ { \"id\": \"a\", \"killWeight\": -1 } ] }", "profiles[0].killWeight")]
        [TestCase("{ \"profiles\": [ { \"id\": \"a\", \"dangerWeight\": -1 } ] }", "profiles[0].dangerWeight")]
        [TestCase("{ \"profiles\": [ { \"id\": \"a\", \"approachWeight\": -1 } ] }", "profiles[0].approachWeight")]
        [TestCase("{ \"profiles\": [ { \"id\": \"a\", \"waitUntilInRange\": \"yes\" } ] }", "profiles[0].waitUntilInRange")]
        public void TheAiFileNamesTheItemItRefuses(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => TacticsAiJson.Parse(json, "ai.json"));

            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.SourceName, Is.EqualTo("ai.json"));
        }

        [Test]
        public void TheMapFileReadsRowsALegendAndPlacements()
        {
            var map = TacticsMapJson.Parse(
                "{ \"rows\": [\"..f\", \"#..\"], \"legend\": { \".\": \"plain\", \"f\": \"forest\", \"#\": \"wall\", \"~\": \"water\" }, \"units\": [ { \"unitId\": \"swordsman\", \"team\": \"Player\", \"cell\": [0, 0] }, { \"unitId\": \"archer\", \"team\": \"Enemy\", \"cell\": [2, 1] } ] }",
                "map.json");

            Assert.That(map.Width, Is.EqualTo(3));
            Assert.That(map.Height, Is.EqualTo(2));
            Assert.That(map.Rows, Is.EqualTo(_twoRows));
            Assert.That(map.Legend, Has.Count.EqualTo(4), "a legend entry no row uses is kept");
            Assert.That(map.TerrainIdAt(new TacticsCell(2, 0)), Is.EqualTo("forest"));
            Assert.That(map.TerrainIdAt(new TacticsCell(0, 1)), Is.EqualTo("wall"));
            Assert.That(map.Contains(new TacticsCell(3, 0)), Is.False);
            Assert.That(map.Contains(new TacticsCell(0, -1)), Is.False);
            Assert.That(map.Units, Has.Count.EqualTo(2));
            Assert.That(map.Units[0].UnitId, Is.EqualTo("swordsman"));
            Assert.That(map.Units[0].Team, Is.EqualTo(TacticsTeam.Player));
            Assert.That(map.Units[0].Cell, Is.EqualTo(new TacticsCell(0, 0)));
            Assert.That(map.Units[1].Team, Is.EqualTo(TacticsTeam.Enemy));
            Assert.That(map.Units[1].Cell, Is.EqualTo(new TacticsCell(2, 1)));
        }

        [Test]
        public void TheMapFileUsesTheDefaultsForWhatItDoesNotWrite()
        {
            var empty = TacticsMapJson.Parse("{}", "map.json");

            Assert.That(empty.Rows, Is.EqualTo(TacticsMapSpec.DefaultRows));
            Assert.That(empty.Legend, Is.EquivalentTo(TacticsMapSpec.DefaultLegend));
            Assert.That(empty.Units, Has.Count.EqualTo(TacticsMapSpec.DefaultUnits.Count));

            var noUnits = TacticsMapJson.Parse("{ \"units\": [] }", "map.json");
            Assert.That(noUnits.Units, Is.Empty, "an empty units list places no unit");
            Assert.That(noUnits.Rows, Is.EqualTo(TacticsMapSpec.DefaultRows));
        }

        [TestCase("{ \"tiles\": [] }", "tiles")]
        [TestCase("{ \"rows\": [], \"units\": [] }", "rows")]
        [TestCase("{ \"rows\": [1], \"units\": [] }", "rows[0]")]
        [TestCase("{ \"rows\": [\"\"], \"units\": [] }", "rows[0]")]
        [TestCase("{ \"rows\": [\"...\", \"..\"], \"legend\": { \".\": \"plain\" }, \"units\": [] }", "rows[1]")]
        [TestCase("{ \"rows\": [\"...\", \".?.\"], \"legend\": { \".\": \"plain\" }, \"units\": [] }", "rows[1]")]
        [TestCase("{ \"legend\": [] }", "legend")]
        [TestCase("{ \"legend\": { \"ab\": \"plain\" } }", "legend.ab")]
        [TestCase("{ \"legend\": { \"x\": 1 } }", "legend.x")]
        [TestCase("{ \"rows\": [\"x\"], \"legend\": { \"x\": \" \" }, \"units\": [] }", "legend.x")]
        [TestCase("{ " + _oneRow + ", \"units\": [ { \"team\": \"Player\", \"cell\": [0, 0] } ] }", "units[0].unitId")]
        [TestCase("{ " + _oneRow + ", \"units\": [ { \"unitId\": \" \", \"team\": \"Player\", \"cell\": [0, 0] } ] }", "units[0].unitId")]
        [TestCase("{ " + _oneRow + ", \"units\": [ { \"unitId\": \"a\", \"cell\": [0, 0] } ] }", "units[0].team")]
        [TestCase("{ " + _oneRow + ", \"units\": [ { \"unitId\": \"a\", \"team\": \"Neutral\", \"cell\": [0, 0] } ] }", "units[0].team")]
        [TestCase("{ " + _oneRow + ", \"units\": [ { \"unitId\": \"a\", \"team\": \"Player\" } ] }", "units[0].cell")]
        [TestCase("{ " + _oneRow + ", \"units\": [ { \"unitId\": \"a\", \"team\": \"Player\", \"cell\": [1] } ] }", "units[0].cell")]
        [TestCase("{ " + _oneRow + ", \"units\": [ { \"unitId\": \"a\", \"team\": \"Player\", \"cell\": [0.5, 0] } ] }", "units[0].cell[0]")]
        [TestCase("{ " + _oneRow + ", \"units\": [ { \"unitId\": \"a\", \"team\": \"Player\", \"cell\": [3, 0] } ] }", "units[0].cell")]
        [TestCase("{ " + _oneRow + ", \"units\": [ { \"unitId\": \"a\", \"team\": \"Player\", \"cell\": [0, -1] } ] }", "units[0].cell")]
        [TestCase("{ " + _oneRow + ", \"units\": [ { \"unitId\": \"a\", \"team\": \"Player\", \"cell\": [1, 0] }, { \"unitId\": \"b\", \"team\": \"Enemy\", \"cell\": [1, 0] } ] }", "units[1].cell")]
        [TestCase("{ " + _oneRow + ", \"units\": [ { \"unitId\": \"a\", \"team\": \"Player\", \"cell\": [0, 0], \"facing\": 1 } ] }", "units[0].facing")]
        public void TheMapFileNamesTheItemItRefuses(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => TacticsMapJson.Parse(json, "map.json"));

            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.SourceName, Is.EqualTo("map.json"));
        }

        [Test]
        public void TheDefaultContentFitsTogether()
        {
            var content = TacticsContent.Default;

            Assert.That(content.Map.Width, Is.EqualTo(12));
            Assert.That(content.Map.Height, Is.EqualTo(10));
            Assert.That(content.TerrainAt(new TacticsCell(2, 0)).Id, Is.EqualTo(TacticsTerrainCatalog.MountainId));
            Assert.That(content.AiOf(content.Units.Find(TacticsUnitCatalog.ArmorId)).Id, Is.EqualTo(TacticsAiCatalog.DefensiveId));
            Assert.That(CountOf(content.Map, TacticsTeam.Player), Is.EqualTo(4));
            Assert.That(CountOf(content.Map, TacticsTeam.Enemy), Is.EqualTo(6));
        }


        [Test]
        public void TheContentRefusesReferencesThatDoNotMeet()
        {
            var twoUnits = new[]
            {
                new TacticsPlacement(TacticsUnitCatalog.SwordsmanId, TacticsTeam.Player, new TacticsCell(0, 0)),
                new TacticsPlacement(TacticsUnitCatalog.ArcherId, TacticsTeam.Enemy, new TacticsCell(2, 0)),
            };

            var unknownAi = new TacticsUnitCatalog(new[] { new TacticsUnitSpec(TacticsUnitCatalog.SwordsmanId, aiId: "ghost"), new TacticsUnitSpec(TacticsUnitCatalog.ArcherId) });
            Assert.That(
                Assert.Throws<System.ArgumentException>(() => Content(units: unknownAi, map: Map(_plainRows, twoUnits))).Message,
                Does.Contain("ghost"));

            Assert.That(
                Assert.Throws<System.ArgumentException>(() => Content(map: Map(_lavaRows, twoUnits, new Dictionary<char, string> { { '.', "plain" }, { 'l', "lava" } }))).Message,
                Does.Contain("lava"));

            var stranger = new[] { twoUnits[0], new TacticsPlacement("dragon", TacticsTeam.Enemy, new TacticsCell(2, 0)) };
            Assert.That(
                Assert.Throws<System.ArgumentException>(() => Content(map: Map(_plainRows, stranger))).Message,
                Does.Contain("dragon").And.Contain("units[1]"));

            Assert.That(
                Assert.Throws<System.ArgumentException>(() => Content(map: Map(_waterRows, twoUnits))).Message,
                Does.Contain("units[0]").And.Contain(TacticsTerrainCatalog.WaterId));

            var onlyPlayer = new[] { twoUnits[0] };
            var onlyEnemy = new[] { twoUnits[1] };
            Assert.Throws<System.ArgumentException>(() => Content(map: Map(_plainRows, onlyPlayer)));
            Assert.Throws<System.ArgumentException>(() => Content(map: Map(_plainRows, onlyEnemy)));
            Assert.DoesNotThrow(() => Content(map: Map(_plainRows, twoUnits)));
        }

        [Test]
        public void ReadingFallsBackFileByFileAndSaysWhy()
        {
            var problems = new List<string>();

            var content = TacticsContentJson.Read(
                new TacticsSource("{ \"minDamage\": 3 }", "rules.json"),
                new TacticsSource(null, "terrain.json"),
                new TacticsSource("{ \"units\": \"none\" }", "units.json"),
                new TacticsSource("{}", "ai.json"),
                new TacticsSource("{}", "map.json"),
                problems);

            Assert.That(content.Rules.MinDamage, Is.EqualTo(3), "a good file is used even when another is not");
            Assert.That(content.Terrain, Is.SameAs(TacticsTerrainCatalog.Default));
            Assert.That(content.Units, Is.SameAs(TacticsUnitCatalog.Default));
            Assert.That(content.Ai, Is.SameAs(TacticsAiCatalog.Default));
            Assert.That(problems, Has.Count.EqualTo(2));
            Assert.That(problems[0], Does.StartWith(TacticsLog.Tag).And.Contain("terrain.json"));
            Assert.That(problems[1], Does.StartWith(TacticsLog.Tag).And.Contain("units.json").And.Contain("'units'"));
        }

        [Test]
        public void AMapCharacterMissingFromTheLegendIsReportedWithItsRow()
        {
            var problems = new List<string>();

            var content = TacticsContentJson.Read(
                new TacticsSource("{}", "rules.json"),
                new TacticsSource("{}", "terrain.json"),
                new TacticsSource("{}", "units.json"),
                new TacticsSource("{}", "ai.json"),
                new TacticsSource("{ \"rows\": [\"...\", \".?.\"], \"legend\": { \".\": \"plain\" } }", "map.json"),
                problems);

            Assert.That(content.Map, Is.SameAs(TacticsMapSpec.Default));
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.Contain("map.json").And.Contain("'rows[1]'").And.Contain("'?'"));
        }

        [Test]
        public void ReadingFallsBackToEveryDefaultWhenTheFilesDoNotFitTogether()
        {
            var problems = new List<string>();

            var content = TacticsContentJson.Read(
                new TacticsSource("{}", "rules.json"),
                new TacticsSource("{}", "terrain.json"),
                new TacticsSource("{ \"units\": [ { \"id\": \"orphan\", \"aiId\": \"nobody\" } ] }", "units.json"),
                new TacticsSource("{}", "ai.json"),
                new TacticsSource("{}", "map.json"),
                problems);

            Assert.That(content, Is.SameAs(TacticsContent.Default));
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.StartWith(TacticsLog.Tag).And.Contain("nobody"));
        }

        private static TacticsContent Content(TacticsUnitCatalog units = null, TacticsMapSpec map = null)
        {
            return new TacticsContent(
                TacticsRulesSpec.Default, TacticsTerrainCatalog.Default, units ?? TacticsUnitCatalog.Default, TacticsAiCatalog.Default, map ?? TacticsMapSpec.Default);
        }

        private static TacticsMapSpec Map(string[] rows, IEnumerable<TacticsPlacement> units, IReadOnlyDictionary<char, string> legend = null)
        {
            return new TacticsMapSpec(rows, legend ?? TacticsMapSpec.DefaultLegend, units);
        }

        private static int CountOf(TacticsMapSpec map, TacticsTeam team)
        {
            var count = 0;
            foreach (var placement in map.Units)
            {
                if (placement.Team == team)
                {
                    count++;
                }
            }

            return count;
        }
    }
}
