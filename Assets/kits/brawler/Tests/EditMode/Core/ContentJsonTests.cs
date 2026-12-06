using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Brawler.Core.Tests
{
    public sealed class ContentJsonTests
    {
        private static readonly Source _tuning = new Source("{}", "tuning.json");
        private static readonly Source _moves = new Source("{}", "moves.json");
        private static readonly Source _stages = new Source("{}", "stages.json");

        [Test]
        public void FilesThatFitTogetherAreReadAsWritten()
        {
            var problems = new List<string>();

            var content = ContentJson.Read(_tuning, _moves, new Source("{ \"attackers\": 3 }", "enemies.json"), _stages, problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content.Enemies.Attackers, Is.EqualTo(3));
        }

        [Test]
        public void AnEnemyAttackThatIsNotAMoveFallsBackToAllDefaults()
        {
            var problems = new List<string>();
            var enemies = new Source("{ \"attackers\": 3, \"enemies\": [ { \"id\": \"grunt\", \"attack\": \"headbutt\" }, { \"id\": \"brute\" }, { \"id\": \"boss\" } ] }", "enemies.json");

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
            var enemies = new Source("{ \"enemies\": [ { \"id\": \"grunt\" }, { \"id\": \"boss\" } ] }", "enemies.json");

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
            var missing = new Source(null, "x");

            var content = ContentJson.Read(missing, missing, missing, missing, problems);

            Assert.That(content.Enemies, Is.SameAs(EnemyCatalog.Default));
            Assert.That(content.Stages, Is.SameAs(StageCatalog.Default));
            Assert.That(problems, Has.Count.EqualTo(4));
        }
    }
}
