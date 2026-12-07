using System.Numerics;
using GameKit.Core;
using NUnit.Framework;

namespace RailShooter.Core.Tests
{
    public sealed class StageJsonTests
    {
        [Test]
        public void AStageIsReadWithItsSpawnsInDistanceOrder()
        {
            var catalog = Parse(
                "{'stages':[{'id':'run','pathId':'canyon','bossId':'gate'," +
                "'spawns':[{'at':200,'enemyId':'b'},{'at':100,'enemyId':'a','ahead':30,'offset':[2,-1]},{'at':200,'enemyId':'c'}]," +
                "'rings':[{'at':150,'offset':[0,3]}]}]}");

            var stage = catalog.Find("run");

            Assert.That(stage.PathId, Is.EqualTo("canyon"));
            Assert.That(stage.BossId, Is.EqualTo("gate"));
            Assert.That(stage.Spawns, Has.Count.EqualTo(3));
            Assert.That(stage.Spawns[0].EnemyId, Is.EqualTo("a"));
            Assert.That(stage.Spawns[0].At, Is.EqualTo(100f));
            Assert.That(stage.Spawns[0].Ahead, Is.EqualTo(30f));
            Assert.That(stage.Spawns[0].Offset, Is.EqualTo(new Vector2(2f, -1f)));
            Assert.That(stage.Spawns[1].EnemyId, Is.EqualTo("b"), "spawns at the same distance keep their written order");
            Assert.That(stage.Spawns[2].EnemyId, Is.EqualTo("c"));
            Assert.That(stage.Spawns[1].Ahead, Is.EqualTo(SpawnSpec.DefaultAhead));
            Assert.That(stage.Spawns[1].Offset, Is.EqualTo(Vector2.Zero));
            Assert.That(stage.Rings[0].At, Is.EqualTo(150f));
            Assert.That(stage.Rings[0].Offset, Is.EqualTo(new Vector2(0f, 3f)));
        }

        [Test]
        public void AStageWithoutABossOrSpawnsIsRead()
        {
            var stage = Parse("{'stages':[{'id':'run','pathId':'canyon'}]}").Find("run");

            Assert.That(stage.HasBoss, Is.False);
            Assert.That(stage.Spawns, Is.Empty);
            Assert.That(stage.Rings, Is.Empty);
        }

        [TestCase("{'stages':[{'pathId':'p'}]}", "stages[0].id")]
        [TestCase("{'stages':[{'id':'s'}]}", "stages[0].pathId")]
        [TestCase("{'stages':[{'id':'s','pathId':'p','spawns':[{'enemyId':'a'}]}]}", "stages[0].spawns[0].at")]
        [TestCase("{'stages':[{'id':'s','pathId':'p','spawns':[{'at':-1,'enemyId':'a'}]}]}", "stages[0].spawns[0].at")]
        [TestCase("{'stages':[{'id':'s','pathId':'p','spawns':[{'at':1}]}]}", "stages[0].spawns[0].enemyId")]
        [TestCase("{'stages':[{'id':'s','pathId':'p','spawns':[{'at':1,'enemyId':'a','offset':[1]}]}]}", "stages[0].spawns[0].offset")]
        [TestCase("{'stages':[{'id':'s','pathId':'p','rings':[{'at':0}]}]}", "stages[0].rings[0].at")]
        [TestCase("{'stages':[{'id':'s','pathId':'p','rings':[{'at':5,'radius':2}]}]}", "stages[0].rings[0].radius")]
        [TestCase("{'stages':[{'id':'s','pathId':'p','boss':'b'}]}", "stages[0].boss")]
        [TestCase("{'stages':[{'id':'s','pathId':'p'},{'id':'s','pathId':'p'}]}", "stages[1].id")]
        public void AWrongItemIsRefusedWithItsPath(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => Parse(json));

            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.SourceName, Is.EqualTo("stages.json"));
        }

        [Test]
        public void TheRefusalsNameTheRepeatedIdAndTheBadOffset()
        {
            var repeated = Assert.Throws<TuningJsonException>(() => Parse("{'stages':[{'id':'s','pathId':'p'},{'id':'s','pathId':'p'}]}"));
            var shortOffset = Assert.Throws<TuningJsonException>(() => Parse("{'stages':[{'id':'s','pathId':'p','rings':[{'at':5,'offset':[1]}]}]}"));

            Assert.That(repeated.Message, Does.Contain("id 's' is used by more than one stage"));
            Assert.That(shortOffset.Item, Is.EqualTo("stages[0].rings[0].offset"));
            Assert.That(shortOffset.Message, Does.Contain("must be an array of 2 numbers (x, y)"));
        }

        [Test]
        public void AnUnwrittenOffsetIsTheMiddleOfThePath()
        {
            var stage = Parse("{'stages':[{'id':'s','pathId':'p','rings':[{'at':5}]}]}").Find("s");

            Assert.That(stage.Rings[0].Offset, Is.EqualTo(System.Numerics.Vector2.Zero));
        }

        private static StageCatalog Parse(string json)
        {
            return StageJson.Parse(json.Replace('\'', '"'), "stages.json");
        }
    }
}
