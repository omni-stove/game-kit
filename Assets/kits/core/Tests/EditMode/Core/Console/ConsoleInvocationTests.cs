using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class ConsoleInvocationTests
    {
        private static readonly string[] _arguments = { "12", "1.5", "on", "0", "x", "NaN", "1,5" };

        [Test]
        public void ReadsArgumentsAsTextNumbersAndSwitches()
        {
            var call = Make();

            Assert.That(call.Count, Is.EqualTo(7));
            Assert.That(call.Target, Is.EqualTo("player"));
            Assert.That(call.Text(4), Is.EqualTo("x"));
            Assert.That(call.Text(7, "none"), Is.EqualTo("none"));
            Assert.That(call.Text(-1), Is.Null);

            Assert.That(call.TryInt(0, out var count), Is.True);
            Assert.That(count, Is.EqualTo(12));
            Assert.That(call.TryInt(1, out _), Is.False);

            Assert.That(call.TryFloat(1, out var scale), Is.True);
            Assert.That(scale, Is.EqualTo(1.5f));
            Assert.That(call.TryFloat(5, out _), Is.False);
            Assert.That(call.TryFloat(6, out _), Is.False);
            Assert.That(call.TryFloat(9, out _), Is.False);

            Assert.That(call.TryBool(2, out var on), Is.True);
            Assert.That(on, Is.True);
            Assert.That(call.TryBool(3, out var off), Is.True);
            Assert.That(off, Is.False);
            Assert.That(call.TryBool(4, out _), Is.False);
            Assert.That(call.TryBool(9, out _), Is.False);
        }

        [Test]
        public void ResultsKeepTheirKeyAndValues()
        {
            var ok = ConsoleResult.Ok("console.money", "500", null);
            var fail = ConsoleResult.Fail();

            Assert.That(ok.Succeeded, Is.True);
            Assert.That(ok.MessageKey, Is.EqualTo("console.money"));
            Assert.That(ok.Arguments[0], Is.EqualTo("500"));
            Assert.That(ok.Arguments[1], Is.Empty);
            Assert.That(fail.Succeeded, Is.False);
            Assert.That(fail.MessageKey, Is.Empty);
            Assert.That(fail.Arguments, Is.Empty);
        }

        [Test]
        public void NeedsACommandAndALine()
        {
            var command = new ConsoleCommandDefinition("tgm");
            var line = new ConsoleCommandLine("tgm");

            Assert.Throws<ArgumentNullException>(() => new ConsoleInvocation(null, line));
            Assert.Throws<ArgumentNullException>(() => new ConsoleInvocation(command, null));
        }

        private static ConsoleInvocation Make()
        {
            return new ConsoleInvocation(new ConsoleCommandDefinition("set"), new ConsoleCommandLine("set", _arguments, "player"));
        }
    }
}
