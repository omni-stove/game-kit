using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed class TextKeyCheckTests
    {
        private static readonly string[] _missingKeys = { "hud.ammo", "weapon.rifle" };
        private static readonly string[] _unusedKeys = { "hud.old", "menu.legacy" };
        private static readonly string[] _orderedKeys = { "A", "B", "a", "b" };
        private static readonly string[] _onlyX = { "x" };
        private static readonly string[] _onlyZ = { "z" };
        private static readonly string[] _onlyTitle = { "Title" };
        private static readonly string[] _onlyA = { "a" };
        private static readonly string[] _onlyAmmo = { "hud.ammo" };
        private static readonly string[] _onlyOld = { "hud.old" };
        private static readonly string[] _nullKey = { null };
        private static readonly string[] _onlyTitleKey = { "hud.title" };
        private static readonly string[] _onlyEnemyLeft = { "enemy.left" };
        private static readonly string[] _russianMissingMany = { "enemy.left.many" };
        private static readonly string[] _japaneseUnusedOne = { "enemy.left.one" };
        private static readonly string[] _russianAllForms = { "enemy.left.few", "enemy.left.many", "enemy.left.one", "enemy.left.other" };

        [Test]
        public void ReportsKeysMissingFromTheTableAndKeysTheTableHasButNobodyUses()
        {
            var used = new[] { "weapon.rifle", "hud.reloading", "hud.ammo" };
            var inTable = new[] { "menu.legacy", "hud.reloading", "hud.old" };

            var check = TextKeyCheck.Compare(used, inTable);

            Assert.That(check.Missing, Is.EqualTo(_missingKeys));
            Assert.That(check.Unused, Is.EqualTo(_unusedKeys));
            Assert.That(check.IsClean, Is.False);
        }

        [Test]
        public void TheSameKeysOnBothSidesAreClean()
        {
            var used = new[] { "a", "b" };
            var inTable = new[] { "b", "a" };

            var check = TextKeyCheck.Compare(used, inTable);

            Assert.That(check.Missing, Is.Empty);
            Assert.That(check.Unused, Is.Empty);
            Assert.That(check.IsClean, Is.True);
        }

        [Test]
        public void NothingOnEitherSideIsClean()
        {
            var check = TextKeyCheck.Compare(Array.Empty<string>(), Array.Empty<string>());

            Assert.That(check.IsClean, Is.True);
        }

        [Test]
        public void EachKeyIsReportedOnceEvenWhenUsedOrListedTwice()
        {
            var used = new[] { "x", "x", "y" };
            var inTable = new[] { "y", "z", "z" };

            var check = TextKeyCheck.Compare(used, inTable);

            Assert.That(check.Missing, Is.EqualTo(_onlyX));
            Assert.That(check.Unused, Is.EqualTo(_onlyZ));
        }

        [Test]
        public void KeysAreComparedCaseSensitivelyAndListedInOrdinalOrder()
        {
            var mixed = new[] { "b", "a", "B", "A" };
            var title = new[] { "Title" };
            var lowerTitle = new[] { "title" };

            Assert.That(TextKeyCheck.Compare(mixed, Array.Empty<string>()).Missing, Is.EqualTo(_orderedKeys));
            Assert.That(TextKeyCheck.Compare(title, lowerTitle).Missing, Is.EqualTo(_onlyTitle));
        }

        [Test]
        public void ComparesAgainstTheKeysOfAStringTable()
        {
            var table = new StringTable(new Dictionary<string, string>
            {
                ["hud.reloading"] = "リロード中",
                ["hud.old"] = "古い",
            });
            var used = new[] { "hud.reloading", "hud.ammo" };

            var check = TextKeyCheck.Compare(used, table);

            Assert.That(check.Missing, Is.EqualTo(_onlyAmmo));
            Assert.That(check.Unused, Is.EqualTo(_onlyOld));
        }

        [Test]
        public void TheResultDoesNotChangeWhenTheInputsChange()
        {
            var used = new List<string> { "a" };
            var check = TextKeyCheck.Compare(used, new List<string>());

            used.Add("b");

            Assert.That(check.Missing, Is.EqualTo(_onlyA));
        }

        [Test]
        public void FindsThePluralFormsTheRussianTableLacks()
        {
            var table = StringTable.Merge(
                new[] { Table("enemy.left.one", "enemy.left.few", "enemy.left.other", "hud.title") },
                null,
                LanguageRulesFixture.Rules("ru"));

            var check = TextKeyCheck.Compare(_onlyTitleKey, _onlyEnemyLeft, table);

            Assert.That(check.Missing, Is.Empty);
            Assert.That(check.MissingPlural, Is.EqualTo(_russianMissingMany));
            Assert.That(check.Unused, Is.Empty);
            Assert.That(check.IsClean, Is.False);
        }

        [Test]
        public void EnglishNeedsOnlyOneAndOther()
        {
            var table = StringTable.Merge(
                new[] { Table("enemy.left.one", "enemy.left.other", "hud.title") },
                null,
                LanguageRulesFixture.Rules("en"));

            var check = TextKeyCheck.Compare(_onlyTitleKey, _onlyEnemyLeft, table);

            Assert.That(check.MissingPlural, Is.Empty);
            Assert.That(check.IsClean, Is.True);
        }

        [Test]
        public void AFormTheLanguageNeverUsesIsUnused()
        {
            var table = StringTable.Merge(
                new[] { Table("enemy.left.one", "enemy.left.other") },
                null,
                LanguageRulesFixture.Rules("ja"));

            var check = TextKeyCheck.Compare(Array.Empty<string>(), _onlyEnemyLeft, table);

            Assert.That(check.MissingPlural, Is.Empty);
            Assert.That(check.Unused, Is.EqualTo(_japaneseUnusedOne));
        }

        [Test]
        public void EveryFormIsMissingWhenThePluralKeyIsAbsent()
        {
            var check = TextKeyCheck.Compare(Array.Empty<string>(), _onlyEnemyLeft, Array.Empty<string>(), LanguageRulesFixture.Rules("ru").Plural);

            Assert.That(check.MissingPlural, Is.EqualTo(_russianAllForms));
        }

        [Test]
        public void TheTwoArgumentCompareReportsNoPluralForms()
        {
            Assert.That(TextKeyCheck.Compare(_onlyA, Array.Empty<string>()).MissingPlural, Is.Empty);
        }

        [Test]
        public void ThePluralCompareRejectsNullArguments()
        {
            Assert.Throws<ArgumentNullException>(() => TextKeyCheck.Compare(Array.Empty<string>(), null, Array.Empty<string>(), PluralRules.OtherOnly));
            Assert.Throws<ArgumentNullException>(() => TextKeyCheck.Compare(Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), null));
            Assert.Throws<ArgumentNullException>(() => TextKeyCheck.Compare(Array.Empty<string>(), Array.Empty<string>(), (StringTable)null));
            Assert.Throws<ArgumentException>(() => TextKeyCheck.Compare(Array.Empty<string>(), _nullKey, Array.Empty<string>(), PluralRules.OtherOnly));
        }

        [Test]
        public void RejectsNullArguments()
        {
            Assert.Throws<ArgumentNullException>(() => TextKeyCheck.Compare(null, Array.Empty<string>()));
            Assert.Throws<ArgumentNullException>(() => TextKeyCheck.Compare(Array.Empty<string>(), (IEnumerable<string>)null));
            Assert.Throws<ArgumentNullException>(() => TextKeyCheck.Compare(Array.Empty<string>(), (StringTable)null));
            Assert.Throws<ArgumentException>(() => TextKeyCheck.Compare(_nullKey, Array.Empty<string>()));
            Assert.Throws<ArgumentException>(() => TextKeyCheck.Compare(Array.Empty<string>(), _nullKey));
        }

        private static StringTable Table(params string[] keys)
        {
            var entries = new Dictionary<string, string>();
            foreach (var key in keys)
            {
                entries[key] = key;
            }

            return new StringTable(entries);
        }
    }
}
