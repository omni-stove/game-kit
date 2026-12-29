using System;
using System.Linq;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class RubyTextTests
    {
        // 期待値の spans は「開始:長さ:ルビ」を空白でつなぐ。
        [TestCase("古い｜書庫《しょこ》だ", "古い書庫だ", "2:2:しょこ")]
        [TestCase("｜伝説の剣《エクスカリバー》を抜く", "伝説の剣を抜く", "0:4:エクスカリバー")]
        [TestCase("｜漢《かん》｜字《じ》", "漢字", "0:1:かん 1:1:じ")]
        [TestCase("今日は|本気《マジ》だ", "今日は本気だ", "3:2:マジ")]
        [TestCase("a｜b｜書庫《しょこ》", "a｜b書庫", "3:2:しょこ")]
        [TestCase("｜\U00020BB7野《よしの》", "\U00020BB7野", "0:3:よしの")]
        public void ParsingTakesTheReadingsOutOfTheBody(string text, string body, string spans)
        {
            var ruby = RubyText.Parse(text);

            Assert.That(ruby.Body, Is.EqualTo(body));
            Assert.That(SpansOf(ruby), Is.EqualTo(spans));
            Assert.That(ruby.HasRuby, Is.True);
        }

        [TestCase("", "")]
        [TestCase("普通の文", "普通の文")]
        [TestCase("書庫《しょこ》", "書庫《しょこ》")]
        [TestCase("《聖剣》を抜く", "《聖剣》を抜く")]
        [TestCase("｜書庫《しょこ", "｜書庫《しょこ")]
        [TestCase("｜書庫《》", "｜書庫《》")]
        [TestCase("｜書庫《しょ\nこ》", "｜書庫《しょ\nこ》")]
        [TestCase("｜書\n庫《しょこ》", "｜書\n庫《しょこ》")]
        [TestCase("a｜b", "a｜b")]
        [TestCase("a|b", "a|b")]
        [TestCase("｜《しょこ》", "｜《しょこ》")]
        public void MarksThatAreNotRubyStayInTheBody(string text, string body)
        {
            var ruby = RubyText.Parse(text);

            Assert.That(ruby.Body, Is.EqualTo(body));
            Assert.That(ruby.Spans.Count, Is.Zero);
            Assert.That(ruby.HasRuby, Is.False);
        }

        [TestCase("｜月村《つきむら》先生", "月村先生")]
        [TestCase("Owner", "Owner")]
        [TestCase(null, "")]
        public void TheBodyOfATextHasNoRuby(string text, string body)
        {
            Assert.That(RubyText.BodyOf(text), Is.EqualTo(body));
        }

        [Test]
        public void PlainTextIsNotParsed()
        {
            Assert.That(RubyText.Plain("｜書庫《しょこ》").Body, Is.EqualTo("｜書庫《しょこ》"));
            Assert.That(RubyText.Plain(null).Body, Is.Empty);
            Assert.That(RubyText.Parse(null).Body, Is.Empty);
        }

        [TestCase(0, "", "")]
        [TestCase(3, "古い書", "")]
        [TestCase(4, "古い書庫", "2:2:しょこ")]
        [TestCase(5, "古い書庫だ", "2:2:しょこ")]
        public void APrefixShowsAReadingOnlyWithItsWholeBase(int length, string body, string spans)
        {
            var prefix = RubyText.Parse("古い｜書庫《しょこ》だ").Prefix(length);

            Assert.That(prefix.Body, Is.EqualTo(body));
            Assert.That(SpansOf(prefix), Is.EqualTo(spans));
            Assert.That(prefix.HasRuby, Is.True, "the line height must not change while typing");
        }

        [Test]
        public void APrefixOutsideTheBodyIsRefused()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => RubyText.Parse("あ").Prefix(2));
            Assert.Throws<ArgumentOutOfRangeException>(() => RubyText.Parse("あ").Prefix(-1));
        }

        // 1 文字の幅を 1 とする。
        [TestCase("あいうえお", 3, "あいう/えお")]
        [TestCase("あい｜書庫《しょこ》だ", 3, "あい/書庫だ")]
        [TestCase("あいう。え", 3, "あい/う。え")]
        [TestCase("go to bed", 6, "go to /bed")]
        [TestCase("あ\n\nいう", 3, "あ//いう")]
        [TestCase("abcdef", 4, "abcd/ef")]
        [TestCase("あい", 0, "あ/い")]
        [TestCase("", 3, "")]
        public void WrappingKeepsBasesWordsAndPunctuationTogether(string text, int width, string lines)
        {
            var wrapped = RubyText.Parse(text).Wrap(width, s => s.Length);

            Assert.That(string.Join("/", wrapped.Select(l => l.Body)), Is.EqualTo(lines));
        }

        [Test]
        public void WrappedLinesCountTheirRubyFromTheirOwnStart()
        {
            var lines = RubyText.Parse("あい｜書庫《しょこ》だ").Wrap(3f, s => s.Length);

            Assert.That(SpansOf(lines[0]), Is.Empty);
            Assert.That(SpansOf(lines[1]), Is.EqualTo("0:2:しょこ"));
        }

        [Test]
        public void ABaseLongerThanALineKeepsItsReadingOnTheFirstLine()
        {
            var lines = RubyText.Parse("｜あいうえ《るび》").Wrap(3f, s => s.Length);

            Assert.That(lines.Select(SpansOf).ToArray(), Is.EqualTo(new[] { "0:3:るび", string.Empty }));
        }

        private static string SpansOf(RubyText text)
        {
            return string.Join(" ", text.Spans.Select(s => s.Start + ":" + s.Length + ":" + s.Reading));
        }
    }
}
