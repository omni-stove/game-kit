using System;
using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;

namespace Brawler.Core.Tests
{
    public sealed class ContentJsonTests
    {
        private static readonly ContentSource _tuning = new ContentSource("{}", "tuning.json");
        private static readonly ContentSource _moves = new ContentSource("{}", "moves.json");
        private static readonly ContentSource _stages = new ContentSource("{}", "stages.json");

        [Test]
        public void FilesThatFitTogetherAreReadAsWritten()
        {
            var problems = new List<string>();

            var content = ContentJson.Read(_tuning, _moves, new ContentSource("{ \"attackers\": 3 }", "enemies.json"), _stages, problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content.Enemies.Attackers, Is.EqualTo(3));
        }

        [Test]
        public void AnEnemyAttackThatIsNotAMoveFallsBackToAllDefaults()
        {
            var problems = new List<string>();
            var enemies = new ContentSource("{ \"attackers\": 3, \"enemies\": [ { \"id\": \"grunt\", \"attack\": \"headbutt\" }, { \"id\": \"brute\" }, { \"id\": \"boss\" } ] }", "enemies.json");

            var content = ContentJson.Read(_tuning, _moves, enemies, _stages, problems);

            Assert.That(content, Is.SameAs(Content.Default));
            Assert.That(problems, Has.Count.EqualTo(1));

            // 例外の文の後ろに付く引数名の書き方は .NET と Unity の Mono で違うので、前と後ろだけを比べる。
            Assert.That(
                problems[0],
                Does.StartWith("[Brawler] the JSON files do not fit together (enemy 'grunt' attacks with 'headbutt', which is not among the moves")
                    .And.EndWith("); using the built-in defaults for all of them"));
        }

        [Test]
        public void AWaveThatSendsAnUnknownEnemyFallsBackToAllDefaults()
        {
            var problems = new List<string>();
            var enemies = new ContentSource("{ \"enemies\": [ { \"id\": \"grunt\" }, { \"id\": \"boss\" } ] }", "enemies.json");

            var content = ContentJson.Read(_tuning, _moves, enemies, _stages, problems);

            Assert.That(content, Is.SameAs(Content.Default));
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.Contain("'brute'").And.EndWith("using the built-in defaults for all of them"));
        }

        [Test]
        public void AnEnemyThatAttacksWithTheGrabIsRefused()
        {
            var enemies = new EnemyCatalog(new[] { new EnemySpec("grunt", attack: MoveCatalog.DefaultGrabId) });

            var e = Assert.Throws<ArgumentException>(() => new Content(Tuning.Default, MoveCatalog.Default, enemies, StageCatalog.Default));

            Assert.That(e.ParamName, Is.EqualTo("enemies"));
        }

        [Test]
        public void MissingFilesAreEachReportedAndTheDefaultsAreUsed()
        {
            var problems = new List<string>();
            var missing = new ContentSource(null, "x");

            var content = ContentJson.Read(missing, missing, missing, missing, problems);

            Assert.That(content.Enemies, Is.SameAs(EnemyCatalog.Default));
            Assert.That(content.Stages, Is.SameAs(StageCatalog.Default));
            Assert.That(problems, Has.Count.EqualTo(4));
            Assert.That(problems, Has.All.EqualTo("[Brawler] no 'x' was found; using the built-in defaults"));
        }

        [Test]
        public void ABrokenFileFallsBackOnlyForThatFile()
        {
            var problems = new List<string>();

            var content = ContentJson.Read(new ContentSource("{ \"walkSpeed\": 0 }", "tuning.json"), _moves, new ContentSource("{ \"attackers\": 3 }", "enemies.json"), _stages, problems);

            Assert.That(content.Tuning, Is.SameAs(Tuning.Default));
            Assert.That(content.Enemies.Attackers, Is.EqualTo(3));
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.StartWith("[Brawler] ").And.Contain("walkSpeed").And.EndWith("; using the built-in defaults"));
        }
    }
}
