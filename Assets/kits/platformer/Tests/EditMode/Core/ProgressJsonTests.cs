using System;
using NUnit.Framework;

namespace Platformer.Core.Tests
{
    public sealed class ProgressJsonTests
    {
        private static readonly string[] _abilities = { AbilityCatalog.DoubleJumpId, AbilityCatalog.DashId };
        private static readonly string[] _taken = { "double-jump-orb", "dash-orb" };

        [Test]
        public void AWrittenSaveReadsBackTheSame()
        {
            var progress = new Progress(MapSpec.PitId, "pit-save", _abilities, _taken);

            var read = ProgressJson.Read(ProgressJson.Write(progress), "slot", Content.Default);

            Assert.That(read.Room, Is.EqualTo(MapSpec.PitId));
            Assert.That(read.SavePoint, Is.EqualTo("pit-save"));
            Assert.That(read.Abilities, Is.EqualTo(TestContent.Of(AbilityCatalog.DashId, AbilityCatalog.DoubleJumpId)));
            Assert.That(read.Taken, Is.EqualTo(TestContent.Of("dash-orb", "double-jump-orb")));
        }

        [Test]
        public void TheSameProgressAlwaysWritesTheSameText()
        {
            var one = new Progress(MapSpec.PitId, "pit-save", _abilities, _taken);
            var two = new Progress(MapSpec.PitId, "pit-save", new[] { _abilities[1], _abilities[0] }, new[] { _taken[1], _taken[0] });

            Assert.That(ProgressJson.Write(one), Is.EqualTo(ProgressJson.Write(two)));
            Assert.That(ProgressJson.Write(one), Does.Contain("\"version\": " + ProgressJson.CurrentVersion));
        }

        [Test]
        public void ASaveOfTheCurrentVersionIsWrittenBackToTheSameText()
        {
            var saved = ProgressJson.Write(new Progress(MapSpec.PitId, "pit-save", _abilities, _taken));
            Assert.That(saved, Does.Contain("\"version\": 1"));

            Assert.That(ProgressJson.Write(ProgressJson.Read(saved, "slot", Content.Default)), Is.EqualTo(saved));
        }

        [Test]
        public void ANewerVersionIsRefusedWithTheVersionInTheMessage()
        {
            var e = Assert.Throws<FormatException>(() => ProgressJson.Read(
                "{ \"version\": 2, \"room\": \"pit\", \"savePoint\": \"pit-save\", \"abilities\": [], \"taken\": [] }", "slot", Content.Default));

            Assert.That(e.Message, Is.EqualTo("platformer save JSON 'slot' item 'version' is invalid: version 2 is newer than the current version 1"));
        }

        [TestCase("{ \"version\": 2, \"room\": \"pit\", \"savePoint\": \"pit-save\", \"abilities\": [], \"taken\": [] }", "version")]
        [TestCase("{ \"version\": 1, \"room\": \"attic\", \"savePoint\": \"pit-save\", \"abilities\": [], \"taken\": [] }", "attic")]
        [TestCase("{ \"version\": 1, \"room\": \"pit\", \"savePoint\": \"entry-save\", \"abilities\": [], \"taken\": [] }", "entry-save")]
        [TestCase("{ \"version\": 1, \"room\": \"pit\", \"savePoint\": \"pit-save\", \"abilities\": [\"fly\"], \"taken\": [] }", "abilities[0]")]
        [TestCase("{ \"version\": 1, \"room\": \"pit\", \"savePoint\": \"pit-save\", \"abilities\": [], \"taken\": [\"gem\"] }", "taken[0]")]
        [TestCase("{ \"version\": 1, \"room\": \"pit\", \"savePoint\": \"pit-save\", \"abilities\": [] }", "taken")]
        [TestCase("{ \"version\": 1, \"room\": \"pit\", \"savePoint\": \"pit-save\", \"abilities\": [], \"taken\": [], \"hp\": 3 }", "hp")]
        [TestCase("{ \"version\": 1, ", "platformer save JSON")]
        public void ASaveThatDoesNotFitIsRefusedWithWhere(string text, string where)
        {
            var e = Assert.Throws<FormatException>(() => ProgressJson.Read(text, "slot", Content.Default));

            Assert.That(e.Message, Does.Contain(where));
        }

        [Test]
        public void MissingPartsAreRefused()
        {
            Assert.Throws<ArgumentNullException>(() => ProgressJson.Write(null));
            Assert.Throws<ArgumentNullException>(() => ProgressJson.Read(null, "slot", Content.Default));
            Assert.Throws<ArgumentNullException>(() => ProgressJson.Read("{}", "slot", null));
            Assert.Throws<ArgumentException>(() => _ = new Progress(" ", "s", _abilities, _taken));
            Assert.Throws<ArgumentNullException>(() => _ = new Progress("r", "s", null, _taken));
        }
    }
}
