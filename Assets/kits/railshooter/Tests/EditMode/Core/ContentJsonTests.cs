using System;
using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;

namespace RailShooter.Core.Tests
{
    public sealed class ContentJsonTests
    {
        private const string _paths = "{\"paths\":[{\"id\":\"canyon\",\"points\":[[0,0,0],[0,0,100]],\"speeds\":[25]}]}";
        private const string _enemies = "{\"enemies\":[{\"id\":\"drone\",\"motion\":\"Turret\"}],\"bosses\":[{\"id\":\"gate\",\"parts\":[{\"id\":\"core\"}]}]}";
        private const string _stages = "{\"stages\":[{\"id\":\"run\",\"pathId\":\"canyon\",\"bossId\":\"gate\",\"spawns\":[{\"at\":10,\"enemyId\":\"drone\"}]}]}";

        private static readonly float[] _canyonSpeeds = { 25f };

        private static readonly string[] _missingProblems =
        {
            "[RailShooter] no 'RailShooter/tuning' was found; using the built-in defaults",
            "[RailShooter] no 'RailShooter/paths' was found; using the built-in defaults",
            "[RailShooter] no 'RailShooter/enemies' was found; using the built-in defaults",
            "[RailShooter] no 'RailShooter/stages' was found; using the built-in defaults",
        };

        [Test]
        public void ReadableFilesAreUsedWithoutProblems()
        {
            var problems = new List<string>();

            var content = Read("{\"lockOnLimit\":3}", _paths, _enemies, _stages, problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content.Spec.LockOnLimit, Is.EqualTo(3));
            var game = content.NewGame("run");
            Assert.That(game.Runner.Path.Speeds, Is.EqualTo(_canyonSpeeds));
            Assert.That(game.Stage.BossId, Is.EqualTo("gate"));
        }

        [Test]
        public void AMissingFileFallsBackToTheDefaultsAndSaysSo()
        {
            var problems = new List<string>();

            var content = ContentJson.Read(
                new ContentSource(null, "RailShooter/tuning"),
                new ContentSource(null, "RailShooter/paths"),
                new ContentSource(null, "RailShooter/enemies"),
                new ContentSource(null, "RailShooter/stages"),
                problems);

            Assert.That(content.Spec, Is.SameAs(Spec.Default));
            Assert.That(content.Paths, Is.SameAs(PathCatalog.Default));
            Assert.That(content.Enemies, Is.SameAs(EnemyCatalog.Default));
            Assert.That(content.Stages, Is.SameAs(StageCatalog.Default));
            Assert.That(problems, Is.EqualTo(_missingProblems));
        }

        [Test]
        public void ABrokenFileFallsBackOnlyForThatFile()
        {
            var problems = new List<string>();

            var content = Read("{\"lockOnLimit\":0}", _paths, _enemies, _stages, problems);

            Assert.That(content.Spec, Is.SameAs(Spec.Default));
            Assert.That(content.Paths.Contains("canyon"), Is.True);
            Assert.That(content.Stages.Contains("run"), Is.True);
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.StartWith("[RailShooter] ").And.Contain("lockOnLimit").And.EndWith("; using the built-in defaults"));
        }

        [TestCase("{\"stages\":[{\"id\":\"run\",\"pathId\":\"valley\"}]}", "path 'valley'")]
        [TestCase("{\"stages\":[{\"id\":\"run\",\"pathId\":\"canyon\",\"spawns\":[{\"at\":10,\"enemyId\":\"wasp\"}]}]}", "enemy 'wasp'")]
        [TestCase("{\"stages\":[{\"id\":\"run\",\"pathId\":\"canyon\",\"bossId\":\"tower\"}]}", "boss 'tower'")]
        [TestCase("{\"stages\":[{\"id\":\"run\",\"pathId\":\"canyon\",\"spawns\":[{\"at\":150,\"enemyId\":\"drone\"}]}]}", "past the end of path 'canyon'")]
        [TestCase("{\"stages\":[{\"id\":\"run\",\"pathId\":\"canyon\",\"rings\":[{\"at\":150}]}]}", "a ring at 150, past the end of path 'canyon'")]
        public void AStageThatNamesSomethingMissingFallsBackForAllFiles(string stages, string named)
        {
            var problems = new List<string>();

            var content = Read("{}", _paths, _enemies, stages, problems);

            Assert.That(content, Is.SameAs(Content.Default));
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.StartWith("[RailShooter] the JSON files do not fit together (").And.Contain(named));
        }

        [Test]
        public void SpawnsAndRingsUpToTheEndOfThePathAreKept()
        {
            var problems = new List<string>();
            var stages = "{\"stages\":[{\"id\":\"run\",\"pathId\":\"canyon\",\"spawns\":[{\"at\":99.5,\"enemyId\":\"drone\"}],\"rings\":[{\"at\":99.5}]}]}";

            var content = Read("{}", _paths, _enemies, stages, problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content.Stages.Find("run").Rings[0].At, Is.EqualTo(99.5f));
        }

        [Test]
        public void AnUnknownStageIdIsRefused()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Content.Default.NewGame("missing"));
        }

        private static Content Read(string tuning, string paths, string enemies, string stages, ICollection<string> problems)
        {
            return ContentJson.Read(
                new ContentSource(tuning, "tuning.json"),
                new ContentSource(paths, "paths.json"),
                new ContentSource(enemies, "enemies.json"),
                new ContentSource(stages, "stages.json"),
                problems);
        }
    }
}
