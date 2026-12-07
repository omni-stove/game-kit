using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class ContentReferenceProblemTests
    {
        private const string _problem = "uses the skill 'fire', which is not in the skills";

        [Test]
        public void TheMessageNamesTheFileAndTheItem()
        {
            var e = new ContentReferenceProblem("items", "items[0].skillId", _problem);

            Assert.That(e.File, Is.EqualTo("items"));
            Assert.That(e.Item, Is.EqualTo("items[0].skillId"));
            Assert.That(e.Problem, Is.EqualTo(_problem));
            Assert.That(e.Message, Does.StartWith("items item 'items[0].skillId' uses the skill 'fire', which is not in the skills"));
        }

        [Test]
        public void ItIsAnArgumentExceptionSoContentChecksStillCatchIt()
        {
            Assert.That(new ContentReferenceProblem("items", "x", "y"), Is.InstanceOf<ArgumentException>());
        }

        [Test]
        public void ToTuningJsonExceptionAddsTheSourceItWasReadFrom()
        {
            var problem = new ContentReferenceProblem("items", "items[0].skillId", _problem);

            var e = problem.ToTuningJsonException("rpg items JSON", "Resources/Rpg/items.json");

            Assert.That(e.SourceName, Is.EqualTo("Resources/Rpg/items.json"));
            Assert.That(e.Item, Is.EqualTo("items[0].skillId"));
            Assert.That(
                e.Message,
                Is.EqualTo("rpg items JSON 'Resources/Rpg/items.json' item 'items[0].skillId' is invalid: uses the skill 'fire', which is not in the skills"));
            Assert.That(e.InnerException, Is.SameAs(problem));
        }

        [Test]
        public void ToTuningJsonExceptionNamesAnUnnamedSource()
        {
            var e = new ContentReferenceProblem("maps", "maps[1].id", "is unknown").ToTuningJsonException("rpg maps JSON", " ");

            Assert.That(e.SourceName, Is.EqualTo("(unnamed rpg maps JSON)"));
            Assert.That(e.Message, Is.EqualTo("rpg maps JSON '(unnamed rpg maps JSON)' item 'maps[1].id' is invalid: is unknown"));
        }

        [Test]
        public void ToTuningJsonExceptionNeedsAKind()
        {
            Assert.Throws<ArgumentException>(() => new ContentReferenceProblem("maps", "x", "y").ToTuningJsonException(string.Empty, "maps.json"));
        }
    }
}
