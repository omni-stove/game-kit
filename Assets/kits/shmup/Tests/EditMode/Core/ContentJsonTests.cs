using System;
using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;

namespace Shmup.Core.Tests
{
    public sealed class ContentJsonTests
    {
        private const string _tuning = "{'lives':5}";
        private const string _patterns = "{'patterns':[{'id':'ring','kind':'Ring','count':4}]}";
        private const string _enemies = "{'enemies':[{'id':'bee','patternId':'ring'},{'id':'queen','phases':[{'health':5,'patternId':'ring','seconds':10}]}]}";
        private const string _stage = "{'spawns':[{'enemyId':'bee','path':[[0,0],[1,1]]}],'boss':{'enemyId':'queen','path':[[100,300]]}}";

        [Test]
        public void FilesThatFitTogetherAreReadWithoutProblems()
        {
            var problems = new List<string>();

            var content = Read(_tuning, _patterns, _enemies, _stage, problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content.Spec.Lives, Is.EqualTo(5));
            Assert.That(content.Patterns.Contains("ring"), Is.True);
            Assert.That(content.Enemies.Find("queen").Phases[0].Seconds, Is.EqualTo(10f));
            Assert.That(content.Stage.Boss.EnemyId, Is.EqualTo("queen"));
        }

        [Test]
        public void AMissingFileFallsBackToItsDefaultAlone()
        {
            var problems = new List<string>();

            var content = ContentJson.Read(
                new ContentSource(null, "Shmup/tuning"), Src(_patterns, "patterns.json"), Src(_enemies, "enemies.json"), Src(_stage, "stage.json"), problems);

            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Is.EqualTo("[Shmup] no 'Shmup/tuning' was found; using the built-in defaults"));
            Assert.That(content.Spec, Is.SameAs(Spec.Default));
            Assert.That(content.Stage.Boss.EnemyId, Is.EqualTo("queen"), "the other files are still used");
        }

        [Test]
        public void ABrokenFileFallsBackToItsDefaultAndSaysWhere()
        {
            var problems = new List<string>();

            var content = Read("{'lives':0}", _patterns, _enemies, _stage, problems);

            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.StartWith("[Shmup] ").And.Contain("tuning.json").And.Contain("lives").And.EndWith("; using the built-in defaults"));
            Assert.That(content.Spec, Is.SameAs(Spec.Default));
            Assert.That(content.Enemies.Contains("bee"), Is.True);
        }

        [TestCase("{'enemies':[{'id':'bee','patternId':'laser'},{'id':'queen'}]}", _stage, "laser")]
        [TestCase(_enemies, "{'spawns':[{'enemyId':'wasp','path':[[0,0],[1,1]]}],'boss':{'enemyId':'queen','path':[[0,0]]}}", "wasp")]
        [TestCase(_enemies, "{'boss':{'enemyId':'king','path':[[0,0]]}}", "king")]
        public void FilesThatDoNotFitTogetherFallBackToAllTheDefaults(string enemies, string stage, string missing)
        {
            var problems = new List<string>();

            var content = Read(_tuning, _patterns, enemies, stage, problems);

            Assert.That(content, Is.SameAs(Content.Default));
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.StartWith("[Shmup] the JSON files do not fit together (").And.Contain("'" + missing + "'"));
        }

        [Test]
        public void TheDefaultsFitTogether()
        {
            Assert.DoesNotThrow(() => _ = new Content(Spec.Default, PatternCatalog.Default, EnemyCatalog.Default, StageSpec.Default));
        }

        [Test]
        public void ProblemsAreRequired()
        {
            Assert.Throws<ArgumentNullException>(() => ContentJson.Read(default, default, default, default, null));
        }

        private static Content Read(string tuning, string patterns, string enemies, string stage, List<string> problems)
        {
            return ContentJson.Read(Src(tuning, "tuning.json"), Src(patterns, "patterns.json"), Src(enemies, "enemies.json"), Src(stage, "stage.json"), problems);
        }

        private static ContentSource Src(string json, string name)
        {
            return new ContentSource(json.Replace('\'', '"'), name);
        }
    }
}
