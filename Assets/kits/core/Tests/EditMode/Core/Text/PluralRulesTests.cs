using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed class PluralRulesTests
    {
        private static readonly PluralCategory[] _englishCategories = { PluralCategory.One, PluralCategory.Other };
        private static readonly PluralCategory[] _japaneseCategories = { PluralCategory.Other };
        private static readonly PluralCategory[] _russianCategories = { PluralCategory.One, PluralCategory.Few, PluralCategory.Many, PluralCategory.Other };

        [TestCase(0, PluralCategory.Other)]
        [TestCase(1, PluralCategory.One)]
        [TestCase(2, PluralCategory.Other)]
        [TestCase(11, PluralCategory.Other)]
        [TestCase(21, PluralCategory.Other)]
        [TestCase(-1, PluralCategory.One)]
        public void EnglishUsesOneOnlyForTheWholeNumberOne(int count, PluralCategory expected)
        {
            Assert.That(LanguageRulesFixture.Rules("en").PluralOf(count), Is.EqualTo(expected));
        }

        [TestCase(1f, PluralCategory.One)]
        [TestCase(1.5f, PluralCategory.Other)]
        [TestCase(0.5f, PluralCategory.Other)]
        public void EnglishFloatsWithAFractionAreOther(float count, PluralCategory expected)
        {
            Assert.That(LanguageRulesFixture.Rules("en").PluralOf(count), Is.EqualTo(expected));
        }

        [Test]
        public void EnglishOneWithAVisibleDecimalIsOther()
        {
            Assert.That(LanguageRulesFixture.Rules("en").PluralOf(1.0m), Is.EqualTo(PluralCategory.Other), "\"1.0\" has v = 1");
            Assert.That(LanguageRulesFixture.Rules("en").PluralOf(1m), Is.EqualTo(PluralCategory.One));
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(5)]
        [TestCase(21)]
        [TestCase(1000000)]
        public void JapaneseIsAlwaysOther(int count)
        {
            var rules = LanguageRulesFixture.Rules("ja");

            Assert.That(rules.PluralOf(count), Is.EqualTo(PluralCategory.Other));
            Assert.That(rules.PluralOf(count + 0.5), Is.EqualTo(PluralCategory.Other));
        }

        [TestCase(0, PluralCategory.Many)]
        [TestCase(1, PluralCategory.One)]
        [TestCase(2, PluralCategory.Few)]
        [TestCase(3, PluralCategory.Few)]
        [TestCase(4, PluralCategory.Few)]
        [TestCase(5, PluralCategory.Many)]
        [TestCase(10, PluralCategory.Many)]
        [TestCase(11, PluralCategory.Many)]
        [TestCase(12, PluralCategory.Many)]
        [TestCase(14, PluralCategory.Many)]
        [TestCase(20, PluralCategory.Many)]
        [TestCase(21, PluralCategory.One)]
        [TestCase(22, PluralCategory.Few)]
        [TestCase(25, PluralCategory.Many)]
        [TestCase(101, PluralCategory.One)]
        [TestCase(111, PluralCategory.Many)]
        [TestCase(112, PluralCategory.Many)]
        [TestCase(122, PluralCategory.Few)]
        [TestCase(1001, PluralCategory.One)]
        public void RussianPicksOneFewOrManyByTheLastDigits(int count, PluralCategory expected)
        {
            Assert.That(LanguageRulesFixture.Rules("ru").PluralOf(count), Is.EqualTo(expected));
        }

        [TestCase(1.5f)]
        [TestCase(2.5f)]
        [TestCase(0.1f)]
        public void RussianFractionsAreOther(float count)
        {
            Assert.That(LanguageRulesFixture.Rules("ru").PluralOf(count), Is.EqualTo(PluralCategory.Other));
        }

        [Test]
        public void CategoriesListTheFormsEachLanguageNeedsWithOtherLast()
        {
            Assert.That(LanguageRulesFixture.Rules("en").Plural.Categories, Is.EqualTo(_englishCategories));
            Assert.That(LanguageRulesFixture.Rules("ja").Plural.Categories, Is.EqualTo(_japaneseCategories));
            Assert.That(LanguageRulesFixture.Rules("ru").Plural.Categories, Is.EqualTo(_russianCategories));
        }

        [Test]
        public void NotANumberAndInfinityAreOther()
        {
            var rules = LanguageRulesFixture.Rules("ru");

            Assert.That(rules.PluralOf(double.NaN), Is.EqualTo(PluralCategory.Other));
            Assert.That(rules.PluralOf(double.PositiveInfinity), Is.EqualTo(PluralCategory.Other));
            Assert.That(rules.PluralOf(float.NegativeInfinity), Is.EqualTo(PluralCategory.Other));
        }

        [Test]
        public void OperandsFollowTheVisibleDecimalDigits()
        {
            Assert.That(PluralOperands.Of(1.5), Is.EqualTo(new PluralOperands(1.5, 1, 1, 1, 5, 5)));
            Assert.That(PluralOperands.Of(1.50m), Is.EqualTo(new PluralOperands(1.5, 1, 2, 1, 50, 5)));
            Assert.That(PluralOperands.Of(1.1f), Is.EqualTo(new PluralOperands(1.1, 1, 1, 1, 1, 1)), "a float keeps its own digits");
            Assert.That(PluralOperands.Of(-3L), Is.EqualTo(new PluralOperands(3, 3, 0, 0, 0, 0)));
            Assert.That(PluralOperands.Of(2.0), Is.EqualTo(new PluralOperands(2, 2, 0, 0, 0, 0)));
            Assert.That(PluralOperands.Of(long.MinValue).I, Is.EqualTo(long.MaxValue));
        }

        [TestCase("n = 1", 1, true)]
        [TestCase("n = 1", 2, false)]
        [TestCase("n != 1", 2, true)]
        [TestCase("n = 2..4", 3, true)]
        [TestCase("n = 2..4", 5, false)]
        [TestCase("n = 1,3,5..7", 6, true)]
        [TestCase("n = 1,3,5..7", 4, false)]
        [TestCase("n % 10 = 3", 23, true)]
        [TestCase("n % 10 = 3 and n % 100 != 13", 13, false)]
        [TestCase("n = 0 or n = 1", 1, true)]
        [TestCase("  i = 1  and  v = 0  ", 1, true)]
        [TestCase("e = 0", 7, true)]
        [TestCase("", 42, true)]
        [TestCase("@integer 0, 1", 42, true)]
        public void ConditionsMatchLikeCldr(string condition, int count, bool expected)
        {
            Assert.That(PluralRule.Parse(condition).Matches(count), Is.EqualTo(expected));
        }

        [Test]
        public void ARangeOnNDoesNotMatchAFraction()
        {
            Assert.That(PluralRule.Parse("n = 2..4").Matches(2.5), Is.False);
            Assert.That(PluralRule.Parse("n % 10 = 1").Matches(21.5), Is.False);
            Assert.That(PluralRule.Parse("i % 10 = 1").Matches(21.5), Is.True);
        }

        [TestCase("n")]
        [TestCase("n =")]
        [TestCase("n = ")]
        [TestCase("x = 1")]
        [TestCase("nn = 1")]
        [TestCase("n % 0 = 1")]
        [TestCase("n % = 1")]
        [TestCase("n = 3..1")]
        [TestCase("n = 1 and")]
        [TestCase("n = 1 or")]
        [TestCase("n == 1")]
        [TestCase("n = 1,")]
        [TestCase("n = 1 n = 2")]
        [TestCase("n is 1")]
        [TestCase("N = 1")]
        [TestCase("n = 1;")]
        [TestCase("n = 99999999999999999999")]
        public void BrokenConditionsAreRejected(string condition)
        {
            Assert.That(PluralRule.TryParse(condition, out var rule, out var error), Is.False);
            Assert.That(rule, Is.Null);
            Assert.That(error, Is.Not.Empty);
            Assert.Throws<FormatException>(() => PluralRule.Parse(condition));
        }

        [Test]
        public void ConditionsKeepTheirTextWithoutTheSamples()
        {
            Assert.That(PluralRule.Parse(" i = 1 and v = 0 @integer 1").Source, Is.EqualTo("i = 1 and v = 0"));
            Assert.That(PluralRule.Parse("").Source, Is.Empty);
        }

        [Test]
        public void CategoryNamesAreTheCldrNames()
        {
            Assert.That(PluralRules.NameOf(PluralCategory.Zero), Is.EqualTo("zero"));
            Assert.That(PluralRules.NameOf(PluralCategory.Few), Is.EqualTo("few"));
            Assert.That(PluralRules.NameOf(PluralCategory.Other), Is.EqualTo("other"));
            Assert.That(PluralRules.TryParseCategory("many", out var many), Is.True);
            Assert.That(many, Is.EqualTo(PluralCategory.Many));
            Assert.That(PluralRules.TryParseCategory("Many", out _), Is.False);
            Assert.That(PluralRules.TryParseCategory(null, out _), Is.False);
            Assert.That(PluralRules.KeyOf("enemy.left", PluralCategory.Few), Is.EqualTo("enemy.left.few"));
            Assert.Throws<ArgumentOutOfRangeException>(() => PluralRules.NameOf((PluralCategory)99));
        }

        [Test]
        public void ParseRejectsUnknownCategoriesAndIgnoresOther()
        {
            var rules = PluralRules.Parse(new Dictionary<string, string> { ["one"] = "n = 1", ["other"] = "n = 5" });

            Assert.That(rules.Categories, Is.EqualTo(_englishCategories));
            Assert.That(rules.Select(5), Is.EqualTo(PluralCategory.Other));
            Assert.Throws<FormatException>(() => PluralRules.Parse(new Dictionary<string, string> { ["single"] = "n = 1" }));
            Assert.Throws<FormatException>(() => PluralRules.Parse(new Dictionary<string, string> { ["one"] = "n =" }));
            Assert.Throws<ArgumentNullException>(() => PluralRules.Parse(null));
            Assert.Throws<ArgumentNullException>(() => PluralRule.TryParse(null, out _, out _));
        }

        [Test]
        public void RulesAreTriedInCldrOrder()
        {
            var rules = new PluralRules(new Dictionary<PluralCategory, PluralRule>
            {
                [PluralCategory.Many] = PluralRule.Parse("n = 0..10"),
                [PluralCategory.Zero] = PluralRule.Parse("n = 0"),
            });

            Assert.That(rules.Select(0), Is.EqualTo(PluralCategory.Zero));
            Assert.That(rules.Select(3), Is.EqualTo(PluralCategory.Many));
            Assert.That(rules.Select(11), Is.EqualTo(PluralCategory.Other));
        }

        [Test]
        public void TheBuiltInListHasEnglishOneAndJapaneseOtherOnly()
        {
            var builtIn = GameLanguageList.BuiltIn;

            Assert.That(builtIn.RulesOf(GameLanguage.English).PluralOf(1), Is.EqualTo(PluralCategory.One));
            Assert.That(builtIn.RulesOf(GameLanguage.English).PluralOf(2), Is.EqualTo(PluralCategory.Other));
            Assert.That(builtIn.RulesOf(GameLanguage.Japanese).PluralOf(1), Is.EqualTo(PluralCategory.Other));
            Assert.That(builtIn.RulesOf(new GameLanguage("fr")), Is.SameAs(LanguageRules.Invariant));
        }
    }
}
