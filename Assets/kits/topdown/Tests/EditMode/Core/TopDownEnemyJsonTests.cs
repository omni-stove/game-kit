using GameKit.Core;
using NUnit.Framework;

namespace TopDown.Core.Tests
{
    // Unity の EditMode テストと dotnet/TopDown.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class TopDownEnemyJsonTests
    {
        private const string _source = "enemies.json";

        [Test]
        public void EveryItemWrittenIsRead()
        {
            var catalog = TopDownEnemyJson.Parse(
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
            var kind = TopDownEnemyJson.Parse("{ \"enemies\": [ { \"id\": \"plain\" } ] }", _source).Find("plain");

            Assert.That(kind.BehaviorId, Is.EqualTo("plain"), "without a behaviorId the kind uses the tree of its own id");
            Assert.That(kind.NameKey, Is.Empty);
            Assert.That(kind.VisualId, Is.Empty);
            Assert.That(kind.MaxHealth, Is.EqualTo(TopDownEnemySpec.DefaultMaxHealth));
            Assert.That(kind.Radius, Is.EqualTo(TopDownEnemySpec.DefaultRadius));
            Assert.That(kind.Height, Is.EqualTo(TopDownEnemySpec.DefaultHeight));
            Assert.That(kind.MoveSpeed, Is.EqualTo(TopDownEnemySpec.DefaultMoveSpeed));
            Assert.That(kind.Attack, Is.SameAs(TopDownEnemySpec.DefaultAttack));
        }

        [Test]
        public void AnAttackWrittenInPartKeepsTheEnemysDefaultForTheRestNotThePlayers()
        {
            var kind = TopDownEnemyJson.Parse("{ \"enemies\": [ { \"id\": \"a\", \"attack\": { \"damage\": 3 } } ] }", _source).Find("a");

            Assert.That(kind.Attack.Damage, Is.EqualTo(3));
            Assert.That(kind.Attack.Range, Is.EqualTo(TopDownEnemySpec.DefaultAttackRange));
            Assert.That(kind.Attack.ArcDegrees, Is.EqualTo(TopDownEnemySpec.DefaultAttackArcDegrees));
            Assert.That(kind.Attack.WindupSeconds, Is.EqualTo(TopDownEnemySpec.DefaultAttackWindupSeconds));
            Assert.That(kind.Attack.CooldownSeconds, Is.EqualTo(TopDownEnemySpec.DefaultAttackCooldownSeconds));
            Assert.That(kind.Attack.StatusEffect, Is.Null);
        }

        [Test]
        public void IdsAndKeysAreTrimmedAndABlankBehaviorFallsBackToTheId()
        {
            var kind = TopDownEnemyJson.Parse("{ \"enemies\": [ { \"id\": \" imp \", \"behaviorId\": \"  \", \"nameKey\": \" enemy.imp \" } ] }", _source).Find("imp");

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
            Assert.DoesNotThrow(() => TopDownEnemyJson.Parse(json, _source));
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
            var e = Assert.Throws<TuningJsonException>(() => TopDownEnemyJson.Parse(json, _source));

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
            var e = Assert.Throws<TuningJsonException>(() => TopDownEnemyJson.Parse(json, _source));

            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.SourceName, Is.EqualTo(_source));
        }
    }
}
