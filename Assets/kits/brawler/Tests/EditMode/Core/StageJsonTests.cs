using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;

namespace Brawler.Core.Tests
{
    public sealed class StageJsonTests
    {
        private const string _source = "stages.json";

        private const string _bossSection =
            "{ \"id\": \"end\", \"right\": 20, \"waves\": [ { \"enemies\": [ { \"enemy\": \"boss\", \"x\": 18, \"boss\": true } ] } ] }";

        private static readonly string[] _missingMessage = { "[Brawler] no 'stages.json' was found; using the built-in defaults" };

        [Test]
        public void EveryItemWrittenIsRead()
        {
            var catalog = StageJson.Parse(
                "{ \"lives\": 4, \"items\": [ { \"id\": \"meat\", \"heal\": 50, \"score\": 10, \"nameKey\": \"item.meat\" } ], \"stages\": [ "
                + "{ \"id\": \"pier\", \"nameKey\": \"stage.pier\", \"left\": -2, \"playerX\": 0, \"playerZ\": 1, \"sections\": [ "
                + "{ \"id\": \"dock\", \"right\": 8, \"waves\": [ { \"enemies\": [ { \"enemy\": \"grunt\", \"x\": 6, \"z\": 2 } ] } ], "
                + "\"props\": [ { \"x\": 3, \"z\": 0.5, \"health\": 3, \"drop\": \"meat\" } ] }, "
                + _bossSection + " ] } ] }",
                _source);

            Assert.That(catalog.Lives, Is.EqualTo(4));
            var meat = catalog.Item("meat");
            Assert.That(meat.Heal, Is.EqualTo(50));
            Assert.That(meat.Score, Is.EqualTo(10));
            Assert.That(meat.NameKey, Is.EqualTo("item.meat"));

            var stage = catalog.Find("pier");
            Assert.That(stage.NameKey, Is.EqualTo("stage.pier"));
            Assert.That(stage.Left, Is.EqualTo(-2f));
            Assert.That(stage.Right, Is.EqualTo(20f));
            Assert.That(stage.PlayerX, Is.EqualTo(0f));
            Assert.That(stage.PlayerZ, Is.EqualTo(1f));
            Assert.That(stage.Sections, Has.Count.EqualTo(2));
            Assert.That(stage.SectionLeft(0), Is.EqualTo(-2f));
            Assert.That(stage.SectionLeft(1), Is.EqualTo(8f));

            var dock = stage.Sections[0];
            Assert.That(dock.Id, Is.EqualTo("dock"));
            Assert.That(dock.Right, Is.EqualTo(8f));
            Assert.That(dock.HasBoss, Is.False);
            var spawn = dock.Waves[0].Enemies[0];
            Assert.That(spawn.Enemy, Is.EqualTo("grunt"));
            Assert.That(spawn.X, Is.EqualTo(6f));
            Assert.That(spawn.Z, Is.EqualTo(2f));
            Assert.That(spawn.Boss, Is.False);
            var prop = dock.Props[0];
            Assert.That(prop.X, Is.EqualTo(3f));
            Assert.That(prop.Z, Is.EqualTo(0.5f));
            Assert.That(prop.Health, Is.EqualTo(3));
            Assert.That(prop.Drop, Is.EqualTo("meat"));
            Assert.That(stage.Sections[1].HasBoss, Is.True);
        }

        [Test]
        public void AnItemLeftOutKeepsItsDefault()
        {
            var catalog = StageJson.Parse("{ \"stages\": [ { \"id\": \"s\", \"sections\": [ " + _bossSection + " ] } ] }", _source);

            Assert.That(catalog.Lives, Is.EqualTo(StageCatalog.DefaultLives));
            Assert.That(catalog.Items, Is.EqualTo(StageCatalog.Default.Items));
            var stage = catalog.Find("s");
            Assert.That(stage.Left, Is.EqualTo(StageSpec.DefaultLeft));
            Assert.That(stage.PlayerX, Is.EqualTo(StageSpec.DefaultPlayerX));
            Assert.That(stage.PlayerZ, Is.EqualTo(StageSpec.DefaultPlayerZ));
            Assert.That(stage.Sections[0].Props, Is.Empty);
        }

        [Test]
        public void ABossOutsideTheLastSectionIsRefused()
        {
            var e = Assert.Throws<TuningJsonException>(() => StageJson.Parse(
                "{ \"stages\": [ { \"id\": \"s\", \"sections\": [ "
                + "{ \"id\": \"early\", \"right\": 10, \"waves\": [ { \"enemies\": [ { \"enemy\": \"boss\", \"x\": 8, \"boss\": true } ] } ] }, "
                + "{ \"id\": \"late\", \"right\": 20, \"waves\": [ { \"enemies\": [ { \"enemy\": \"grunt\", \"x\": 18 } ] } ] } ] } ] }",
                _source));

            Assert.That(e.Item, Is.EqualTo("stages[0].sections"));
            Assert.That(e.Message, Does.Contain("early"));
        }

        [Test]
        public void ALastSectionWithoutABossIsRefused()
        {
            var e = Assert.Throws<TuningJsonException>(() => StageJson.Parse(
                "{ \"stages\": [ { \"id\": \"s\", \"sections\": [ { \"id\": \"only\", \"right\": 10, \"waves\": [] } ] } ] }", _source));

            Assert.That(e.Item, Is.EqualTo("stages[0].sections"));
            Assert.That(e.Message, Does.Contain("no boss"));
        }

        [Test]
        public void ASectionThatDoesNotEndToTheRightOfItsStartIsRefused()
        {
            var e = Assert.Throws<TuningJsonException>(() => StageJson.Parse(
                "{ \"stages\": [ { \"id\": \"s\", \"left\": 20, \"playerX\": 20, \"sections\": [ " + _bossSection + " ] } ] }", _source));

            Assert.That(e.Item, Is.EqualTo("stages[0].sections"));
        }

        [Test]
        public void APropOutsideItsSectionIsRefused()
        {
            var e = Assert.Throws<TuningJsonException>(() => StageJson.Parse(
                "{ \"stages\": [ { \"id\": \"s\", \"sections\": [ "
                + "{ \"id\": \"a\", \"right\": 5, \"waves\": [], \"props\": [ { \"x\": 7 } ] }, " + _bossSection + " ] } ] }",
                _source));

            Assert.That(e.Item, Is.EqualTo("stages[0].sections"));
        }

        [Test]
        public void ADropThatIsNotAnItemIsRefused()
        {
            var e = Assert.Throws<TuningJsonException>(() => StageJson.Parse(
                "{ \"items\": [], \"stages\": [ { \"id\": \"s\", \"sections\": [ "
                + "{ \"id\": \"a\", \"right\": 5, \"waves\": [], \"props\": [ { \"x\": 3, \"drop\": \"cake\" } ] }, " + _bossSection + " ] } ] }",
                _source));

            Assert.That(e.Item, Is.EqualTo("stages"));
            Assert.That(e.Message, Does.Contain("cake"));
        }

        [Test]
        public void TheSameIdTwiceIsRefusedAtTheSecondId()
        {
            var stage = "{ \"id\": \"s\", \"sections\": [ " + _bossSection + " ] }";

            Assert.That(
                Assert.Throws<TuningJsonException>(() => StageJson.Parse("{ \"stages\": [ " + stage + ", " + stage + " ] }", _source)).Item,
                Is.EqualTo("stages[1].id"));
            Assert.That(
                Assert.Throws<TuningJsonException>(() => StageJson.Parse(
                    "{ \"stages\": [ { \"id\": \"s\", \"sections\": [ { \"id\": \"end\", \"right\": 10, \"waves\": [] }, " + _bossSection + " ] } ] }", _source)).Item,
                Is.EqualTo("stages[0].sections[1].id"));
            Assert.That(
                Assert.Throws<TuningJsonException>(() => StageJson.Parse("{ \"items\": [ { \"id\": \"meat\" }, { \"id\": \"meat\" } ] }", _source)).Item,
                Is.EqualTo("items[1].id"));
        }

        [Test]
        public void NoStagesIsRefusedAtTheStages()
        {
            var e = Assert.Throws<TuningJsonException>(() => StageJson.Parse("{ \"stages\": [] }", _source));

            Assert.That(e.Item, Is.EqualTo("stages"));
        }

        [Test]
        public void AStageWithoutSectionsIsRefused()
        {
            var e = Assert.Throws<TuningJsonException>(() => StageJson.Parse("{ \"stages\": [ { \"id\": \"s\" } ] }", _source));

            Assert.That(e.Item, Is.EqualTo("stages[0].sections"));
        }

        [Test]
        public void AWaveWithoutEnemiesIsRefused()
        {
            var e = Assert.Throws<TuningJsonException>(() => StageJson.Parse(
                "{ \"stages\": [ { \"id\": \"s\", \"sections\": [ { \"id\": \"a\", \"right\": 5, \"waves\": [ { \"enemies\": [] } ] }, " + _bossSection + " ] } ] }",
                _source));

            Assert.That(e.Item, Is.EqualTo("stages[0].sections[0].waves[0].enemies"));
        }

        [Test]
        public void ThePlayerMustStartInTheFirstSection()
        {
            var e = Assert.Throws<TuningJsonException>(() => StageJson.Parse(
                "{ \"stages\": [ { \"id\": \"s\", \"playerX\": 30, \"sections\": [ " + _bossSection + " ] } ] }", _source));

            Assert.That(e.Item, Is.EqualTo("stages[0].playerX"));
        }

        [Test]
        public void AMissingFileFallsBackToTheDefaultsAndSaysSo()
        {
            var problems = new List<string>();

            var catalog = StageJson.Read(null, _source, problems);

            Assert.That(catalog, Is.SameAs(StageCatalog.Default));
            Assert.That(problems, Is.EqualTo(_missingMessage));
        }

        [Test]
        public void ABrokenFileFallsBackToTheDefaultsAndSaysWhere()
        {
            var problems = new List<string>();

            var catalog = StageJson.Read("{ \"lives\": -1 }", _source, problems);

            Assert.That(catalog, Is.SameAs(StageCatalog.Default));
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.StartWith("[Brawler] ").And.Contain("lives").And.EndWith("; using the built-in defaults"));
        }
    }
}
