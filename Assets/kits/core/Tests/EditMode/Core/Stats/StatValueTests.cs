using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class StatValueTests
    {
        [Test]
        public void KeepsTheIdAndTheValue()
        {
            var value = new StatValue("attack", 12.5f);

            Assert.That(value.StatId, Is.EqualTo("attack"));
            Assert.That(value.Value, Is.EqualTo(12.5f));
        }

        [Test]
        public void ANegativeValueIsKept()
        {
            Assert.That(new StatValue("evasion", -3f).Value, Is.EqualTo(-3f));
        }

        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        [TestCase(float.NegativeInfinity)]
        public void ANonFiniteValueIsRefused(float value)
        {
            var error = Assert.Throws<ArgumentOutOfRangeException>(() => new StatValue("attack", value));

            Assert.That(error.ParamName, Is.EqualTo("value"));
        }

        [TestCase(null)]
        [TestCase("")]
        public void AMissingIdIsRefused(string statId)
        {
            Assert.Throws<ArgumentException>(() => new StatValue(statId, 1f));
        }

        [Test]
        public void ListedTurnsNullIntoAnEmptyList()
        {
            Assert.That(StatValues.Listed(null, "stats"), Is.Empty);
        }

        [Test]
        public void ListedKeepsTheOrderAndCopiesTheList()
        {
            var attack = new StatValue("attack", 10f);
            var defense = new StatValue("defense", 4f);
            var source = new[] { attack, defense };

            var listed = StatValues.Listed(source, "stats");
            source[0] = defense;

            Assert.That(listed, Is.EqualTo(new[] { attack, defense }));
        }

        [Test]
        public void ListedRefusesTheSameStatTwiceWithTheGivenName()
        {
            var stats = new[] { new StatValue("attack", 10f), new StatValue("attack", 12f) };

            var error = Assert.Throws<ArgumentException>(() => StatValues.Listed(stats, "members[0].stats"));

            Assert.That(error.ParamName, Is.EqualTo("members[0].stats"));
            Assert.That(error.Message, Does.Contain("'attack'"));
        }

        [Test]
        public void ListedRefusesANullEntry()
        {
            var stats = new[] { new StatValue("attack", 10f), null };

            Assert.Throws<ArgumentException>(() => StatValues.Listed(stats, "stats"));
        }

        [Test]
        public void FindReturnsTheStatWithTheIdOrNull()
        {
            var attack = new StatValue("attack", 10f);
            var stats = StatValues.Listed(new[] { attack, new StatValue("defense", 4f) }, "stats");

            Assert.That(StatValues.Find(stats, "attack"), Is.SameAs(attack));
            Assert.That(StatValues.Find(stats, "Attack"), Is.Null);
            Assert.That(StatValues.Find(stats, "speed"), Is.Null);
            Assert.That(StatValues.Find(stats, null), Is.Null);
            Assert.That(StatValues.Find(null, "attack"), Is.Null);
        }
    }
}
