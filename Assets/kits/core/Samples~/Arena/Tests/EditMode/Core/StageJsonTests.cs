using System;
using System.Linq;
using System.Numerics;
using GameKit.Core;
using GameKit.World;
using NUnit.Framework;

namespace GameKit.Samples.Arena.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Samples.Arena.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class StageJsonTests
    {
        private const string _source = "stages.json";

        private const string _spawns = "\"spawns\": [[0, -4], [0, 4]]";

        // 定数配列を直接渡すと CA1861 になるので、欄に置く
        private static readonly string[] _builtInIds = { StageSpec.OpenId, StageSpec.PillarsId, StageSpec.CrossfireId };

        private static readonly Team[] _alternating = { Team.Alpha, Team.Bravo, Team.Alpha };

        private static readonly Team[] _pairs = { Team.Alpha, Team.Alpha, Team.Bravo, Team.Bravo };

        private static readonly Team[] _onlyAlpha = { Team.Alpha, Team.Alpha };

        private static readonly Team[] _oneTeam = { Team.Alpha };

        private static readonly Team[] _unknownTeam = { Team.Alpha, (Team)9 };

        [Test]
        public void EveryItemOfAStageIsRead()
        {
            var stages = StageJson.Parse(
                "{ \"stages\": [ { \"id\": \"stage.a\", \"nameKey\": \"key.stage.a\", \"width\": 30, \"depth\": 20, \"wallHeight\": 5, \"wallThickness\": 2, "
                + "\"spawns\": [[-3, -6], [3, 6]], \"obstacles\": [ { \"center\": [1, 2, 3], \"size\": [4, 5, 6] } ] } ] }",
                _source);

            Assert.That(stages, Has.Count.EqualTo(1));
            var stage = stages[0];
            Assert.That(stage.Id, Is.EqualTo("stage.a"));
            Assert.That(stage.NameKey, Is.EqualTo("key.stage.a"));
            Assert.That(stage.Width, Is.EqualTo(30f));
            Assert.That(stage.Depth, Is.EqualTo(20f));
            Assert.That(stage.WallHeight, Is.EqualTo(5f));
            Assert.That(stage.WallThickness, Is.EqualTo(2f));
            Assert.That(stage.Spawns, Is.EqualTo(new[] { new Vector2(-3f, -6f), new Vector2(3f, 6f) }));
            Assert.That(stage.Obstacles, Has.Count.EqualTo(1));
            Assert.That(stage.Obstacles[0].Center, Is.EqualTo(new Vector3(1f, 2f, 3f)));
            Assert.That(stage.Obstacles[0].Size, Is.EqualTo(new Vector3(4f, 5f, 6f)));
            Assert.That(stage.Obstacles[0].HalfExtents, Is.EqualTo(new Vector3(2f, 2.5f, 3f)));
        }

        [Test]
        public void ItemsLeftOutOfAStageAreTheDefaults()
        {
            var stage = StageJson.Parse("{ \"stages\": [ { \"id\": \"a\", \"width\": 10, \"depth\": 10, " + _spawns + " } ] }", _source)[0];

            Assert.That(stage.NameKey, Is.Empty);
            Assert.That(stage.WallHeight, Is.EqualTo(StageSpec.DefaultWallHeight));
            Assert.That(stage.WallThickness, Is.EqualTo(StageSpec.DefaultWallThickness));
            Assert.That(stage.Obstacles, Is.Empty);
        }

        [Test]
        public void StagesLeftOutAreTheBuiltInStages()
        {
            var stages = StageJson.Parse("{}", _source);

            Assert.That(stages, Is.SameAs(StageSpec.Defaults));
            Assert.That(stages.Select(s => s.Id), Is.EqualTo(_builtInIds));
        }

        [Test]
        public void TheBuiltInStagesAreOneOpenOneWithObstaclesAndOneForTwoOnTwo()
        {
            Assert.That(StageSpec.Defaults[0].Obstacles, Is.Empty);
            Assert.That(StageSpec.Defaults[1].Obstacles, Is.Not.Empty);
            Assert.That(StageSpec.Defaults[2].SpawnTeams, Is.EqualTo(_pairs));
            Assert.That(StageSpec.Defaults[2].CountSpawns(Team.Alpha), Is.EqualTo(2));
            Assert.That(StageSpec.Defaults[2].CountSpawns(Team.Bravo), Is.EqualTo(2));
        }

        [Test]
        public void SpawnTeamsAreReadOrElseTheSpawnsAlternateBetweenTheTeams()
        {
            var json = "{ \"stages\": [ { \"id\": \"a\", \"width\": 20, \"depth\": 20, \"spawns\": [[-2, -6], [2, -6], [-2, 6], [2, 6]], "
                + "\"spawnTeams\": [\"Alpha\", \"Alpha\", \"Bravo\", \"Bravo\"] }, "
                + "{ \"id\": \"b\", \"width\": 20, \"depth\": 20, \"spawns\": [[0, -6], [0, 6], [4, 0]] } ] }";

            var stages = StageJson.Parse(json, _source);

            Assert.That(stages[0].SpawnTeams, Is.EqualTo(_pairs));
            Assert.That(stages[0].SpawnIndexOf(Team.Bravo, 1), Is.EqualTo(3));
            Assert.That(stages[0].SpawnIndexOf(Team.Bravo, 2), Is.EqualTo(-1), "there is no third Bravo spawn");
            Assert.That(stages[1].SpawnTeams, Is.EqualTo(_alternating), "a stage without spawnTeams reads as before");
        }

        [Test]
        public void SpawnTeamsThatDoNotMatchTheSpawnsOrLeaveATeamOutAreRefused()
        {
            var spawns = new[] { new Vector2(0f, -1f), new Vector2(0f, 1f) };

            Assert.Throws<ArgumentException>(() => new StageSpec("a", null, 10f, 10f, spawns, spawnTeams: _oneTeam));
            Assert.Throws<ArgumentException>(() => new StageSpec("a", null, 10f, 10f, spawns, spawnTeams: _onlyAlpha));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StageSpec("a", null, 10f, 10f, spawns, spawnTeams: _unknownTeam));
        }

        [TestCase("{ \"stages\": [] }", "stages")]
        [TestCase("{ \"stages\": 1 }", "stages")]
        [TestCase("{ \"stage\": [] }", "stage")]
        [TestCase("{ \"stages\": [ { \"width\": 10, \"depth\": 10, " + _spawns + " } ] }", "stages[0].id")]
        [TestCase("{ \"stages\": [ { \"id\": \" \", \"width\": 10, \"depth\": 10, " + _spawns + " } ] }", "stages[0].id")]
        [TestCase("{ \"stages\": [ { \"id\": \"a\", \"depth\": 10, " + _spawns + " } ] }", "stages[0].width")]
        [TestCase("{ \"stages\": [ { \"id\": \"a\", \"width\": 10, " + _spawns + " } ] }", "stages[0].depth")]
        [TestCase("{ \"stages\": [ { \"id\": \"a\", \"width\": 0, \"depth\": 10, " + _spawns + " } ] }", "stages[0].width")]
        [TestCase("{ \"stages\": [ { \"id\": \"a\", \"width\": 10, \"depth\": -1, " + _spawns + " } ] }", "stages[0].depth")]
        [TestCase("{ \"stages\": [ { \"id\": \"a\", \"width\": 10, \"depth\": 10, \"wallHeight\": 0, " + _spawns + " } ] }", "stages[0].wallHeight")]
        [TestCase("{ \"stages\": [ { \"id\": \"a\", \"width\": 10, \"depth\": 10, \"wallThickness\": -1, " + _spawns + " } ] }", "stages[0].wallThickness")]
        [TestCase("{ \"stages\": [ { \"id\": \"a\", \"width\": 10, \"depth\": 10 } ] }", "stages[0].spawns")]
        [TestCase("{ \"stages\": [ { \"id\": \"a\", \"width\": 10, \"depth\": 10, \"spawns\": [[0, 0]] } ] }", "stages[0].spawns")]
        [TestCase("{ \"stages\": [ { \"id\": \"a\", \"width\": 10, \"depth\": 10, " + _spawns + ", \"spawnTeams\": [\"Alpha\"] } ] }", "stages[0].spawnTeams")]
        [TestCase("{ \"stages\": [ { \"id\": \"a\", \"width\": 10, \"depth\": 10, " + _spawns + ", \"spawnTeams\": [\"Bravo\", \"Bravo\"] } ] }", "stages[0].spawnTeams")]
        [TestCase("{ \"stages\": [ { \"id\": \"a\", \"width\": 10, \"depth\": 10, " + _spawns + ", \"spawnTeams\": [\"Alpha\", \"Gamma\"] } ] }", "stages[0].spawnTeams")]
        [TestCase("{ \"stages\": [ { \"id\": \"a\", \"width\": 10, \"depth\": 10, " + _spawns + ", \"spawnTeams\": \"Alpha\" } ] }", "stages[0].spawnTeams")]
        [TestCase("{ \"stages\": [ { \"id\": \"a\", \"width\": 10, \"depth\": 10, \"spawns\": [[0, -4], [0, 5]] } ] }", "stages[0].spawns")]
        [TestCase("{ \"stages\": [ { \"id\": \"a\", \"width\": 10, \"depth\": 10, \"spawns\": [[1, 1], [1, 1]] } ] }", "stages[0].spawns")]
        [TestCase("{ \"stages\": [ { \"id\": \"a\", \"width\": 10, \"depth\": 10, \"spawns\": [[0, -4], [0]] } ] }", "stages[0].spawns[1]")]
        [TestCase("{ \"stages\": [ { \"id\": \"a\", \"width\": 10, \"depth\": 10, \"spawns\": [[0, -4], [0, \"x\"]] } ] }", "stages[0].spawns[1][1]")]
        [TestCase("{ \"stages\": [ { \"id\": \"a\", \"width\": 10, \"depth\": 10, " + _spawns + ", \"obstacles\": [ { \"size\": [1, 1, 1] } ] } ] }",
            "stages[0].obstacles[0].center")]
        [TestCase("{ \"stages\": [ { \"id\": \"a\", \"width\": 10, \"depth\": 10, " + _spawns + ", \"obstacles\": [ { \"center\": [0, 1, 0] } ] } ] }",
            "stages[0].obstacles[0].size")]
        [TestCase("{ \"stages\": [ { \"id\": \"a\", \"width\": 10, \"depth\": 10, " + _spawns + ", \"obstacles\": [ { \"center\": [0, 1, 0], \"size\": [1, 0, 1] } ] } ] }",
            "stages[0].obstacles[0].size")]
        [TestCase("{ \"stages\": [ { \"id\": \"a\", \"width\": 10, \"depth\": 10, " + _spawns + ", \"obstacles\": [ { \"center\": [0, 1], \"size\": [1, 1, 1] } ] } ] }",
            "stages[0].obstacles[0].center")]
        [TestCase("{ \"stages\": [ { \"id\": \"a\", \"width\": 10, \"depth\": 10, " + _spawns + ", \"obstacles\": [ { \"center\": [0, 1, 0], \"size\": [1, 1, 1], \"color\": 1 } ] } ] }",
            "stages[0].obstacles[0].color")]
        [TestCase("{ \"stages\": [ { \"id\": \"a\", \"width\": 10, \"depth\": 10, " + _spawns + ", \"height\": 3 } ] }", "stages[0].height")]
        public void StagesThatDoNotFitNameTheItem(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => StageJson.Parse(json, _source));

            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.SourceName, Is.EqualTo(_source));
        }

        [Test]
        public void AStageIdUsedTwiceNamesTheSecond()
        {
            var stage = "{ \"id\": \"a\", \"width\": 10, \"depth\": 10, " + _spawns + " }";

            var e = Assert.Throws<TuningJsonException>(() => StageJson.Parse("{ \"stages\": [ " + stage + ", " + stage + " ] }", _source));

            Assert.That(e.Item, Is.EqualTo("stages[1].id"));
            Assert.That(e.Message, Does.Contain("id 'a' is used by more than one stage"));
        }

        [Test]
        public void ASpawnThatIsNotAPointOnTheFloorNamesTheXAndZAxes()
        {
            var e = Assert.Throws<TuningJsonException>(
                () => StageJson.Parse("{ \"stages\": [ { \"id\": \"a\", \"width\": 10, \"depth\": 10, \"spawns\": [[0, -4], [0, 4, 1]] } ] }", _source));

            Assert.That(e.Item, Is.EqualTo("stages[0].spawns[1]"));
            Assert.That(e.Message, Does.Contain("must be an array of 2 numbers (x, z)"));
        }

        [Test]
        public void TheStageIsWalledInWithTheFloorTopAtZeroAndHoldsEveryObstacle()
        {
            var spec = new StageSpec(
                "a", null, 10f, 20f, new[] { new Vector2(0f, -5f), new Vector2(0f, 5f) },
                new[] { new StageBox(new Vector3(0f, 1f, 0f), new Vector3(2f, 2f, 2f)) }, wallHeight: 4f, wallThickness: 1f);

            var stage = new Stage(spec);
            var world = new BvhWorldCollision(stage.Map);

            Assert.That(stage.Map.Colliders, Has.Count.EqualTo(6), "the floor, four walls and the obstacle");
            Assert.That(stage.Walls, Has.Count.EqualTo(4));
            Assert.That(stage.Obstacles, Has.Count.EqualTo(1));
            Assert.That(stage.Floor.Max.Y, Is.EqualTo(0f));
            Assert.That(stage.SpawnOf(1, 0.25f), Is.EqualTo(new Vector3(0f, 0.25f, 5f)));
            Assert.Throws<ArgumentOutOfRangeException>(() => stage.SpawnOf(2, 0f));

            AssertRay(world, new Vector3(0f, 1f, -5f), Vector3.UnitZ, 4f, "the obstacle stands between the spawns");
            AssertRay(world, new Vector3(3f, 1f, 0f), Vector3.UnitX, 2f, "the right wall stands at half the width");
            AssertRay(world, new Vector3(-3f, 1f, 0f), -Vector3.UnitX, 2f, "the left wall stands at half the width");
            AssertRay(world, new Vector3(3f, 1f, 5f), Vector3.UnitZ, 5f, "the far wall stands at half the depth");
            AssertRay(world, new Vector3(3f, 1f, -5f), -Vector3.UnitZ, 5f, "the near wall stands at half the depth");
            AssertRay(world, new Vector3(3f, 1f, 5f), -Vector3.UnitY, 1f, "the floor top is at zero");
            Assert.That(world.Raycast(new Vector3(3f, 5f, 5f), Vector3.UnitX, 10f, Stage.LayerMask, out _), Is.False, "the walls end at the wall height");
        }

        [Test]
        public void BadStagesAreRefused()
        {
            var spawns = new[] { new Vector2(0f, -1f), new Vector2(0f, 1f) };
            Assert.Throws<ArgumentException>(() => new StageSpec(" ", null, 10f, 10f, spawns));
            Assert.Throws<ArgumentNullException>(() => new StageSpec("a", null, 10f, 10f, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StageSpec("a", null, float.NaN, 10f, spawns));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StageSpec("a", null, 10f, float.PositiveInfinity, spawns));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StageSpec("a", null, 10f, 10f, new[] { new Vector2(float.NaN, 0f), new Vector2(0f, 1f) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StageBox(new Vector3(float.NaN, 0f, 0f), Vector3.One));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StageBox(Vector3.Zero, new Vector3(1f, float.PositiveInfinity, 1f)));
            Assert.Throws<ArgumentNullException>(() => new Stage(null));
        }

        private static void AssertRay(BvhWorldCollision world, Vector3 origin, Vector3 direction, float distance, string message)
        {
            Assert.That(world.Raycast(origin, direction, 100f, Stage.LayerMask, out var hit), Is.True, message);
            Assert.That(hit.Distance, Is.EqualTo(distance).Within(1e-4f), message);
        }
    }
}
