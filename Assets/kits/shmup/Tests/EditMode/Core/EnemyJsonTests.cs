using GameKit.Core;
using NUnit.Framework;

namespace Shmup.Core.Tests
{
    public sealed class EnemyJsonTests
    {
        [Test]
        public void AOnePhaseEnemyIsReadFromItsOwnItems()
        {
            var kind = Parse(
                "{'enemies':[{'id':'bee','nameKey':'enemy.bee','visualId':'bee','radius':6,'speed':120,'score':50,'health':3,'patternId':'aimed','rest':0.5}]}")
                .Find("bee");

            Assert.That(kind.NameKey, Is.EqualTo("enemy.bee"));
            Assert.That(kind.VisualId, Is.EqualTo("bee"));
            Assert.That(kind.Radius, Is.EqualTo(6f));
            Assert.That(kind.Speed, Is.EqualTo(120f));
            Assert.That(kind.Score, Is.EqualTo(50));
            Assert.That(kind.Phases, Has.Count.EqualTo(1));
            Assert.That(kind.Phases[0].Health, Is.EqualTo(3));
            Assert.That(kind.Phases[0].PatternId, Is.EqualTo("aimed"));
            Assert.That(kind.Phases[0].Rest, Is.EqualTo(0.5f));
            Assert.That(kind.Phases[0].HasTimeLimit, Is.False);
        }

        [Test]
        public void ABossIsReadPhaseByPhase()
        {
            var kind = Parse(
                "{'enemies':[{'id':'boss','phases':[{'health':10,'patternId':'ring','seconds':15},{'health':20,'patternId':'spiral','seconds':30,'rest':0}]}]}")
                .Find("boss");

            Assert.That(kind.Phases, Has.Count.EqualTo(2));
            Assert.That(kind.Phases[0].Health, Is.EqualTo(10));
            Assert.That(kind.Phases[0].PatternId, Is.EqualTo("ring"));
            Assert.That(kind.Phases[0].Seconds, Is.EqualTo(15f));
            Assert.That(kind.Phases[0].Rest, Is.EqualTo(PhaseSpec.DefaultRest));
            Assert.That(kind.Phases[1].Health, Is.EqualTo(20));
            Assert.That(kind.Phases[1].Seconds, Is.EqualTo(30f));
            Assert.That(kind.Phases[1].Rest, Is.Zero);
        }

        [Test]
        public void LeftOutItemsTakeTheDefaults()
        {
            var kind = Parse("{'enemies':[{'id':'dummy'}]}").Find("dummy");

            Assert.That(kind.Radius, Is.EqualTo(EnemySpec.DefaultRadius));
            Assert.That(kind.Speed, Is.EqualTo(EnemySpec.DefaultSpeed));
            Assert.That(kind.Score, Is.EqualTo(EnemySpec.DefaultScore));
            Assert.That(kind.Phases[0].Health, Is.EqualTo(PhaseSpec.DefaultHealth));
            Assert.That(kind.Phases[0].PatternId, Is.Empty, "an enemy without a pattern does not shoot");
            Assert.That(kind.NameKey, Is.Empty);
            Assert.That(kind.VisualId, Is.Empty);
        }

        [Test]
        public void NoEnemiesItemReadsAsTheDefaultKinds()
        {
            Assert.That(Parse("{}"), Is.SameAs(EnemyCatalog.Default));
        }

        [TestCase("{'enemies':[{'radius':4}]}", "enemies[0].id")]
        [TestCase("{'enemies':[{'id':'a','health':0}]}", "enemies[0].health")]
        [TestCase("{'enemies':[{'id':'a','speed':0}]}", "enemies[0].speed")]
        [TestCase("{'enemies':[{'id':'a','score':-1}]}", "enemies[0].score")]
        [TestCase("{'enemies':[{'id':'a','phases':[]}]}", "enemies[0].phases")]
        [TestCase("{'enemies':[{'id':'a','health':5,'phases':[{'health':1}]}]}", "enemies[0].health")]
        [TestCase("{'enemies':[{'id':'a','phases':[{'health':1,'seconds':-1}]}]}", "enemies[0].phases[0].seconds")]
        [TestCase("{'enemies':[{'id':'a','phases':[{'health':1,'speed':3}]}]}", "enemies[0].phases[0].speed")]
        [TestCase("{'enemies':[{'id':'a','seconds':3}]}", "enemies[0].seconds")]
        [TestCase("{'enemies':[{'id':'a'},{'id':'a'}]}", "enemies[1].id")]
        public void AWrongItemIsRefusedWithItsPath(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => Parse(json));

            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.SourceName, Is.EqualTo("enemies.json"));
        }

        private static EnemyCatalog Parse(string json)
        {
            return EnemyJson.Parse(json.Replace('\'', '"'), "enemies.json");
        }
    }
}
