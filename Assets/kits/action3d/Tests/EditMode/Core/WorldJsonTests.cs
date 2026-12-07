using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;
using NUnit.Framework;

namespace Action3D.Core.Tests
{
    public sealed class WorldJsonTests
    {
        private const string _source = "stages.json";

        private const string _small =
            "{ \"hub\": \"home\", \"stages\": ["
            + " { \"id\": \"home\", \"nameKey\": \"game.stage.home\", \"visualId\": \"stage.home\", \"start\": [0, 0, 0], \"fallLimit\": -10,"
            + "   \"blocks\": [ { \"min\": [-5, -1, -5], \"max\": [5, 0, 5] } ],"
            + "   \"doors\": [ { \"id\": \"door.away\", \"to\": \"away\", \"starsNeeded\": 1, \"min\": [2, 0, 2], \"max\": [3, 2, 3] } ] },"
            + " { \"id\": \"away\", \"start\": [0, 1, 0],"
            + "   \"platforms\": [ { \"id\": \"lift\", \"size\": [2, 0.5, 2], \"path\": [[0, 0, 0], [0, 4, 0]], \"speed\": 1.5 } ],"
            + "   \"checkpoints\": [ { \"id\": \"flag\", \"min\": [0, 0, 0], \"max\": [1, 2, 1], \"respawn\": [0.5, 0, 0.5] } ],"
            + "   \"stars\": [ { \"id\": \"away.star\", \"at\": [1, 2, 3] }, { \"id\": \"away.star.2\", \"at\": [4, 2, 3] } ],"
            + "   \"coins\": [ { \"id\": \"away.coin\", \"at\": [-1, 1, 0] } ],"
            + "   \"enemies\": [ { \"id\": \"away.walker\", \"kind\": \"walker\", \"at\": [3, 0, 3], \"patrol\": [[6, 0, 3], [6, 0, 6]] } ] }"
            + "] }";

        [Test]
        public void EveryItemWrittenIsRead()
        {
            var world = WorldJson.Parse(_small, _source);

            Assert.That(world.Hub.Id, Is.EqualTo("home"));
            Assert.That(world.TotalStars, Is.EqualTo(2));
            Assert.That(world.StageOfStar("away.star").Id, Is.EqualTo("away"));
            Assert.That(world.StageOfStar("nowhere"), Is.Null);

            var home = world.Find("home");
            Assert.That(home.NameKey, Is.EqualTo("game.stage.home"));
            Assert.That(home.VisualId, Is.EqualTo("stage.home"));
            Assert.That(home.FallLimit, Is.EqualTo(-10f));
            Assert.That(home.Blocks, Is.EqualTo(new[] { Stages.Box(-5f, -1f, -5f, 5f, 0f, 5f) }));
            var door = home.FindDoor("door.away");
            Assert.That(door.To, Is.EqualTo("away"));
            Assert.That(door.StarsNeeded, Is.EqualTo(1));
            Assert.That(door.Area, Is.EqualTo(Stages.Box(2f, 0f, 2f, 3f, 2f, 3f)));

            var away = world.Find("away");
            Assert.That(away.Start, Is.EqualTo(new Vector3(0f, 1f, 0f)));
            Assert.That(away.FallLimit, Is.EqualTo(StageSpec.DefaultFallLimit));
            Assert.That(away.Blocks, Is.Empty);
            Assert.That(away.Doors, Is.Empty);
            Assert.That(away.Platforms[0].Id, Is.EqualTo("lift"));
            Assert.That(away.Platforms[0].Size, Is.EqualTo(new Vector3(2f, 0.5f, 2f)));
            Assert.That(away.Platforms[0].Path, Is.EqualTo(new[] { Vector3.Zero, new Vector3(0f, 4f, 0f) }));
            Assert.That(away.Platforms[0].Speed, Is.EqualTo(1.5f));
            Assert.That(away.Checkpoints[0].Id, Is.EqualTo("flag"));
            Assert.That(away.Checkpoints[0].Area, Is.EqualTo(Stages.Box(0f, 0f, 0f, 1f, 2f, 1f)));
            Assert.That(away.Checkpoints[0].Respawn, Is.EqualTo(new Vector3(0.5f, 0f, 0.5f)));
            Assert.That(away.FindStar("away.star").At, Is.EqualTo(new Vector3(1f, 2f, 3f)));
            Assert.That(away.FindCoin("away.coin").At, Is.EqualTo(new Vector3(-1f, 1f, 0f)));
            var walker = away.FindEnemy("away.walker");
            Assert.That(walker.Kind, Is.EqualTo("walker"));
            Assert.That(walker.At, Is.EqualTo(new Vector3(3f, 0f, 3f)));
            Assert.That(walker.Route, Is.EqualTo(new[] { new Vector3(3f, 0f, 3f), new Vector3(6f, 0f, 3f), new Vector3(6f, 0f, 6f) }));
        }

        [Test]
        public void EachStageMakesItsOwnPlatforms()
        {
            var away = WorldJson.Parse(_small, _source).Find("away");

            var first = away.CreateStage(null);
            var second = away.CreateStage(null);
            first.Step(1f);

            Assert.That(first.Platforms[0], Is.Not.SameAs(second.Platforms[0]));
            Assert.That(second.Platforms[0].Center, Is.EqualTo(Vector3.Zero));
        }

        [Test]
        public void LeavingOutTheStagesUsesTheDefaultWorld()
        {
            Assert.That(WorldJson.Parse("{ }", _source), Is.SameAs(WorldSpec.Default));
        }

        [TestCase("{ \"stages\": [] }", "hub")]
        [TestCase("{ \"hub\": \"x\", \"stages\": [ { \"start\": [0, 0, 0] } ] }", "stages[0].id")]
        [TestCase("{ \"hub\": \"x\", \"stages\": [ { \"id\": \"x\" } ] }", "stages[0].start")]
        [TestCase("{ \"hub\": \"x\", \"stages\": [ { \"id\": \"x\", \"start\": [0, 0] } ] }", "stages[0].start")]
        [TestCase("{ \"hub\": \"x\", \"stages\": [ { \"id\": \"x\", \"start\": [0, -30, 0] } ] }", "stages[0].start")]
        [TestCase("{ \"hub\": \"x\", \"stages\": [ { \"id\": \"x\", \"start\": [0, 0, 0], \"blocks\": [ { \"min\": [0, 0, 0], \"max\": [1, 0, 1] } ] } ] }", "stages[0].blocks[0].max")]
        [TestCase("{ \"hub\": \"x\", \"stages\": [ { \"id\": \"x\", \"start\": [0, 0, 0], \"platforms\": [ { \"id\": \"p\", \"size\": [1, 1, 1], \"path\": [[0, 0, 0]], \"speed\": 1 } ] } ] }", "stages[0].platforms[0].path")]
        [TestCase("{ \"hub\": \"x\", \"stages\": [ { \"id\": \"x\", \"start\": [0, 0, 0], \"platforms\": [ { \"id\": \"p\", \"size\": [1, 1, 1], \"path\": [[0, 0, 0], [1, 0]], \"speed\": 1 } ] } ] }", "stages[0].platforms[0].path[1]")]
        [TestCase("{ \"hub\": \"x\", \"stages\": [ { \"id\": \"x\", \"start\": [0, 0, 0], \"platforms\": [ { \"id\": \"p\", \"size\": [1, 1, 1], \"speed\": 1 } ] } ] }", "stages[0].platforms[0].path")]
        [TestCase("{ \"hub\": \"x\", \"stages\": [ { \"id\": \"x\", \"start\": [0, 0, 0], \"enemies\": [ { \"id\": \"e\", \"kind\": \"walker\", \"at\": [0, 0, 0], \"patrol\": [[1, 0, 1], 2] } ] } ] }", "stages[0].enemies[0].patrol[1]")]
        [TestCase("{ \"hub\": \"x\", \"stages\": [ { \"id\": \"x\", \"start\": [0, 0, 0], \"stars\": [ { \"id\": \"s\", \"at\": [0, 0, 0] }, { \"id\": \"s\", \"at\": [0, 0, 0] } ] } ] }", "stages[0].stars")]
        [TestCase("{ \"hub\": \"x\", \"stages\": [ { \"id\": \"x\", \"start\": [0, 0, 0], \"doors\": [ { \"id\": \"d\", \"to\": \"x\", \"starsNeeded\": -1, \"min\": [0, 0, 0], \"max\": [1, 1, 1] } ] } ] }", "stages[0].doors[0].starsNeeded")]
        [TestCase("{ \"hub\": \"x\", \"stages\": [ { \"id\": \"x\", \"start\": [0, 0, 0], \"goal\": 1 } ] }", "stages[0].goal")]
        [TestCase("{ \"hub\": \"elsewhere\", \"stages\": [ { \"id\": \"x\", \"start\": [0, 0, 0], \"stars\": [ { \"id\": \"s\", \"at\": [0, 0, 0] } ] } ] }", "hub")]
        [TestCase("{ \"hub\": \"x\", \"stages\": [ { \"id\": \"x\", \"start\": [0, 0, 0] } ] }", "stages")]
        public void AWorldThatDoesNotFitNamesItsItem(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => WorldJson.Parse(json, _source));

            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.SourceName, Is.EqualTo(_source));
        }

        [Test]
        public void ContentThatDoesNotFitTogetherFallsBackToTheDefaults()
        {
            var problems = new List<string>();
            var stages = "{ \"hub\": \"x\", \"stages\": [ { \"id\": \"x\", \"start\": [0, 0, 0],"
                + " \"stars\": [ { \"id\": \"s\", \"at\": [0, 1, 5] } ],"
                + " \"enemies\": [ { \"id\": \"e\", \"kind\": \"dragon\", \"at\": [0, 0, 3] } ] } ] }";

            var content = ContentJson.Read(new ContentSource("{ }", "tuning.json"), new ContentSource("{ }", "enemies.json"), new ContentSource(stages, _source), problems);

            Assert.That(content, Is.SameAs(Content.Default));
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.StartWith("[Action3D] the JSON files do not fit together (").And.Contain("'dragon'"));
        }

        [Test]
        public void AMissingOrBrokenFileFallsBackForThatFileOnly()
        {
            var problems = new List<string>();

            var content = ContentJson.Read(
                new ContentSource("{ \"runSpeed\": 5 }", "tuning.json"), new ContentSource(null, "Action3D/enemies"), new ContentSource("{ \"hub\": 1, \"stages\": [] }", _source), problems);

            Assert.That(content.Spec.RunSpeed, Is.EqualTo(5f));
            Assert.That(content.Enemies, Is.SameAs(EnemyCatalog.Default));
            Assert.That(content.World, Is.SameAs(WorldSpec.Default));
            Assert.That(problems, Has.Count.EqualTo(2));
            Assert.That(problems[0], Is.EqualTo("[Action3D] no 'Action3D/enemies' was found; using the built-in defaults"));
            Assert.That(problems[1], Does.StartWith("[Action3D] ").And.Contain("hub").And.EndWith("; using the built-in defaults"));
        }
    }
}
