using GameKit.Core;
using NUnit.Framework;

namespace TopDown.Core.Tests
{
    // Unity の EditMode テストと dotnet/TopDown.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class EnemyJsonTests
    {
        private const string _source = "enemies.json";

        private static readonly EnemySpec[] _nullKind = { null };

        [Test]
        public void EveryItemWrittenIsRead()
        {
            var catalog = EnemyJson.Parse(
                "{ \"enemies\": [ { \"id\": \"brute\", \"behaviorId\": \"grunt\", \"nameKey\": \"enemy.brute\", \"visualId\": \"enemy.brute.mesh\", "
                + "\"maxHealth\": 240, \"radius\": 0.7, \"height\": 2.2, \"moveSpeed\": 1.5, "
                + "\"attack\": { \"range\": 2, \"arcDegrees\": 60, \"damage\": 25, \"windupSeconds\": 0.8, \"cooldownSeconds\": 2.5, "
                + "\"statusEffect\": { \"kindId\": \"stun\", \"durationSeconds\": 1, \"tickSeconds\": 0.5, \"damagePerTick\": 2 } } } ] }",
                _source);

            var brute = catalog.Find("brute");
            Assert.That(catalog.Kinds, Has.Count.EqualTo(1));
            Assert.That(brute.BehaviorId, Is.EqualTo("grunt"));
            Assert.That(brute.NameKey, Is.EqualTo("enemy.brute"));
            Assert.That(brute.VisualId, Is.EqualTo("enemy.brute.mesh"));
            Assert.That(brute.MaxHealth, Is.EqualTo(240));
            Assert.That(brute.Radius, Is.EqualTo(0.7f));
            Assert.That(brute.Height, Is.EqualTo(2.2f));
            Assert.That(brute.MoveSpeed, Is.EqualTo(1.5f));
            Assert.That(brute.Attack.Range, Is.EqualTo(2f));
            Assert.That(brute.Attack.ArcDegrees, Is.EqualTo(60f));
            Assert.That(brute.Attack.Damage, Is.EqualTo(25));
            Assert.That(brute.Attack.WindupSeconds, Is.EqualTo(0.8f));
            Assert.That(brute.Attack.CooldownSeconds, Is.EqualTo(2.5f));
            Assert.That(brute.Attack.StatusEffect.KindId, Is.EqualTo("stun"));
            Assert.That(brute.Attack.StatusEffect.DamagePerTick, Is.EqualTo(2));
        }

        [Test]
        public void ItemsLeftOutKeepTheKindDefaults()
        {
            var kind = EnemyJson.Parse("{ \"enemies\": [ { \"id\": \"plain\" } ] }", _source).Find("plain");

            Assert.That(kind.BehaviorId, Is.EqualTo("plain"), "without a behaviorId the kind uses the tree of its own id");
            Assert.That(kind.NameKey, Is.Empty);
            Assert.That(kind.VisualId, Is.Empty);
            Assert.That(kind.MaxHealth, Is.EqualTo(EnemySpec.DefaultMaxHealth));
            Assert.That(kind.Radius, Is.EqualTo(EnemySpec.DefaultRadius));
            Assert.That(kind.Height, Is.EqualTo(EnemySpec.DefaultHeight));
            Assert.That(kind.MoveSpeed, Is.EqualTo(EnemySpec.DefaultMoveSpeed));
            Assert.That(kind.Attack, Is.SameAs(EnemySpec.DefaultAttack));
        }

        [Test]
        public void AnAttackWrittenInPartKeepsTheEnemysDefaultForTheRestNotThePlayers()
        {
            var kind = EnemyJson.Parse("{ \"enemies\": [ { \"id\": \"a\", \"attack\": { \"damage\": 3 } } ] }", _source).Find("a");

            Assert.That(kind.Attack.Damage, Is.EqualTo(3));
            Assert.That(kind.Attack.Range, Is.EqualTo(EnemySpec.DefaultAttackRange));
            Assert.That(kind.Attack.ArcDegrees, Is.EqualTo(EnemySpec.DefaultAttackArcDegrees));
            Assert.That(kind.Attack.WindupSeconds, Is.EqualTo(EnemySpec.DefaultAttackWindupSeconds));
            Assert.That(kind.Attack.CooldownSeconds, Is.EqualTo(EnemySpec.DefaultAttackCooldownSeconds));
            Assert.That(kind.Attack.StatusEffect, Is.Null);
        }

        [Test]
        public void IdsAndKeysAreTrimmedAndABlankBehaviorFallsBackToTheId()
        {
            var kind = EnemyJson.Parse("{ \"enemies\": [ { \"id\": \" imp \", \"behaviorId\": \"  \", \"nameKey\": \" enemy.imp \" } ] }", _source).Find("imp");

            Assert.That(kind.Id, Is.EqualTo("imp"));
            Assert.That(kind.BehaviorId, Is.EqualTo("imp"));
            Assert.That(kind.NameKey, Is.EqualTo("enemy.imp"));
        }

        [TestCase("{ \"enemies\": [ { \"id\": \"a\", \"maxHealth\": 1 } ] }")]
        [TestCase("{ \"enemies\": [ { \"id\": \"a\", \"radius\": 0.5, \"height\": 1 } ] }")]
        [TestCase("{ \"enemies\": [ { \"id\": \"a\", \"moveSpeed\": 0 } ] }")]
        [TestCase("{ \"enemies\": [ { \"id\": \"a\", \"attack\": { \"arcDegrees\": 360, \"windupSeconds\": 0 } } ] }")]
        [TestCase("{ \"enemies\": [ { \"id\": \"a\" }, { \"id\": \"A\" } ] }")]
        public void TheEdgesAreAccepted(string json)
        {
            Assert.DoesNotThrow(() => EnemyJson.Parse(json, _source));
        }

        [TestCase("{ \"enemies\": [ { \"id\": \"a\", \"maxHealth\": 0 } ] }", "enemies[0].maxHealth")]
        [TestCase("{ \"enemies\": [ { \"id\": \"a\", \"radius\": 0 } ] }", "enemies[0].radius")]
        [TestCase("{ \"enemies\": [ { \"id\": \"a\", \"radius\": 0.5, \"height\": 0.99 } ] }", "enemies[0].height")]
        [TestCase("{ \"enemies\": [ { \"id\": \"a\", \"moveSpeed\": -0.5 } ] }", "enemies[0].moveSpeed")]
        [TestCase("{ \"enemies\": [ { \"id\": \"a\", \"attack\": { \"cooldownSeconds\": 0 } } ] }", "enemies[0].attack.cooldownSeconds")]
        [TestCase("{ \"enemies\": [ { \"id\": \"a\", \"attack\": { \"damage\": 0 } } ] }", "enemies[0].attack.damage")]
        [TestCase("{ \"enemies\": [ { \"id\": \"a\" }, { \"id\": \"b\", \"maxHealth\": -3 } ] }", "enemies[1].maxHealth")]
        public void ValuesJustPastTheEdgesNameTheirItem(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => EnemyJson.Parse(json, _source));

            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.SourceName, Is.EqualTo(_source));
        }

        [TestCase("{ \"enemies\": { \"id\": \"a\" } }", "enemies")]
        [TestCase("{ \"enemies\": [ \"a\" ] }", "enemies[0]")]
        [TestCase("{ \"enemies\": [ { \"id\": \"  \" } ] }", "enemies[0].id")]
        [TestCase("{ \"enemies\": [ { \"id\": 7 } ] }", "enemies[0].id")]
        [TestCase("{ \"enemies\": [ { \"id\": \"a\", \"speed\": 2 } ] }", "enemies[0].speed")]
        [TestCase("{ \"enemies\": [ { \"id\": \"a\", \"maxHealth\": 2.5 } ] }", "enemies[0].maxHealth")]
        [TestCase("{ \"enemies\": [ { \"id\": \"a\", \"nameKey\": 5 } ] }", "enemies[0].nameKey")]
        [TestCase("{ \"enemies\": [ { \"id\": \"a\", \"behaviorId\": null } ] }", "enemies[0].behaviorId")]
        [TestCase("{ \"enemies\": [ { \"id\": \"a\", \"attack\": \"strong\" } ] }", "enemies[0].attack")]
        [TestCase("{ \"enemies\": [ { \"id\": \"a\", \"attack\": { \"reach\": 2 } } ] }", "enemies[0].attack.reach")]
        [TestCase("{ \"kinds\": [] }", "kinds")]
        [TestCase("{ \"enemies\": [ { \"id\": \"a\" } ", null)]
        [TestCase("\"enemies\"", null)]
        public void JsonThatDoesNotFitNamesTheItem(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => EnemyJson.Parse(json, _source));

            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.SourceName, Is.EqualTo(_source));
        }

        [TestCase("{ \"enemies\": [ { \"id\": \"a\" }, { \"id\": \"a\" } ] }", "enemies[1].id", "a")]
        [TestCase("{ \"enemies\": [ { \"id\": \"a\" }, { \"id\": \"b\" }, { \"id\": \" b \" } ] }", "enemies[2].id", "b")]
        public void ASecondKindWithTheSameIdIsRefusedWhereItIsWritten(string json, string item, string id)
        {
            var e = Assert.Throws<TuningJsonException>(() => EnemyJson.Parse(json, _source));

            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.Message, Does.Contain("id '" + id + "' is used by more than one enemy kind"));
        }

        [Test]
        public void LeftOutEnemiesAreTheDefaultKindsAndAnEmptyListIsNoKinds()
        {
            Assert.That(EnemyJson.Parse("{}", _source), Is.SameAs(EnemyCatalog.Default));
            Assert.That(EnemyJson.Parse("{ \"enemies\": [] }", _source).Kinds, Is.Empty);
        }

        [Test]
        public void TheCatalogFindsKindsByIdInTheirOrderAndRefusesRepeats()
        {
            var catalog = new EnemyCatalog(new[] { new EnemySpec("b"), new EnemySpec("a") });

            Assert.That(catalog.Kinds[0].Id, Is.EqualTo("b"));
            Assert.That(catalog.Kinds[1].Id, Is.EqualTo("a"));
            Assert.That(catalog.Find("a"), Is.SameAs(catalog.Kinds[1]));
            Assert.That(catalog.Contains("a"), Is.True);
            Assert.That(catalog.Contains("c"), Is.False);
            Assert.That(catalog.Contains(null), Is.False);
            Assert.Throws<System.ArgumentOutOfRangeException>(() => catalog.Find("c"));
            Assert.Throws<System.ArgumentNullException>(() => catalog.Find(null));
            Assert.Throws<System.ArgumentNullException>(() => new EnemyCatalog(null));
            Assert.Throws<System.ArgumentException>(() => new EnemyCatalog(new[] { new EnemySpec("a"), new EnemySpec("a") }));
            Assert.Throws<System.ArgumentException>(() => new EnemyCatalog(_nullKind));
            Assert.That(new EnemyCatalog(System.Array.Empty<EnemySpec>()).Kinds, Is.Empty);
        }
    }
}
