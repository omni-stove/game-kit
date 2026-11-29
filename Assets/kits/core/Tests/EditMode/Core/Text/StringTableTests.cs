using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed class StringTableTests
    {
        private const string _russianEnemies =
            "{'enemy.left.one':'Остался {0} враг','enemy.left.few':'Осталось {0} врага','enemy.left.many':'Осталось {0} врагов','enemy.left.other':'Осталось {0:n} врага'}";

        private static readonly string[] _missingFewWarning = { "missing plural key 'enemy.left.few'; using 'enemy.left.other'" };
        private static readonly string[] _missingOtherWarning = { "missing key 'enemy.left.other'; showing the key itself" };
        private static readonly int[] _formattedPlaceholders = { 1, 2 };
        private static readonly string[] _expectedKeys = { "settings.title", "settings.back" };
        private static readonly int[] _expectedPlaceholders = { 0, 2 };

        private List<string> _warnings;

        [SetUp]
        public void SetUp()
        {
            _warnings = new List<string>();
        }

        [Test]
        public void GetReturnsTheTextOfTheKey()
        {
            var table = Parse("{'settings.title':'設定','settings.back':'戻る'}");

            Assert.That(table.Get("settings.title"), Is.EqualTo("設定"));
            Assert.That(table.Get("settings.back"), Is.EqualTo("戻る"));
            Assert.That(table.Count, Is.EqualTo(2));
            Assert.That(table.Keys, Is.EquivalentTo(_expectedKeys));
            Assert.That(_warnings, Is.Empty);
        }

        [Test]
        public void KeysAreCaseSensitive()
        {
            var table = Parse("{'Title':'設定'}");

            Assert.That(table.Contains("Title"), Is.True);
            Assert.That(table.Contains("title"), Is.False);
            Assert.That(table.Get("title"), Is.EqualTo("title"));
        }

        [Test]
        public void AMissingKeyReturnsTheKeyItselfAndWarnsOnce()
        {
            var table = Parse("{'settings.title':'設定'}");

            Assert.That(table.Get("settings.missing"), Is.EqualTo("settings.missing"));
            Assert.That(table.Get("settings.missing"), Is.EqualTo("settings.missing"));
            Assert.That(table.Format("settings.missing", 1), Is.EqualTo("settings.missing"));

            Assert.That(_warnings, Has.Count.EqualTo(1), "every frame may ask for the same key");
            Assert.That(_warnings[0], Does.Contain("'settings.missing'"));

            table.Get("settings.other");
            Assert.That(_warnings, Has.Count.EqualTo(2), "each missing key is reported");
        }

        [Test]
        public void ContainsDoesNotWarn()
        {
            var table = Parse("{'a':'A'}");

            Assert.That(table.Contains("a"), Is.True);
            Assert.That(table.Contains("b"), Is.False);
            Assert.That(_warnings, Is.Empty);
        }

        [Test]
        public void WithoutAWarningSinkAMissingKeyStillReturnsTheKey()
        {
            Assert.That(StringTable.TryParse("{}", null, out var table, out _), Is.True);

            Assert.That(table.Get("x"), Is.EqualTo("x"));
        }

        [Test]
        public void FormatInsertsTheValuesByNumber()
        {
            var table = Parse("{'prompt':'「{0}」({1}) に割り当てる入力をしてください。{2} でやめます。','swap':'{1} and {0} and {0}'}");

            Assert.That(table.Format("prompt", "撃つ", "ゲームパッド", "Start"), Is.EqualTo("「撃つ」(ゲームパッド) に割り当てる入力をしてください。Start でやめます。"));
            Assert.That(table.Format("swap", "a", "b"), Is.EqualTo("b and a and a"));
            Assert.That(_warnings, Is.Empty);
        }

        [Test]
        public void FormatWritesNumbersTheSameWayInEveryCulture()
        {
            var table = Parse("{'value':'{0} / {1}'}");

            Assert.That(table.Format("value", 1.5, 12345), Is.EqualTo("1.5 / 12345"));
        }

        [Test]
        public void FormatWritesNullAsNothing()
        {
            var table = Parse("{'value':'[{0}]'}");

            Assert.That(table.Format("value", new object[] { null }), Is.EqualTo("[]"));
        }

        [Test]
        public void DoubledBracesAreLiteralBraces()
        {
            var table = Parse("{'value':'{{0}} is {0}, }} {{'}");

            Assert.That(table.Format("value", "x"), Is.EqualTo("{0} is x, } {"));
            Assert.That(_warnings, Is.Empty);
        }

        // 訳の誤りで画面が止まらないよう、差し込めない所はそのまま残す
        [TestCase("{")]
        [TestCase("}")]
        [TestCase("{a}")]
        [TestCase("{-1}")]
        [TestCase("{ 0}")]
        [TestCase("{0")]
        [TestCase("{1234567}")]
        public void TextThatIsNotAPlaceholderIsLeftAsIs(string text)
        {
            var table = new StringTable(new Dictionary<string, string> { ["value"] = text }, _warnings.Add);

            Assert.That(table.Format("value", "x"), Is.EqualTo(text));
            Assert.That(_warnings, Is.Empty);
        }

        [Test]
        public void APlaceholderWithoutAValueIsLeftAsIsAndWarnedOnce()
        {
            var table = Parse("{'value':'{0} hit {1} with {2}'}");

            Assert.That(table.Format("value", "A", "B"), Is.EqualTo("A hit B with {2}"));
            Assert.That(table.Format("value", "A", "B"), Is.EqualTo("A hit B with {2}"));

            Assert.That(_warnings, Has.Count.EqualTo(1));
            Assert.That(_warnings[0], Does.Contain("'value'").And.Contain("{2}"));
        }

        [Test]
        public void GetDoesNotSubstitute()
        {
            var table = Parse("{'value':'{0}%'}");

            Assert.That(table.Get("value"), Is.EqualTo("{0}%"));
        }

        [Test]
        public void PlaceholdersOfListsEachNumberOnceInOrder()
        {
            Assert.That(StringTable.PlaceholdersOf("{2} {0} {2} {{1}} {x}"), Is.EqualTo(_expectedPlaceholders));
            Assert.That(StringTable.PlaceholdersOf("none"), Is.Empty);
        }

        [Test]
        public void TheTableDoesNotChangeWhenTheSourceChanges()
        {
            var source = new Dictionary<string, string> { ["a"] = "A" };
            var table = new StringTable(source);

            source["a"] = "changed";
            source["b"] = "B";

            Assert.That(table.Get("a"), Is.EqualTo("A"));
            Assert.That(table.Contains("b"), Is.False);
        }

        [Test]
        public void ReadsAByteOrderMarkAndWhitespace()
        {
            Assert.That(StringTable.TryParse("﻿\n{ \"a\" : \"A\" ,\r\n\t\"b\":\"\\u3042\\n\" }\n", null, out var table, out var error), Is.True, error);

            Assert.That(table.Get("a"), Is.EqualTo("A"));
            Assert.That(table.Get("b"), Is.EqualTo("あ\n"));
        }

        // 値がすべて文字列の、入れ子の無いオブジェクトでなければ読まない
        [TestCase("")]
        [TestCase("[]")]
        [TestCase("{'a':'A',}")]
        [TestCase("{'a':'A','a':'B'}")]
        [TestCase("{'a':1}")]
        [TestCase("{'a':null}")]
        [TestCase("{'a':{'b':'B'}}")]
        [TestCase("{'':'empty'}")]
        public void RejectsBrokenTables(string text)
        {
            Assert.That(StringTable.TryParse(Json(text), _warnings.Add, out var table, out var error), Is.False);

            Assert.That(table, Is.Null);
            Assert.That(error, Is.Not.Empty);
        }

        [Test]
        public void MergeLetsTheLaterTableWin()
        {
            var first = Parse("{'a':'A1','b':'B1'}");
            var second = Parse("{'b':'B2','c':'C2'}");

            var merged = StringTable.Merge(new[] { first, second }, _warnings.Add);

            Assert.That(merged.Get("a"), Is.EqualTo("A1"));
            Assert.That(merged.Get("b"), Is.EqualTo("B2"));
            Assert.That(merged.Get("c"), Is.EqualTo("C2"));
            Assert.That(merged.Count, Is.EqualTo(3));
            Assert.That(first.Get("b"), Is.EqualTo("B1"), "merging leaves the layers as they were");
            Assert.That(second.Contains("a"), Is.False);
        }

        [Test]
        public void MergeOfNothingIsEmptyAndWarnsThroughTheGivenSink()
        {
            var merged = StringTable.Merge(Array.Empty<StringTable>(), _warnings.Add);

            Assert.That(merged.Count, Is.Zero);
            Assert.That(merged.Get("x"), Is.EqualTo("x"));
            Assert.That(_warnings, Has.Count.EqualTo(1));
        }

        [Test]
        public void ResolveFillsNestedTextsFromTheSameTable()
        {
            var table = Parse("{'hud.wins':'{0} の勝ち','hud.team.alpha':'アルファ'}");

            Assert.That(table.Resolve(new LocalizedText("hud.wins", new LocalizedText("hud.team.alpha"))), Is.EqualTo("アルファ の勝ち"));
            Assert.That(table.Resolve(new LocalizedText("hud.wins", 3)), Is.EqualTo("3 の勝ち"));
            Assert.That(_warnings, Is.Empty);
        }

        [Test]
        public void ResolveShowsLiteralsAsIsAndTheDefaultAsNothing()
        {
            var table = Parse("{'hud.reloading':'リロード中'}");

            Assert.That(table.Resolve(new LocalizedText("hud.reloading")), Is.EqualTo("リロード中"));
            Assert.That(table.Resolve(LocalizedText.Literal("as is {0}")), Is.EqualTo("as is {0}"));
            Assert.That(table.Resolve(default), Is.Empty);
            Assert.That(_warnings, Is.Empty);
        }

        [Test]
        public void ResolveOfAMissingKeyShowsTheKeyAndWarnsOnce()
        {
            var table = Parse("{}");

            Assert.That(table.Resolve(new LocalizedText("hud.respawn", 3)), Is.EqualTo("hud.respawn"));
            Assert.That(table.Resolve(new LocalizedText("hud.respawn", 4)), Is.EqualTo("hud.respawn"));
            Assert.That(_warnings, Has.Count.EqualTo(1));
        }

        [Test]
        public void TheTableAnswersThroughTheTextSource()
        {
            AssertTextSource(Parse("{'hud.respawn':'{0} 秒後に復活','hud.reloading':'リロード中'}"));
        }

        // StringTable ではなく ITextSource の口を通して答えることを確かめるので、CA1859 の指す具象型にはしない。
#pragma warning disable CA1859
        private static void AssertTextSource(ITextSource source)
#pragma warning restore CA1859
        {
            Assert.That(source.Contains("hud.reloading"), Is.True);
            Assert.That(source.Contains("hud.missing"), Is.False);
            Assert.That(source.Get("hud.reloading"), Is.EqualTo("リロード中"));
            Assert.That(source.Format("hud.respawn", 3), Is.EqualTo("3 秒後に復活"));
            Assert.That(source.Resolve(new LocalizedText("hud.respawn", 5)), Is.EqualTo("5 秒後に復活"));
        }

        [Test]
        public void RejectsNullArguments()
        {
            var table = Parse("{'a':'A'}");

            Assert.Throws<ArgumentNullException>(() => StringTable.Merge(null));
            Assert.Throws<ArgumentNullException>(() => StringTable.Merge(new[] { table, null }));

            Assert.Throws<ArgumentNullException>(() => StringTable.TryParse(null, null, out _, out _));
            Assert.Throws<ArgumentNullException>(() => new StringTable(null));
            Assert.Throws<ArgumentNullException>(() => new StringTable(new[] { new KeyValuePair<string, string>("a", null) }));
            Assert.Throws<ArgumentNullException>(() => table.Get(null));
            Assert.Throws<ArgumentNullException>(() => table.Contains(null));
            Assert.Throws<ArgumentNullException>(() => table.Format("a", null));
            Assert.Throws<ArgumentNullException>(() => StringTable.PlaceholdersOf(null));
        }

        [TestCase(0, "0 enemies left")]
        [TestCase(1, "1 enemy left")]
        [TestCase(2, "2 enemies left")]
        [TestCase(1000, "1,000 enemies left")]
        public void EnglishPluralPicksOneOrOther(int count, string expected)
        {
            var table = Plural("en", "{'enemy.left.one':'{0} enemy left','enemy.left.other':'{0:n} enemies left'}");

            Assert.That(table.FormatPlural("enemy.left", count, count), Is.EqualTo(expected));
            Assert.That(_warnings, Is.Empty);
        }

        [TestCase(1, "Остался 1 враг")]
        [TestCase(2, "Осталось 2 врага")]
        [TestCase(4, "Осталось 4 врага")]
        [TestCase(5, "Осталось 5 врагов")]
        [TestCase(11, "Осталось 11 врагов")]
        [TestCase(21, "Остался 21 враг")]
        [TestCase(22, "Осталось 22 врага")]
        [TestCase(111, "Осталось 111 врагов")]
        [TestCase(0, "Осталось 0 врагов")]
        public void RussianPluralPicksOneFewOrMany(int count, string expected)
        {
            var table = Plural("ru", _russianEnemies);

            Assert.That(table.FormatPlural("enemy.left", count, count), Is.EqualTo(expected));
            Assert.That(_warnings, Is.Empty);
        }

        [Test]
        public void RussianFractionsUseOtherAndTheRussianDecimalSeparator()
        {
            var table = Plural("ru", _russianEnemies);

            Assert.That(table.FormatPlural("enemy.left", 1.5f, 1.5f), Is.EqualTo("Осталось 1,5 врага"));
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(21)]
        public void JapaneseAlwaysUsesOther(int count)
        {
            var table = Plural("ja", "{'enemy.left.other':'残り {0} 体'}");

            Assert.That(table.FormatPlural("enemy.left", count, count), Is.EqualTo("残り " + count + " 体"));
            Assert.That(_warnings, Is.Empty);
        }

        [Test]
        public void AMissingFormFallsBackToOtherAndWarnsOnce()
        {
            var table = Plural("ru", "{'enemy.left.one':'{0} one','enemy.left.other':'{0} other'}");

            Assert.That(table.FormatPlural("enemy.left", 3, 3), Is.EqualTo("3 other"));
            Assert.That(table.FormatPlural("enemy.left", 4, 4), Is.EqualTo("4 other"));
            Assert.That(table.FormatPlural("enemy.left", 21, 21), Is.EqualTo("21 one"));
            Assert.That(_warnings, Is.EqualTo(_missingFewWarning));
        }

        [Test]
        public void WithoutOtherThePluralKeyItselfIsShown()
        {
            var table = Plural("en", "{'enemy.left.one':'{0} enemy left'}");

            Assert.That(table.FormatPlural("enemy.left", 2, 2), Is.EqualTo("enemy.left.other"));
            Assert.That(_warnings, Is.EqualTo(_missingOtherWarning));
        }

        [Test]
        public void ResolveChoosesThePluralFormAndResolvesNestedTexts()
        {
            var table = Plural("ru", "{'kills.one':'{1}: {0} убийство','kills.few':'{1}: {0} убийства','kills.many':'{1}: {0} убийств','kills.other':'{1}: {0}','team.alpha':'Альфа'}");

            Assert.That(table.Resolve(LocalizedText.Plural("kills", 3, 3, new LocalizedText("team.alpha"))), Is.EqualTo("Альфа: 3 убийства"));
            Assert.That(table.Resolve(LocalizedText.Plural("kills", 25, 25, new LocalizedText("team.alpha"))), Is.EqualTo("Альфа: 25 убийств"));
            Assert.That(_warnings, Is.Empty);
        }

        [Test]
        public void NumbersAndDatesAreWrittenInTheLanguageFormat()
        {
            var date = new DateTime(2026, 11, 29, 14, 5, 0, DateTimeKind.Unspecified);
            var russian = Plural("ru", "{'score':'{0:n} очков, {1:n2} сек, {2:d} {2:t}'}");
            var english = Plural("en", "{'score':'{0:n} points, {1:n2} s, {2:d} {2:t}'}");
            var japanese = Plural("ja", "{'score':'{0:n} 点 {1:n2} 秒 {2:D} {2:t}'}");

            Assert.That(russian.Format("score", 12500, 3.5f, date), Is.EqualTo("12 500 очков, 3,50 сек, 29.11.2026 14:05"));
            Assert.That(english.Format("score", 12500, 3.5f, date), Is.EqualTo("12,500 points, 3.50 s, 11/29/2026 2:05 PM"));
            Assert.That(japanese.Format("score", 12500, 3.5f, date), Is.EqualTo("12,500 点 3.50 秒 2026年11月29日 14:05"));
        }

        [Test]
        public void PlainPlaceholdersStayInvariantWhateverTheLanguage()
        {
            var russian = Plural("ru", "{'plain':'{0} {1}'}");

            Assert.That(russian.Format("plain", 12500, 3.5f), Is.EqualTo("12500 3.5"));
            Assert.That(new StringTable(new Dictionary<string, string> { ["plain"] = "{0:n}" }).Format("plain", 12500), Is.EqualTo("12,500"));
        }

        [Test]
        public void UnknownFormatsAreLeftAsTextLikeBefore()
        {
            var table = Plural("ru", "{'odd':'{0:x} {0:N} {0:n10} {0:} {0'}");

            Assert.That(table.Format("odd", 5), Is.EqualTo("{0:x} {0:N} {0:n10} {0:} {0"));
            Assert.That(StringTable.PlaceholdersOf("{0:x} {1:n} {2:d}"), Is.EqualTo(_formattedPlaceholders));
        }

        [Test]
        public void AFormatOnAValueOfTheWrongTypeWritesThePlainValue()
        {
            var table = Plural("ru", "{'mixed':'{0:n} {1:d}'}");

            Assert.That(table.Format("mixed", "abc", 3), Is.EqualTo("abc 3"));
        }

        [Test]
        public void AFormattedPlaceholderWithoutAValueIsKeptAndWarns()
        {
            var table = Plural("en", "{'a':'{0:n} {1:n}'}");

            Assert.That(table.Format("a", 1000), Is.EqualTo("1,000 {1:n}"));
            Assert.That(_warnings, Has.Count.EqualTo(1));
        }

        [Test]
        public void MergeKeepsTheRulesItIsGiven()
        {
            var rules = LanguageRulesFixture.Rules("ru");
            var merged = StringTable.Merge(new[] { Parse("{'a':'1'}") }, null, rules);

            Assert.That(merged.Rules, Is.SameAs(rules));
            Assert.That(StringTable.Merge(new[] { Parse("{'a':'1'}") }).Rules, Is.SameAs(LanguageRules.Invariant));
            Assert.That(Parse("{'a':'1'}").Rules, Is.SameAs(LanguageRules.Invariant));
            Assert.That(merged.PluralOf(3), Is.EqualTo(PluralCategory.Few));
        }

        [Test]
        public void FormatPluralRejectsNullArguments()
        {
            var table = Parse("{'a':'A'}");

            Assert.Throws<ArgumentNullException>(() => table.FormatPlural(null, 1));
            Assert.Throws<ArgumentNullException>(() => table.FormatPlural("a", 1, null));
        }

        private StringTable Plural(string code, string text)
        {
            return StringTable.Merge(new[] { Parse(text) }, _warnings.Add, LanguageRulesFixture.Rules(code));
        }

        private StringTable Parse(string text)
        {
            Assert.That(StringTable.TryParse(Json(text), _warnings.Add, out var table, out var error), Is.True, error);
            return table;
        }

        // 読みやすさのため ' で書いた JSON を " に直す。
        private static string Json(string text)
        {
            return text.Replace('\'', '"');
        }
    }
}
