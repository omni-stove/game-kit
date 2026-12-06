using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class DamagePartTests
    {
        private static readonly string[] _types = { "physical", "fire" };
        private static readonly string[] _onlyTail = { "tail" };

        [Test]
        public void ALeftOutPartUsesTheDefaults()
        {
            var part = new DamagePart(" body ");

            Assert.That(part.Id, Is.EqualTo("body"));
            Assert.That(part.Multiplier, Is.EqualTo(DamagePart.DefaultMultiplier));
            Assert.That(part.Durability, Is.EqualTo(DamagePart.DefaultDurability));
            Assert.That(part.BrokenMultiplier, Is.EqualTo(DamagePart.DefaultMultiplier));
            Assert.That(part.Breakable, Is.False);
        }

        [Test]
        public void TheBrokenMultiplierFollowsTheMultiplierWhenLeftOut()
        {
            Assert.That(new DamagePart("head", 2f, 10).BrokenMultiplier, Is.EqualTo(2f));
            Assert.That(new DamagePart("horn", 0.5f, 10, 3f).BrokenMultiplier, Is.EqualTo(3f));
        }

        [Test]
        public void ABadPartIsRefused()
        {
            Assert.That(Assert.Throws<ArgumentException>(() => new DamagePart(" ")).ParamName, Is.EqualTo("id"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => new DamagePart("head", -1f)).ParamName, Is.EqualTo("multiplier"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => new DamagePart("head", float.NaN)).ParamName, Is.EqualTo("multiplier"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => new DamagePart("head", 1f, -1)).ParamName, Is.EqualTo("durability"));
            Assert.That(
                Assert.Throws<ArgumentOutOfRangeException>(() => new DamagePart("head", 1f, 5, float.PositiveInfinity)).ParamName,
                Is.EqualTo("brokenMultiplier"));
        }

        [Test]
        public void TheSetFindsAPartByItsTrimmedId()
        {
            var set = Set(new DamagePart("head", 2f), new DamagePart("arm", 0.5f));

            Assert.That(set.Find(" head ").Multiplier, Is.EqualTo(2f));
            Assert.That(set.Find("tail"), Is.Null);
            Assert.That(set.Find(null), Is.Null);
            Assert.That(set.Require("arm").Multiplier, Is.EqualTo(0.5f));
            Assert.That(Assert.Throws<ArgumentException>(() => set.Require("tail")).ParamName, Is.EqualTo("partId"));
            Assert.That(DamagePartSet.None.Parts, Is.Empty);
        }

        [Test]
        public void TheSetRefusesATwiceNamedPartAndNull()
        {
            Assert.That(Assert.Throws<ArgumentException>(() => Set(new DamagePart("head"), new DamagePart(" head"))).ParamName, Is.EqualTo("parts"));
            Assert.That(Assert.Throws<ArgumentException>(() => Set(new DamagePart("head"), null)).ParamName, Is.EqualTo("parts"));
        }

        [Test]
        public void APartBreaksWhenItsDurabilityRunsOut()
        {
            var tracker = new DamagePartTracker(Set(new DamagePart("tail", 1f, 10, 2f)));
            var broken = new List<string>();
            tracker.Broken += broken.Add;

            Assert.That(tracker.Remaining("tail"), Is.EqualTo(10));
            Assert.That(tracker.Hit("tail", 4), Is.False);
            Assert.That(tracker.Remaining("tail"), Is.EqualTo(6));
            Assert.That(tracker.IsBroken("tail"), Is.False);
            Assert.That(tracker.Multiplier("tail"), Is.EqualTo(1f));

            Assert.That(tracker.Hit("tail", 9), Is.True);
            Assert.That(tracker.Remaining("tail"), Is.EqualTo(0));
            Assert.That(tracker.IsBroken("tail"), Is.True);
            Assert.That(tracker.Multiplier("tail"), Is.EqualTo(2f));
            Assert.That(broken, Is.EqualTo(_onlyTail));

            Assert.That(tracker.Hit("tail", 5), Is.False, "a broken part does not break again");
            Assert.That(broken.Count, Is.EqualTo(1));
        }

        [Test]
        public void AnUnbreakablePartNeverBreaks()
        {
            var tracker = new DamagePartTracker(Set(new DamagePart("head", 2f)));
            var broken = 0;
            tracker.Broken += _ => broken++;

            Assert.That(tracker.Hit("head", 1000), Is.False);
            Assert.That(tracker.IsBroken("head"), Is.False);
            Assert.That(tracker.Remaining("head"), Is.EqualTo(0));
            Assert.That(tracker.Multiplier("head"), Is.EqualTo(2f));
            Assert.That(broken, Is.EqualTo(0));
        }

        [Test]
        public void NoDamageDoesNotBreakAPart()
        {
            var tracker = new DamagePartTracker(Set(new DamagePart("arm", 1f, 1)));

            Assert.That(tracker.Hit("arm", 0), Is.False);
            Assert.That(tracker.Remaining("arm"), Is.EqualTo(1));
        }

        [Test]
        public void RestoreMendsEveryPart()
        {
            var tracker = new DamagePartTracker(Set(new DamagePart("arm", 1f, 5, 0f), new DamagePart("leg", 1f, 8)));
            tracker.Hit("arm", 5);
            tracker.Hit("leg", 3);

            tracker.Restore();

            Assert.That(tracker.IsBroken("arm"), Is.False);
            Assert.That(tracker.Remaining("arm"), Is.EqualTo(5));
            Assert.That(tracker.Remaining("leg"), Is.EqualTo(8));
            Assert.That(tracker.Multiplier("arm"), Is.EqualTo(1f));
        }

        [Test]
        public void TwoTrackersOnOneSetKeepTheirOwnDamage()
        {
            var set = Set(new DamagePart("tail", 1f, 3));
            var first = new DamagePartTracker(set);
            var second = new DamagePartTracker(set);

            first.Hit("tail", 3);

            Assert.That(first.IsBroken("tail"), Is.True);
            Assert.That(second.IsBroken("tail"), Is.False);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("  ")]
        public void NoPartTakesNoMultiplier(string partId)
        {
            var tracker = new DamagePartTracker(Set(new DamagePart("head", 2f)));

            Assert.That(tracker.Multiplier(partId), Is.EqualTo(DamagePartTracker.NoPartMultiplier));
        }

        [Test]
        public void AnUnknownPartIsRefused()
        {
            var tracker = new DamagePartTracker(Set(new DamagePart("head", 2f)));

            Assert.That(Assert.Throws<ArgumentException>(() => tracker.Multiplier("tail")).ParamName, Is.EqualTo("partId"));
            Assert.Throws<ArgumentException>(() => tracker.Hit("tail", 1));
            Assert.Throws<ArgumentException>(() => tracker.Remaining("tail"));
            Assert.Throws<ArgumentException>(() => tracker.IsBroken("tail"));
            Assert.That(tracker.Hit(null, 1), Is.False);
            Assert.That(tracker.Hit("", 1), Is.False);
        }

        [Test]
        public void BadTrackerArgumentsAreRefused()
        {
            Assert.Throws<ArgumentNullException>(() => new DamagePartTracker(null));
            var tracker = new DamagePartTracker(Set(new DamagePart("head")));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => tracker.Hit("head", -1)).ParamName, Is.EqualTo("damage"));
        }

        [Test]
        public void ThePartMultiplierScalesTheDamage()
        {
            var tracker = new DamagePartTracker(Set(new DamagePart("head", 2f), new DamagePart("arm", 0.5f)));
            var calculator = Calculator();

            Assert.That(calculator.Calculate(10f, "physical", DamageResistanceSet.None, tracker, "head"), Is.EqualTo(20));
            Assert.That(calculator.Calculate(10f, "physical", DamageResistanceSet.None, tracker, "arm"), Is.EqualTo(5));
            Assert.That(calculator.Calculate(10f, "physical", DamageResistanceSet.None, tracker, null), Is.EqualTo(10));
        }

        [Test]
        public void ThePartMultiplierComesBeforeTheResistances()
        {
            var tracker = new DamagePartTracker(Set(new DamagePart("head", 2f)));
            var resistances = new DamageResistanceSet(new[]
            {
                new DamageResistance("fire", DamageResistanceKind.Multiplier, 0.5f),
                new DamageResistance("fire", DamageResistanceKind.Reduction, 3f),
            });

            // 10 × 2 × 0.5 − 3 = 7
            Assert.That(Calculator().Calculate(10f, "fire", resistances, tracker, "head"), Is.EqualTo(7));
        }

        [Test]
        public void ABrokenPartUsesItsBrokenMultiplier()
        {
            var tracker = new DamagePartTracker(Set(new DamagePart("shell", 0.25f, 4, 1.5f)));
            var calculator = Calculator();

            // 10 × 0.25 = 2.5 → 四捨五入で 3
            var first = calculator.Calculate(10f, "physical", DamageResistanceSet.None, tracker, "shell");
            Assert.That(first, Is.EqualTo(3));
            Assert.That(tracker.Hit("shell", first), Is.False);

            var second = calculator.Calculate(10f, "physical", DamageResistanceSet.None, tracker, "shell");
            Assert.That(tracker.Hit("shell", second), Is.True);

            Assert.That(calculator.Calculate(10f, "physical", DamageResistanceSet.None, tracker, "shell"), Is.EqualTo(15));
        }

        [TestCase(0, 0)]
        [TestCase(1, 1)]
        public void AZeroPartMultiplierRisesToTheMinimumDamage(int minimumDamage, int expected)
        {
            var calculator = new DamageCalculator(new DamageTypeSpec(_types, minimumDamage: minimumDamage));
            var tracker = new DamagePartTracker(Set(new DamagePart("armor", 0f)));

            Assert.That(calculator.Calculate(10f, "physical", DamageResistanceSet.None, tracker, "armor"), Is.EqualTo(expected));
            Assert.That(calculator.Calculate(0f, "physical", DamageResistanceSet.None, tracker, "armor"), Is.EqualTo(0));
        }

        [Test]
        public void AHugePartMultiplierStopsAtTheLargestInt()
        {
            var tracker = new DamagePartTracker(Set(new DamagePart("core", 1e30f)));

            Assert.That(Calculator().Calculate(1e30f, "physical", DamageResistanceSet.None, tracker, "core"), Is.EqualTo(int.MaxValue));
        }

        [Test]
        public void BadPartArgumentsToTheCalculatorAreRefused()
        {
            var tracker = new DamagePartTracker(Set(new DamagePart("head", 2f)));
            var calculator = Calculator();

            Assert.That(
                Assert.Throws<ArgumentNullException>(() => calculator.Calculate(10f, "physical", DamageResistanceSet.None, null, "head")).ParamName,
                Is.EqualTo("parts"));
            Assert.That(
                Assert.Throws<ArgumentException>(() => calculator.Calculate(10f, "physical", DamageResistanceSet.None, tracker, "tail")).ParamName,
                Is.EqualTo("partId"));
            Assert.Throws<ArgumentOutOfRangeException>(() => calculator.Calculate(-1f, "physical", DamageResistanceSet.None, tracker, "head"));
        }

        private static DamageCalculator Calculator()
        {
            return new DamageCalculator(new DamageTypeSpec(_types));
        }

        private static DamagePartSet Set(params DamagePart[] parts)
        {
            return new DamagePartSet(parts);
        }
    }
}
