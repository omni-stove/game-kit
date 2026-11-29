using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed class LanguageRulesTests
    {
        private const string _nbsp = " ";

        private static readonly DateTime _afternoon = new DateTime(2026, 11, 29, 14, 5, 9, DateTimeKind.Unspecified);

        [TestCase("en", 1234567, "1,234,567")]
        [TestCase("ja", 1234567, "1,234,567")]
        [TestCase("ru", 1234567, "1" + _nbsp + "234" + _nbsp + "567")]
        [TestCase("en", -1500, "-1,500")]
        [TestCase("ru", -1500, "-1" + _nbsp + "500")]
        [TestCase("en", 999, "999")]
        [TestCase("ru", 0, "0")]
        public void IntegersAreGroupedByTheLanguage(string code, int value, string expected)
        {
            Assert.That(LanguageRulesFixture.Rules(code).FormatNumber(value), Is.EqualTo(expected));
        }

        [TestCase("en", 1234.5f, "1,234.5")]
        [TestCase("ja", 1234.5f, "1,234.5")]
        [TestCase("ru", 1234.5f, "1" + _nbsp + "234,5")]
        [TestCase("en", 2f, "2")]
        [TestCase("en", 1.25f, "1.25")]
        [TestCase("en", 1.23456f, "1.235")]
        [TestCase("ru", 1.23456f, "1,235")]
        [TestCase("en", 0.1f, "0.1")]
        [TestCase("en", 2.0005f, "2.001")]
        public void FloatsDropTrailingZerosUpToThreeDecimals(string code, float value, string expected)
        {
            Assert.That(LanguageRulesFixture.Rules(code).FormatNumber(value), Is.EqualTo(expected));
        }

        [TestCase("en", 2.0005f, 3, "2.001")]
        [TestCase("en", 1.1f, 2, "1.10")]
        public void FloatsWithDecimalsRoundFromTheShortestDecimal(string code, float value, int decimals, string expected)
        {
            Assert.That(LanguageRulesFixture.Rules(code).FormatNumber(value, decimals), Is.EqualTo(expected));
        }

        [TestCase("en", 1234.567, 2, "1,234.57")]
        [TestCase("ja", 1234.567, 2, "1,234.57")]
        [TestCase("ru", 1234.567, 2, "1" + _nbsp + "234,57")]
        [TestCase("en", 5d, 2, "5.00")]
        [TestCase("ru", 5d, 1, "5,0")]
        [TestCase("en", 1234.567, 0, "1,235")]
        public void FixedDecimalsAreKept(string code, double value, int decimals, string expected)
        {
            Assert.That(LanguageRulesFixture.Rules(code).FormatNumber(value, decimals), Is.EqualTo(expected));
        }

        [Test]
        public void DecimalsOutsideZeroToNineAreRejected()
        {
            var rules = LanguageRulesFixture.Rules("en");

            Assert.Throws<ArgumentOutOfRangeException>(() => rules.FormatNumber(1d, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => rules.FormatNumber(1d, 10));
        }

        [TestCase("en", "d", "11/29/2026")]
        [TestCase("en", "D", "November 29, 2026")]
        [TestCase("en", "t", "2:05 PM")]
        [TestCase("en", "T", "2:05:09 PM")]
        [TestCase("en", "g", "11/29/2026 2:05 PM")]
        [TestCase("ja", "d", "2026/11/29")]
        [TestCase("ja", "D", "2026年11月29日")]
        [TestCase("ja", "t", "14:05")]
        [TestCase("ja", "T", "14:05:09")]
        [TestCase("ja", "g", "2026/11/29 14:05")]
        [TestCase("ru", "d", "29.11.2026")]
        [TestCase("ru", "t", "14:05")]
        [TestCase("ru", "T", "14:05:09")]
        [TestCase("ru", "g", "29.11.2026 14:05")]
        public void DatesUseThePatternsOfTheLanguage(string code, string spec, string expected)
        {
            Assert.That(LanguageRulesFixture.Rules(code).FormatDate(_afternoon, spec), Is.EqualTo(expected));
        }

        [Test]
        public void AnUnknownDateFormatIsRejected()
        {
            Assert.Throws<ArgumentException>(() => LanguageRulesFixture.Rules("en").FormatDate(_afternoon, "x"));
        }

        [Test]
        public void TryFormatPicksTheFormatByTheValueType()
        {
            var rules = LanguageRulesFixture.Rules("ru");

            Assert.That(rules.TryFormat(1234, "n", out var integer), Is.True);
            Assert.That(integer, Is.EqualTo("1" + _nbsp + "234"));
            Assert.That(rules.TryFormat(1234L, "n2", out var fixedLong), Is.True);
            Assert.That(fixedLong, Is.EqualTo("1" + _nbsp + "234,00"));
            Assert.That(rules.TryFormat(0.5m, "n", out var money), Is.True);
            Assert.That(money, Is.EqualTo("0,5"));
            Assert.That(rules.TryFormat(new DateTimeOffset(_afternoon, TimeSpan.FromHours(3)), "d", out var offset), Is.True);
            Assert.That(offset, Is.EqualTo("29.11.2026"));

            Assert.That(rules.TryFormat("1234", "n", out _), Is.False, "text is not a number");
            Assert.That(rules.TryFormat(1234, "d", out _), Is.False, "a number is not a date");
            Assert.That(rules.TryFormat(_afternoon, "n", out _), Is.False, "a date is not a number");
            Assert.That(rules.TryFormat(1234, "x", out _), Is.False, "x is not a format");
        }

        [TestCase("n", true)]
        [TestCase("n0", true)]
        [TestCase("n9", true)]
        [TestCase("d", true)]
        [TestCase("D", true)]
        [TestCase("t", true)]
        [TestCase("T", true)]
        [TestCase("g", true)]
        [TestCase("N", false)]
        [TestCase("n10", false)]
        [TestCase("nx", false)]
        [TestCase("G", false)]
        [TestCase("", false)]
        [TestCase(null, false)]
        public void OnlyTheListedFormatsAreKnown(string spec, bool expected)
        {
            Assert.That(LanguageRules.IsKnownSpec(spec), Is.EqualTo(expected));
        }

        [Test]
        public void TheInvariantRulesUseNoRegion()
        {
            var rules = LanguageRules.Invariant;

            Assert.That(rules.CultureName, Is.Empty);
            Assert.That(rules.Plural, Is.SameAs(PluralRules.OtherOnly));
            Assert.That(rules.FormatNumber(1234567), Is.EqualTo("1,234,567"));
            Assert.That(rules.FormatNumber(1234.5, 1), Is.EqualTo("1,234.5"));
            Assert.That(rules.PluralOf(1), Is.EqualTo(PluralCategory.Other));
        }

        [Test]
        public void BadSeparatorsPatternsAndCulturesAreRejected()
        {
            Assert.Throws<ArgumentException>(() => _ = new LanguageRules(decimalSeparator: string.Empty));
            Assert.Throws<ArgumentException>(() => _ = new LanguageRules(shortDatePattern: " "));
            Assert.Throws<ArgumentException>(() => _ = new LanguageRules(longTimePattern: "%"));
            Assert.Throws<ArgumentException>(() => _ = new LanguageRules(culture: "not a culture!"));
            Assert.That(LanguageRules.TryFindCulture(null, out _), Is.False);
            Assert.That(LanguageRules.TryFindCulture(" ", out _), Is.False);
        }

        [Test]
        public void AnEmptyGroupSeparatorWritesNoGroups()
        {
            var rules = new LanguageRules(groupSeparator: string.Empty);

            Assert.That(rules.FormatNumber(1234567), Is.EqualTo("1234567"));
        }
    }
}
