using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;

namespace Brawler.Core.Tests
{
    public sealed class EnemyJsonTests
    {
        private const string _source = "enemies.json";

        private static readonly string[] _missingMessage = { "[Brawler] no 'enemies.json' was found; using the built-in defaults" };

        [Test]
        public void EveryItemWrittenIsRead()
        {
            var catalog = EnemyJson.Parse(
                "{ \"attackers\": 3, \"waitDistance\": 4, \"separationRadius\": 0.5, \"separationStrength\": 2, \"enemies\": [ "
                + "{ \"id\": \"thug\", \"health\": 45, \"attack\": \"jab3\", \"speedScale\": 0.8, \"grabbable\": false, \"score\": 250, "
                + "\"attackInterval\": 30, \"nameKey\": \"enemy.thug\" } ] }",
                _source);

            Assert.That(catalog.Attackers, Is.EqualTo(3));
            Assert.That(catalog.WaitDistance, Is.EqualTo(4f));
            Assert.That(catalog.SeparationRadius, Is.EqualTo(0.5f));
            Assert.That(catalog.SeparationStrength, Is.EqualTo(2f));
            Assert.That(catalog.Enemies, Has.Count.EqualTo(1));
            var thug = catalog.Find("thug");
            Assert.That(thug.Health, Is.EqualTo(45));
            Assert.That(thug.Attack, Is.EqualTo("jab3"));
            Assert.That(thug.SpeedScale, Is.EqualTo(0.8f));
            Assert.That(thug.Grabbable, Is.False);
            Assert.That(thug.Score, Is.EqualTo(250));
            Assert.That(thug.AttackInterval, Is.EqualTo(30));
            Assert.That(thug.NameKey, Is.EqualTo("enemy.thug"));
        }

        [Test]
        public void AnItemLeftOutKeepsItsDefault()
        {
            var catalog = EnemyJson.Parse("{ \"enemies\": [ { \"id\": \"thug\" } ] }", _source);

            Assert.That(catalog.Attackers, Is.EqualTo(EnemyCatalog.DefaultAttackers));
            Assert.That(catalog.WaitDistance, Is.EqualTo(EnemyCatalog.DefaultWaitDistance));
            var thug = catalog.Find("thug");
            Assert.That(thug.Health, Is.EqualTo(EnemySpec.DefaultHealth));
            Assert.That(thug.Attack, Is.EqualTo(EnemySpec.DefaultAttack));
            Assert.That(thug.SpeedScale, Is.EqualTo(EnemySpec.DefaultSpeedScale));
            Assert.That(thug.Grabbable, Is.True);
            Assert.That(thug.Score, Is.EqualTo(EnemySpec.DefaultScore));
            Assert.That(thug.AttackInterval, Is.EqualTo(EnemySpec.DefaultAttackInterval));
            Assert.That(thug.NameKey, Is.Empty);
        }

        [Test]
        public void LeavingOutTheEnemiesKeepsTheBuiltInKinds()
        {
            var catalog = EnemyJson.Parse("{ \"attackers\": 1 }", _source);

            Assert.That(catalog.Attackers, Is.EqualTo(1));
            Assert.That(catalog.Enemies, Is.EqualTo(EnemyCatalog.Default.Enemies));
        }

        [Test]
        public void AValueThatCannotWorkIsRefusedAtItsItem()
        {
            Assert.That(Assert.Throws<TuningJsonException>(() => EnemyJson.Parse("{ \"attackers\": 0 }", _source)).Item, Is.EqualTo("attackers"));
            Assert.That(Assert.Throws<TuningJsonException>(() => EnemyJson.Parse("{ \"waitDistance\": 0 }", _source)).Item, Is.EqualTo("waitDistance"));
            Assert.That(
                Assert.Throws<TuningJsonException>(() => EnemyJson.Parse("{ \"enemies\": [ { \"id\": \"a\", \"health\": 0 } ] }", _source)).Item,
                Is.EqualTo("enemies[0].health"));
            Assert.That(
                Assert.Throws<TuningJsonException>(() => EnemyJson.Parse("{ \"enemies\": [ { \"id\": \"a\", \"speedScale\": 0 } ] }", _source)).Item,
                Is.EqualTo("enemies[0].speedScale"));
            Assert.That(
                Assert.Throws<TuningJsonException>(() => EnemyJson.Parse("{ \"enemies\": [ { \"id\": \"a\", \"attackInterval\": 0 } ] }", _source)).Item,
                Is.EqualTo("enemies[0].attackInterval"));
        }

        [Test]
        public void TheSameIdTwiceIsRefused()
        {
            var e = Assert.Throws<TuningJsonException>(() => EnemyJson.Parse("{ \"enemies\": [ { \"id\": \"a\" }, { \"id\": \"a\" } ] }", _source));

            Assert.That(e.Item, Is.EqualTo("enemies[1].id"));
            Assert.That(e.Message, Does.Contain("id 'a' is used by more than one enemy"));
        }

        [Test]
        public void AnUnknownItemIsRefused()
        {
            Assert.That(Assert.Throws<TuningJsonException>(() => EnemyJson.Parse("{ \"speed\": 1 }", _source)).Item, Is.EqualTo("speed"));
        }

        [Test]
        public void AMissingFileFallsBackToTheDefaultsAndSaysSo()
        {
            var problems = new List<string>();

            var catalog = EnemyJson.Read(null, _source, problems);

            Assert.That(catalog, Is.SameAs(EnemyCatalog.Default));
            Assert.That(problems, Is.EqualTo(_missingMessage));
        }

        [Test]
        public void ABrokenFileFallsBackToTheDefaultsAndSaysWhere()
        {
            var problems = new List<string>();

            var catalog = EnemyJson.Read("{ \"attackers\": -1 }", _source, problems);

            Assert.That(catalog, Is.SameAs(EnemyCatalog.Default));
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.StartWith("[Brawler] ").And.Contain("attackers").And.EndWith("; using the built-in defaults"));
        }
    }
}
