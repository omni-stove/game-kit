using GameKit.Core;
using NUnit.Framework;

namespace Action3D.Core.Tests
{
    public sealed class EnemyJsonTests
    {
        private const string _source = "enemies.json";

        [Test]
        public void EveryItemWrittenIsRead()
        {
            var catalog = EnemyJson.Parse(
                "{ \"enemies\": [ { \"id\": \"crab\", \"nameKey\": \"game.enemy.crab\", \"visualId\": \"enemy.crab\", \"radius\": 0.75, \"height\": 0.5, "
                + "\"patrolSpeed\": 1, \"chaseSpeed\": 5, \"sightRange\": 8, \"stompable\": false, \"damage\": 2 } ] }",
                _source);

            Assert.That(catalog.Kinds, Has.Count.EqualTo(1));
            var crab = catalog.Find("crab");
            Assert.That(crab.NameKey, Is.EqualTo("game.enemy.crab"));
            Assert.That(crab.VisualId, Is.EqualTo("enemy.crab"));
            Assert.That(crab.Radius, Is.EqualTo(0.75f));
            Assert.That(crab.Height, Is.EqualTo(0.5f));
            Assert.That(crab.PatrolSpeed, Is.EqualTo(1f));
            Assert.That(crab.ChaseSpeed, Is.EqualTo(5f));
            Assert.That(crab.SightRange, Is.EqualTo(8f));
            Assert.That(crab.Stompable, Is.False);
            Assert.That(crab.Damage, Is.EqualTo(2));
        }

        [Test]
        public void ItemsLeftOutKeepTheirDefaults()
        {
            var kind = EnemyJson.Parse("{ \"enemies\": [ { \"id\": \"blob\" } ] }", _source).Find("blob");

            Assert.That(kind.NameKey, Is.Empty);
            Assert.That(kind.VisualId, Is.Empty);
            Assert.That(kind.Radius, Is.EqualTo(EnemySpec.DefaultRadius));
            Assert.That(kind.Height, Is.EqualTo(EnemySpec.DefaultHeight));
            Assert.That(kind.PatrolSpeed, Is.EqualTo(EnemySpec.DefaultPatrolSpeed));
            Assert.That(kind.ChaseSpeed, Is.EqualTo(EnemySpec.DefaultChaseSpeed));
            Assert.That(kind.SightRange, Is.EqualTo(EnemySpec.DefaultSightRange));
            Assert.That(kind.Stompable, Is.True);
            Assert.That(kind.Damage, Is.EqualTo(EnemySpec.DefaultDamage));
        }

        [Test]
        public void LeavingOutTheListUsesTheDefaultKindsAndAnEmptyListHasNone()
        {
            Assert.That(EnemyJson.Parse("{ }", _source), Is.SameAs(EnemyCatalog.Default));
            Assert.That(EnemyJson.Parse("{ \"enemies\": [] }", _source).Kinds, Is.Empty);
        }

        [TestCase("{ \"enemies\": [ { } ] }", "enemies[0].id")]
        [TestCase("{ \"enemies\": [ { \"id\": \"a\", \"radius\": 0 } ] }", "enemies[0].radius")]
        [TestCase("{ \"enemies\": [ { \"id\": \"a\", \"height\": -1 } ] }", "enemies[0].height")]
        [TestCase("{ \"enemies\": [ { \"id\": \"a\", \"patrolSpeed\": -1 } ] }", "enemies[0].patrolSpeed")]
        [TestCase("{ \"enemies\": [ { \"id\": \"a\", \"chaseSpeed\": -1 } ] }", "enemies[0].chaseSpeed")]
        [TestCase("{ \"enemies\": [ { \"id\": \"a\", \"sightRange\": -1 } ] }", "enemies[0].sightRange")]
        [TestCase("{ \"enemies\": [ { \"id\": \"a\", \"stompable\": 1 } ] }", "enemies[0].stompable")]
        [TestCase("{ \"enemies\": [ { \"id\": \"a\", \"damage\": -1 } ] }", "enemies[0].damage")]
        [TestCase("{ \"enemies\": [ { \"id\": \"a\", \"speed\": 1 } ] }", "enemies[0].speed")]
        [TestCase("{ \"enemies\": [ { \"id\": \"a\" }, { \"id\": \"a\" } ] }", "enemies[1].id")]
        public void AKindThatDoesNotFitNamesItsItem(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => EnemyJson.Parse(json, _source));

            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.SourceName, Is.EqualTo(_source));
        }

        [Test]
        public void ASecondKindWithTheSameIdIsNamedAsAnEnemyKind()
        {
            var e = Assert.Throws<TuningJsonException>(() => EnemyJson.Parse("{ \"enemies\": [ { \"id\": \"a\" }, { \"id\": \"a\" } ] }", _source));

            Assert.That(
                e.Message,
                Is.EqualTo("action3d enemy JSON 'enemies.json' item 'enemies[1].id' is invalid: id 'a' is used by more than one enemy kind"));
        }

        [Test]
        public void TheCatalogFindsKindsByIdAndRefusesTheSameIdTwice()
        {
            var catalog = new EnemyCatalog(new[] { new EnemySpec("a"), new EnemySpec("b") });

            Assert.That(catalog.Contains("b"), Is.True);
            Assert.That(catalog.Contains("c"), Is.False);
            Assert.That(catalog.Contains(null), Is.False);
            Assert.That(catalog.Find("a").Id, Is.EqualTo("a"));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => catalog.Find("c"));
            Assert.Throws<System.ArgumentException>(() => _ = new EnemyCatalog(new[] { new EnemySpec("a"), new EnemySpec("a") }));
            Assert.Throws<System.ArgumentException>(() => _ = new EnemyCatalog(new EnemySpec[] { null }));
            Assert.Throws<System.ArgumentNullException>(() => _ = new EnemyCatalog(null));
        }
    }
}
