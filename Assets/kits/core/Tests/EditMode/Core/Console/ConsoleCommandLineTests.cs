using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class ConsoleCommandLineTests
    {
        private static readonly string[] _addItem = { "f", "100" };
        private static readonly string[] _quoted = { "hello world", "x" };
        private static readonly string[] _escaped = { "say \"hi\" \\ ok" };
        private static readonly string[] _joined = { "abc d" };
        private static readonly string[] _emptyArgument = { string.Empty };
        private static readonly string[] _one = { "1" };
        private static readonly string[] _twoThree = { "2", "3" };
        private static readonly string[] _add = { "add" };
        private static readonly string[] _fiveHundred = { "500" };
        private static readonly string[] _addFiveHundred = { "add", "500" };

        [Test]
        public void SplitsTheNameAndArgumentsOnWhitespace()
        {
            var commands = Split("  tgm   1 ");

            Assert.That(commands.Length, Is.EqualTo(1));
            Assert.That(commands[0].Name, Is.EqualTo("tgm"));
            Assert.That(commands[0].Target, Is.Empty);
            Assert.That(commands[0].Arguments, Is.EqualTo(_one));
        }

        [Test]
        public void ADotBeforeTheNameNamesTheTarget()
        {
            var command = Split("player.additem f 100")[0];

            Assert.That(command.Target, Is.EqualTo("player"));
            Assert.That(command.Name, Is.EqualTo("additem"));
            Assert.That(command.Arguments, Is.EqualTo(_addItem));
        }

        [Test]
        public void ADotAtEitherEndIsPartOfTheName()
        {
            Assert.That(Split(".god")[0].Name, Is.EqualTo(".god"));
            Assert.That(Split(".god")[0].Target, Is.Empty);
            Assert.That(Split("god.")[0].Name, Is.EqualTo("god."));
        }

        [Test]
        public void OnlySpacesAfterAQuotedDotArePartOfTheName()
        {
            var command = Split("\"player. \" 1")[0];

            Assert.That(command.Name, Is.EqualTo("player."));
            Assert.That(command.Target, Is.Empty);
        }

        [Test]
        public void QuotesKeepSpacesAndEscapesInsideOneArgument()
        {
            Assert.That(Split("say \"hello world\" x")[0].Arguments, Is.EqualTo(_quoted));
            Assert.That(Split("say \"say \\\"hi\\\" \\\\ ok\"")[0].Arguments, Is.EqualTo(_escaped));
            Assert.That(Split("say ab\"c d\"")[0].Arguments, Is.EqualTo(_joined));
            Assert.That(Split("say \"\"")[0].Arguments, Is.EqualTo(_emptyArgument));
        }

        [Test]
        public void ASemicolonSeparatesCommandsOutsideQuotes()
        {
            var commands = Split("a 1; b 2 3 ;; say \"x;y\"");

            Assert.That(commands.Length, Is.EqualTo(3));
            Assert.That(commands[0].Name, Is.EqualTo("a"));
            Assert.That(commands[0].Arguments, Is.EqualTo(_one));
            Assert.That(commands[1].Name, Is.EqualTo("b"));
            Assert.That(commands[1].Arguments, Is.EqualTo(_twoThree));
            Assert.That(commands[2].Arguments[0], Is.EqualTo("x;y"));
        }

        [Test]
        public void ALineWithNoCommandIsEmpty()
        {
            Assert.That(ConsoleCommandLine.Split(string.Empty, out var none), Is.EqualTo(ConsoleRefusal.Empty));
            Assert.That(none, Is.Empty);
            Assert.That(ConsoleCommandLine.Split("  ;  ; ", out _), Is.EqualTo(ConsoleRefusal.Empty));
        }

        [Test]
        public void AnUnclosedQuoteIsRefused()
        {
            Assert.That(ConsoleCommandLine.Split("say \"oops", out var commands), Is.EqualTo(ConsoleRefusal.UnclosedQuote));
            Assert.That(commands, Is.Empty);
        }

        [Test]
        public void AnEmptyQuotedNameIsKeptSoItCanBeRefusedAsUnknown()
        {
            Assert.That(Split("\"\" 1")[0].Name, Is.EqualTo("\"\""));
        }

        [Test]
        public void ANullLineIsRefused()
        {
            Assert.Throws<ArgumentNullException>(() => ConsoleCommandLine.Split(null, out _));
        }

        [TestCase("god", true)]
        [TestCase("add_item", true)]
        [TestCase("", false)]
        [TestCase("a b", false)]
        [TestCase("a.b", false)]
        [TestCase("a;b", false)]
        [TestCase("a\"b", false)]
        [TestCase("a\\b", false)]
        public void ANameIsOneWord(string name, bool expected)
        {
            Assert.That(ConsoleCommandLine.IsName(name), Is.EqualTo(expected));
        }

        [Test]
        public void MoreArgumentsGoAfterTheOnesItHas()
        {
            var line = new ConsoleCommandLine("money", _add, "player");

            var more = line.WithMoreArguments(_fiveHundred);

            Assert.That(more.Target, Is.EqualTo("player"));
            Assert.That(more.Name, Is.EqualTo("money"));
            Assert.That(more.Arguments, Is.EqualTo(_addFiveHundred));
            Assert.That(line.WithMoreArguments(Array.Empty<string>()), Is.SameAs(line));
        }

        private static ConsoleCommandLine[] Split(string line)
        {
            Assert.That(ConsoleCommandLine.Split(line, out var commands), Is.EqualTo(ConsoleRefusal.None));
            var copy = new ConsoleCommandLine[commands.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                copy[i] = commands[i];
            }

            return copy;
        }
    }
}
