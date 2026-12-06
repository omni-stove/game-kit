using System;
using System.Numerics;
using GameKit.Core;
using NUnit.Framework;

namespace Shmup.Core.Tests
{
    public sealed class StageJsonTests
    {
        [Test]
        public void TheSpawnsAndTheBossAreRead()
        {
            var stage = Parse(
                "{'spawns':[{'at':1.5,'enemyId':'bee','path':[[10,500],[10,300],[-30,200]]}]," +
                "'boss':{'at':3,'enemyId':'queen','path':[[192,520],[192,360]]}}");

            Assert.That(stage.Spawns, Has.Count.EqualTo(1));
            Assert.That(stage.Spawns[0].At, Is.EqualTo(1.5f));
            Assert.That(stage.Spawns[0].EnemyId, Is.EqualTo("bee"));
            Assert.That(stage.Spawns[0].Path, Is.EqualTo(new[] { new Vector2(10f, 500f), new Vector2(10f, 300f), new Vector2(-30f, 200f) }));
            Assert.That(stage.Boss.At, Is.EqualTo(3f));
            Assert.That(stage.Boss.EnemyId, Is.EqualTo("queen"));
            Assert.That(stage.Boss.Path, Is.EqualTo(new[] { new Vector2(192f, 520f), new Vector2(192f, 360f) }));
        }

        [Test]
        public void TheSpawnsAreOrderedByTime()
        {
            var stage = Parse(
                "{'spawns':[{'at':2,'enemyId':'c','path':[[0,0],[1,1]]},{'at':1,'enemyId':'a','path':[[0,0],[1,1]]},{'at':2,'enemyId':'d','path':[[0,0],[1,1]]}," +
                "{'at':1,'enemyId':'b','path':[[0,0],[1,1]]}],'boss':{'enemyId':'z','path':[[0,0]]}}");

            Assert.That(stage.Spawns[0].EnemyId, Is.EqualTo("a"));
            Assert.That(stage.Spawns[1].EnemyId, Is.EqualTo("b"));
            Assert.That(stage.Spawns[2].EnemyId, Is.EqualTo("c"));
            Assert.That(stage.Spawns[3].EnemyId, Is.EqualTo("d"));
        }

        [Test]
        public void NoSpawnsIsABossOnlyStage()
        {
            var stage = Parse("{'boss':{'enemyId':'z','path':[[100,300]]}}");

            Assert.That(stage.Spawns, Is.Empty);
            Assert.That(stage.Boss.At, Is.Zero);
            Assert.That(stage.Boss.Path, Has.Count.EqualTo(1));
        }

        [TestCase("{}", "boss")]
        [TestCase("{'boss':{'path':[[0,0]]}}", "boss.enemyId")]
        [TestCase("{'boss':{'enemyId':'z'}}", "boss.path")]
        [TestCase("{'boss':{'enemyId':'z','path':[]}}", "boss.path")]
        [TestCase("{'boss':{'enemyId':'z','path':[[0,0]],'at':-1}}", "boss.at")]
        [TestCase("{'boss':{'enemyId':'z','path':[[0]]}}", "boss.path[0]")]
        [TestCase("{'boss':{'enemyId':'z','path':[[0,0]]},'spawns':[{'enemyId':'a','path':[[0,0]]}]}", "spawns[0].path")]
        [TestCase("{'boss':{'enemyId':'z','path':[[0,0]]},'spawns':[{'enemyId':'a','path':[[0,0],[1,'x']]}]}", "spawns[0].path[1][1]")]
        [TestCase("{'boss':{'enemyId':'z','path':[[0,0]]},'spawns':[{'enemyId':'a','path':[[0,0],[1,1]],'hp':3}]}", "spawns[0].hp")]
        [TestCase("{'boss':{'enemyId':'z','path':[[0,0]]},'waves':[]}", "waves")]
        public void AWrongItemIsRefusedWithItsPath(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => Parse(json));

            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.SourceName, Is.EqualTo("stage.json"));
        }

        [Test]
        public void AStageSpawnWithOnePointIsRefusedInCodeToo()
        {
            var spawn = new SpawnSpec(0f, "a", new[] { Vector2.Zero });
            var boss = new SpawnSpec(0f, "z", new[] { Vector2.Zero });

            var e = Assert.Throws<ArgumentException>(() => _ = new StageSpec(new[] { spawn }, boss));

            Assert.That(e.ParamName, Is.EqualTo("spawns"));
        }

        private static StageSpec Parse(string json)
        {
            return StageJson.Parse(json.Replace('\'', '"'), "stage.json");
        }
    }
}
