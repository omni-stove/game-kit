using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class SaveMigrationTests
    {
        private const string _kind = "demo save JSON";
        private const string _source = "slot";

        // 定数配列を直接渡すと CA1861 になるので、欄に置く
        private static readonly string[] _versionThreeItems = { "version", "title", "stats", "level" };

        // 仮の形: 版 1 は name と hp を持つ。版 2 で name を title に改め、版 3 で hp を stats の中に移して level を足す。
        private static readonly SaveMigrationStep _renameName = new SaveMigrationStep(1, save =>
        {
            save["title"] = save["name"];
            save.Remove("name");
        });

        private static readonly SaveMigrationStep _moveHp = new SaveMigrationStep(2, save =>
        {
            save["stats"] = new Dictionary<string, object> { ["hp"] = (long)save["hp"] };
            save.Remove("hp");
            save["level"] = 1;
        });

        [Test]
        public void ASaveOfVersionOneGoesThroughBothStepsAndIsReadAsVersionThree()
        {
            var save = Parse("{\"version\":1,\"name\":\"Ann\",\"hp\":10}");

            var upgraded = Demo().Upgrade(save, out var refusal, out var problem);

            Assert.That(problem, Is.Null);
            Assert.That(refusal, Is.EqualTo(SaveUpgradeRefusal.None));
            Assert.That(upgraded["version"], Is.EqualTo(3L));
            Assert.That(upgraded["title"], Is.EqualTo("Ann"));
            Assert.That(upgraded.ContainsKey("name"), Is.False);
            Assert.That(upgraded.ContainsKey("hp"), Is.False);
            Assert.That(((Dictionary<string, object>)upgraded["stats"])["hp"], Is.EqualTo(10L));
            Assert.That(upgraded["level"], Is.EqualTo(1L), "an int a step puts is read as the long SaveJson.Parse gives");
        }

        [Test]
        public void TheInputIsNotChanged()
        {
            const string text = "{\"version\":1,\"name\":\"Ann\",\"hp\":10,\"tags\":[\"a\",{\"b\":true}]}";
            var save = Parse(text);

            var upgraded = Demo().Upgrade(save, out _);
            ((List<object>)upgraded["tags"]).Add("c");

            Assert.That(save, Is.EqualTo(Parse(text)));
        }

        [Test]
        public void ASaveOfAMiddleVersionOnlyTakesTheStepsAfterIt()
        {
            var renamed = 0;
            var migration = new SaveMigration(3, new[]
            {
                new SaveMigrationStep(1, _ => renamed++),
                _moveHp,
            });

            var upgraded = migration.Upgrade(Parse("{\"version\":2,\"title\":\"Ann\",\"hp\":5}"), out var problem);

            Assert.That(problem, Is.Null);
            Assert.That(renamed, Is.Zero);
            Assert.That(upgraded["version"], Is.EqualTo(3L));
            Assert.That(((Dictionary<string, object>)upgraded["stats"])["hp"], Is.EqualTo(5L));
        }

        [Test]
        public void ASaveOfTheCurrentVersionComesBackAsAnEqualCopy()
        {
            var save = Parse("{\"version\":3,\"title\":\"Ann\",\"stats\":{\"hp\":5},\"level\":2}");

            var upgraded = Demo().Upgrade(save, out var problem);

            Assert.That(problem, Is.Null);
            Assert.That(upgraded, Is.EqualTo(save));
            Assert.That(upgraded, Is.Not.SameAs(save));
            Assert.That(upgraded["stats"], Is.Not.SameAs(save["stats"]));
        }

        [Test]
        public void WithoutStepsOnlyTheCurrentVersionIsRead()
        {
            var migration = new SaveMigration(2);

            Assert.That(migration.OldestVersion, Is.EqualTo(2));
            Assert.That(migration.CurrentVersion, Is.EqualTo(2));
            Assert.That(migration.VersionKey, Is.EqualTo("version"));
            Assert.That(migration.Upgrade(Parse("{\"version\":2}"), out _), Is.Not.Null);
            Assert.That(migration.Upgrade(Parse("{\"version\":1}"), out var refusal, out _), Is.Null);
            Assert.That(refusal, Is.EqualTo(SaveUpgradeRefusal.TooOld));
        }

        [Test]
        public void TheOldestVersionIsWhereTheStepsStart()
        {
            Assert.That(Demo().OldestVersion, Is.EqualTo(1));
            Assert.That(Demo().CurrentVersion, Is.EqualTo(3));
        }

        [Test]
        public void AGapInTheStepsIsRefusedWhenMade()
        {
            var third = new SaveMigrationStep(3, _ => { });

            var gap = Assert.Throws<ArgumentException>(() => _ = new SaveMigration(4, new[] { _renameName, third }));
            var missingLast = Assert.Throws<ArgumentException>(() => _ = new SaveMigration(4, new[] { _renameName, _moveHp }));

            Assert.That(gap.Message, Does.StartWith("there is no step from version 2 to 3"));
            Assert.That(missingLast.Message, Does.StartWith("there is no step from version 3 to 4"));
        }

        [Test]
        public void StepsThatDoNotLeadToTheCurrentVersionAreRefusedWhenMade()
        {
            var twice = Assert.Throws<ArgumentException>(() => _ = new SaveMigration(3, new[] { _renameName, _renameName, _moveHp }));
            var beyond = Assert.Throws<ArgumentException>(() => _ = new SaveMigration(2, new[] { _renameName, _moveHp }));

            Assert.That(twice.Message, Does.StartWith("there are two steps from version 1"));
            Assert.That(beyond.Message, Does.StartWith("the step from version 2 goes beyond the current version 2"));
            Assert.Throws<ArgumentException>(() => _ = new SaveMigration(3, new SaveMigrationStep[] { _renameName, null, _moveHp }));
            Assert.Throws<ArgumentNullException>(() => _ = new SaveMigration(3, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new SaveMigration(-1));
            Assert.Throws<ArgumentException>(() => _ = new SaveMigration(" ", 1, Array.Empty<SaveMigrationStep>()));
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new SaveMigrationStep(-1, _ => { }));
            Assert.Throws<ArgumentNullException>(() => _ = new SaveMigrationStep(1, null));
        }

        [Test]
        public void ANewerSaveIsRefusedWithItsVersion()
        {
            var save = Parse("{\"version\":4,\"title\":\"Ann\"}");

            var upgraded = Demo().Upgrade(save, out var refusal, out var problem);

            Assert.That(upgraded, Is.Null);
            Assert.That(refusal, Is.EqualTo(SaveUpgradeRefusal.TooNew));
            Assert.That(problem, Is.EqualTo("version 4 is newer than the current version 3"));
        }

        [Test]
        public void ASaveOlderThanTheStepsIsRefusedWithItsVersion()
        {
            var upgraded = Demo().Upgrade(Parse("{\"version\":0,\"name\":\"Ann\",\"hp\":1}"), out var refusal, out var problem);

            Assert.That(upgraded, Is.Null);
            Assert.That(refusal, Is.EqualTo(SaveUpgradeRefusal.TooOld));
            Assert.That(problem, Is.EqualTo("version 0 is older than the oldest readable version 1"));
        }

        [TestCase("{\"name\":\"Ann\",\"hp\":1}")]
        [TestCase("{\"version\":\"1\",\"name\":\"Ann\",\"hp\":1}")]
        [TestCase("{\"version\":true,\"name\":\"Ann\",\"hp\":1}")]
        [TestCase("{\"version\":null,\"name\":\"Ann\",\"hp\":1}")]
        public void ASaveWithoutAnIntegerVersionIsRefused(string text)
        {
            var upgraded = Demo().Upgrade(Parse(text), out var refusal, out var problem);

            Assert.That(upgraded, Is.Null);
            Assert.That(refusal, Is.EqualTo(SaveUpgradeRefusal.NoVersion));
            Assert.That(problem, Is.EqualTo("the save has no integer 'version'"));
        }

        [Test]
        public void AStepThatRefusesTellsWhichVersionItWasUpgrading()
        {
            var migration = new SaveMigration(3, new[]
            {
                _renameName,
                new SaveMigrationStep(2, _ => throw new FormatException("the hp is missing")),
            });
            const string text = "{\"version\":1,\"name\":\"Ann\",\"hp\":1}";
            var save = Parse(text);

            var upgraded = migration.Upgrade(save, out var refusal, out var problem);

            Assert.That(upgraded, Is.Null);
            Assert.That(refusal, Is.EqualTo(SaveUpgradeRefusal.StepFailed));
            Assert.That(problem, Is.EqualTo("upgrading from version 2 to 3 failed: the hp is missing"));
            Assert.That(save, Is.EqualTo(Parse(text)), "the steps before the failure do not reach the input");
        }

        [TestCase("{\"version\":2,\"title\":\"Ann\",\"hp\":\"10\"}")]
        [TestCase("{\"version\":2,\"title\":\"Ann\"}")]
        public void AStepThatMeetsABrokenOldSaveRefusesIt(string text)
        {
            var upgraded = Demo().Upgrade(Parse(text), out var refusal, out var problem);

            Assert.That(upgraded, Is.Null);
            Assert.That(refusal, Is.EqualTo(SaveUpgradeRefusal.StepFailed));
            Assert.That(problem, Does.StartWith("upgrading from version 2 to 3 failed: "));
        }

        [Test]
        public void AStepThatLeavesAValueSaveJsonCannotHoldIsAMistakeInCode()
        {
            var migration = new SaveMigration(2, new[] { new SaveMigrationStep(1, save => save["speed"] = 1.5f) });

            var e = Assert.Throws<InvalidOperationException>(() => migration.Upgrade(Parse("{\"version\":1}"), out _));

            Assert.That(e.Message, Does.StartWith("the step from version 1 holds a Single"));
        }

        [Test]
        public void AnotherVersionKeyCanBeNamed()
        {
            var migration = new SaveMigration("format", 2, new[] { new SaveMigrationStep(1, save => save["added"] = true) });

            var upgraded = migration.Upgrade(Parse("{\"format\":1}"), out var problem);

            Assert.That(problem, Is.Null);
            Assert.That(upgraded["format"], Is.EqualTo(2L));
            Assert.That(upgraded["added"], Is.True);
            Assert.That(migration.Upgrade(Parse("{\"version\":1}"), out problem), Is.Null);
            Assert.That(problem, Is.EqualTo("the save has no integer 'format'"));
        }

        [Test]
        public void TheThrowingFormNamesWhatCouldNotBeRead()
        {
            var tooNew = Assert.Throws<FormatException>(() => Demo().Upgrade(Parse("{\"version\":4}"), "demo"));
            var failed = Assert.Throws<FormatException>(() => Demo().Upgrade(Parse("{\"version\":2,\"title\":\"Ann\"}"), "demo"));

            Assert.That(tooNew.Message, Is.EqualTo("unsupported demo version: version 4 is newer than the current version 3"));
            Assert.That(failed.Message, Does.StartWith("invalid save data: upgrading from version 2 to 3 failed: "));
            Assert.That(Demo().Upgrade(Parse("{\"version\":1,\"name\":\"Ann\",\"hp\":1}"), "demo")["version"], Is.EqualTo(3L));
        }

        [Test]
        public void ADocumentOfTheCurrentVersionIsKeptAsItWasRead()
        {
            const string text = "{ \"version\": 3, \"title\": \"Ann\", \"stats\": { \"hp\": 5 }, \"level\": 2 }";
            var document = new JsonParser(text).ParseDocument();

            Assert.That(Demo().Upgrade(document, text, _source, _kind), Is.SameAs(document));
        }

        [Test]
        public void AnOldDocumentIsReadAgainAfterTheSteps()
        {
            const string text = "{ \"version\": 1, \"name\": \"Ann\", \"hp\": 10 }";

            var upgraded = Demo().Upgrade(new JsonParser(text).ParseDocument(), text, _source, _kind);

            var fields = new ServerDataJson.Fields(_source, _kind, upgraded, string.Empty, _versionThreeItems);
            Assert.That(fields.ReadInt("version", 0), Is.EqualTo(3));
            Assert.That(fields.ReadString("title", null), Is.EqualTo("Ann"));
            Assert.That(fields.ReadInt("level", 0), Is.EqualTo(1));
            Assert.That(JsonWriter.NodeText(upgraded), Does.Contain("\"hp\""));
        }

        [TestCase("{ \"version\": 4, \"title\": \"Ann\" }", "demo save JSON 'slot' item 'version' is invalid: version 4 is newer than the current version 3")]
        [TestCase("{ \"version\": 0, \"name\": \"Ann\" }", "demo save JSON 'slot' item 'version' is invalid: version 0 is older than the oldest readable version 1")]
        [TestCase("{ \"version\": 2, \"title\": \"Ann\" }", "demo save JSON 'slot' is invalid: upgrading from version 2 to 3 failed: ")]
        [TestCase("{ \"name\": \"Ann\" }", "demo save JSON 'slot' has no item 'version'")]
        [TestCase("{ \"version\": \"1\" }", "demo save JSON 'slot' item 'version' must be a whole number")]
        [TestCase("[]", "demo save JSON 'slot': the top level must be an object")]
        public void ADocumentThatCannotBeUpgradedIsRefusedAtItsItem(string text, string expected)
        {
            var document = new JsonParser(text).ParseDocument();

            var e = Assert.Throws<ServerDataJsonException>(() => Demo().Upgrade(document, text, _source, _kind));

            Assert.That(e.Message, Does.StartWith(expected));
        }

        private static SaveMigration Demo()
        {
            // 並びを逆に渡しても、版の順に通す。
            return new SaveMigration(3, new[] { _moveHp, _renameName });
        }

        private static Dictionary<string, object> Parse(string text)
        {
            return (Dictionary<string, object>)SaveJson.Parse(text);
        }
    }
}
