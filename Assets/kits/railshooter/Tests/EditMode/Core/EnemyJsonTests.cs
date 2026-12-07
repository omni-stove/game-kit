using System.Numerics;
using GameKit.Core;
using NUnit.Framework;

namespace RailShooter.Core.Tests
{
    public sealed class EnemyJsonTests
    {
        [Test]
        public void AnEnemyKindIsReadAndFoundByItsId()
        {
            var catalog = Parse(
                "{'enemies':[{'id':'wasp','nameKey':'enemy.wasp','visualId':'wasp','motion':'Cross','speed':6,'health':4,'radius':1.5,'score':300,'seconds':9," +
                "'gun':{'interval':1,'speed':20,'damage':2,'radius':0.3,'seconds':5}}]}");

            var kind = catalog.FindEnemy("wasp");

            Assert.That(catalog.ContainsEnemy("wasp"), Is.True);
            Assert.That(kind.NameKey, Is.EqualTo("enemy.wasp"));
            Assert.That(kind.VisualId, Is.EqualTo("wasp"));
            Assert.That(kind.Motion, Is.EqualTo(EnemyMotion.Cross));
            Assert.That(kind.Speed, Is.EqualTo(6f));
            Assert.That(kind.Health, Is.EqualTo(4));
            Assert.That(kind.Radius, Is.EqualTo(1.5f));
            Assert.That(kind.Score, Is.EqualTo(300));
            Assert.That(kind.Seconds, Is.EqualTo(9f));
            Assert.That(kind.Gun.Interval, Is.EqualTo(1f));
            Assert.That(kind.Gun.Speed, Is.EqualTo(20f));
            Assert.That(kind.Gun.Damage, Is.EqualTo(2));
            Assert.That(kind.Gun.Radius, Is.EqualTo(0.3f));
            Assert.That(kind.Gun.Seconds, Is.EqualTo(5f));
        }

        [Test]
        public void AnEnemyWithoutAGunDoesNotShootAndTakesTheDefaults()
        {
            var kind = Parse("{'enemies':[{'id':'rock','motion':'Turret'}]}").FindEnemy("rock");

            Assert.That(kind.Gun, Is.Null);
            Assert.That(kind.Health, Is.EqualTo(EnemyKind.DefaultHealth));
            Assert.That(kind.Score, Is.EqualTo(EnemyKind.DefaultScore));
            Assert.That(kind.Seconds, Is.EqualTo(EnemyKind.DefaultSeconds));
        }

        [Test]
        public void ABossIsReadWithItsParts()
        {
            var catalog = Parse(
                "{'bosses':[{'id':'gate','distance':50,'orbitSpeed':10,'parts':[{'id':'eye','offset':[1,2,3],'radius':2,'health':5,'score':700},{'id':'shell'}]}]}");

            var boss = catalog.FindBoss("gate");

            Assert.That(boss.Distance, Is.EqualTo(50f));
            Assert.That(boss.OrbitSpeed, Is.EqualTo(10f));
            Assert.That(boss.Parts, Has.Count.EqualTo(2));
            Assert.That(boss.Parts[0].Id, Is.EqualTo("eye"));
            Assert.That(boss.Parts[0].Offset, Is.EqualTo(new Vector3(1f, 2f, 3f)));
            Assert.That(boss.Parts[0].Health, Is.EqualTo(5));
            Assert.That(boss.Parts[0].Score, Is.EqualTo(700));
            Assert.That(boss.Parts[1].Offset, Is.EqualTo(Vector3.Zero));
            Assert.That(boss.Parts[1].Health, Is.EqualTo(BossPartKind.DefaultHealth));
        }

        [Test]
        public void WithoutEnemiesOrBossesTheCatalogIsEmpty()
        {
            var catalog = Parse("{}");

            Assert.That(catalog.Enemies, Is.Empty);
            Assert.That(catalog.Bosses, Is.Empty);
            Assert.That(catalog.ContainsEnemy(EnemyCatalog.FighterId), Is.False);
        }

        [TestCase("{'enemies':[{'motion':'Turret'}]}", "enemies[0].id")]
        [TestCase("{'enemies':[{'id':'a'}]}", "enemies[0].motion")]
        [TestCase("{'enemies':[{'id':'a','motion':'Flying'}]}", "enemies[0].motion")]
        [TestCase("{'enemies':[{'id':'a','motion':'Turret','health':0}]}", "enemies[0].health")]
        [TestCase("{'enemies':[{'id':'a','motion':'Turret','seconds':0}]}", "enemies[0].seconds")]
        [TestCase("{'enemies':[{'id':'a','motion':'Turret','score':-1}]}", "enemies[0].score")]
        [TestCase("{'enemies':[{'id':'a','motion':'Turret','gun':{'interval':0}}]}", "enemies[0].gun.interval")]
        [TestCase("{'enemies':[{'id':'a','motion':'Turret','gun':{'rate':1}}]}", "enemies[0].gun.rate")]
        [TestCase("{'enemies':[{'id':'a','motion':'Turret'},{'id':'a','motion':'Cross'}]}", "enemies[1].id")]
        [TestCase("{'bosses':[{'id':'b'}]}", "bosses[0].parts")]
        [TestCase("{'bosses':[{'id':'b','parts':[]}]}", "bosses[0].parts")]
        [TestCase("{'bosses':[{'id':'b','distance':0,'parts':[{'id':'p'}]}]}", "bosses[0].distance")]
        [TestCase("{'bosses':[{'id':'b','parts':[{'id':'p','offset':[0,0]}]}]}", "bosses[0].parts[0].offset")]
        [TestCase("{'bosses':[{'id':'b','parts':[{'id':'p','health':0}]}]}", "bosses[0].parts[0].health")]
        [TestCase("{'bosses':[{'id':'b','parts':[{'id':'p'},{'id':'p'}]}]}", "bosses[0].parts[1].id")]
        [TestCase("{'bosses':[{'id':'b','parts':[{'id':'p'}]},{'id':'b','parts':[{'id':'p'}]}]}", "bosses[1].id")]
        [TestCase("{'enemy':[]}", "enemy")]
        public void AWrongItemIsRefusedWithItsPath(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => Parse(json));

            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.SourceName, Is.EqualTo("enemies.json"));
        }

        [TestCase("{'enemies':[{'id':'a','motion':'Turret'},{'id':'a','motion':'Cross'}]}", "id 'a' is used by more than one enemy")]
        [TestCase("{'bosses':[{'id':'b','parts':[{'id':'p'}]},{'id':'b','parts':[{'id':'p'}]}]}", "id 'b' is used by more than one boss")]
        [TestCase("{'bosses':[{'id':'b','parts':[{'id':'p'},{'id':'p'}]}]}", "id 'p' is used by more than one part")]
        public void ARepeatedIdIsNamedInTheRefusal(string json, string message)
        {
            var e = Assert.Throws<TuningJsonException>(() => Parse(json));

            Assert.That(e.Message, Does.Contain(message));
        }

        private static EnemyCatalog Parse(string json)
        {
            return EnemyJson.Parse(json.Replace('\'', '"'), "enemies.json");
        }
    }
}
