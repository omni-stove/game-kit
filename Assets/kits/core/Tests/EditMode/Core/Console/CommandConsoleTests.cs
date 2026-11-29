using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class CommandConsoleTests
    {
        private static readonly string[] _completedT = { "player.tcl", "player.tgm" };
        private static readonly string[] _completedAll = { "player.help", "player.money", "player.say", "player.tcl", "player.tgm" };
        private static readonly string[] _completedR = { "rosebud" };
        private static readonly string[] _moneyArguments = { "add", "1000" };
        private static readonly string[] _moneyMore = { "add", "500" };
        private static readonly string[] _helpEntries = { "help" };
        private static readonly string[] _tgmOnly = { "tgm" };
        private static readonly string[] _unclosedEntries = { "say \"x" };
        private static readonly string[] _aliasRuns = { "tgm", "money add 1000", "money add 500" };
        private static readonly string[] _aliasEntries = { "ROSEBUD", "give 500" };
        private static readonly string[] _completedPlainT = { "tcl", "tgm" };
        private static readonly string[] _completedEverything = { "give", "help", "money", "rosebud", "say", "tcl", "tgm" };

        private List<string> _ran;
        private List<string> _cheats;

        [SetUp]
        public void SetUp()
        {
            _ran = new List<string>();
            _cheats = new List<string>();
        }

        [Test]
        public void RunsTheRegisteredHandlerWithTheTypedArguments()
        {
            var console = Make();
            ConsoleInvocation seen = null;
            console.Register("money", call =>
            {
                seen = call;
                return ConsoleResult.Ok("console.money", call.Text(1));
            });

            var outcomes = console.Submit("player.MONEY add 1000");

            Assert.That(outcomes.Count, Is.EqualTo(1));
            Assert.That(outcomes[0].Refusal, Is.EqualTo(ConsoleRefusal.None));
            Assert.That(outcomes[0].Ran, Is.True);
            Assert.That(outcomes[0].Command.Id, Is.EqualTo("money"));
            Assert.That(outcomes[0].Result.MessageKey, Is.EqualTo("console.money"));
            Assert.That(outcomes[0].Result.Arguments[0], Is.EqualTo("1000"));
            Assert.That(seen.Target, Is.EqualTo("player"));
            Assert.That(seen.Arguments, Is.EqualTo(_moneyArguments));
        }

        [Test]
        public void ANullResultCountsAsDone()
        {
            var console = Make();
            console.Register("tgm", _ => null);

            var outcome = console.Submit("tgm")[0];

            Assert.That(outcome.Ran, Is.True);
            Assert.That(outcome.Result.Succeeded, Is.True);
            Assert.That(outcome.Result.MessageKey, Is.Empty);
        }

        [Test]
        public void ACheatMarksTheConsoleAndTellsTheGame()
        {
            var console = Make();
            console.CheatUsed += c => _cheats.Add(c.Id);
            console.Register("help", _ => ConsoleResult.Ok());
            console.Register("tgm", _ => ConsoleResult.Ok());

            console.Submit("help");
            Assert.That(console.CheatsUsed, Is.False);

            console.Submit("tgm");
            Assert.That(console.CheatsUsed, Is.True);
            Assert.That(_cheats, Is.EqualTo(_tgmOnly));
        }

        [Test]
        public void AFailedCheatDoesNotMarkTheConsole()
        {
            var console = Make();
            console.Register("tgm", _ => ConsoleResult.Fail("console.no_player"));

            var outcome = console.Submit("tgm")[0];

            Assert.That(outcome.Refusal, Is.EqualTo(ConsoleRefusal.Failed));
            Assert.That(outcome.Result.MessageKey, Is.EqualTo("console.no_player"));
            Assert.That(console.CheatsUsed, Is.False);
        }

        [Test]
        public void AThrowingHandlerIsReturnedAsTheOutcome()
        {
            var console = Make();
            var boom = new InvalidOperationException("boom");
            console.Register("tgm", _ => throw boom);

            var outcome = console.Submit("tgm")[0];

            Assert.That(outcome.Refusal, Is.EqualTo(ConsoleRefusal.Threw));
            Assert.That(outcome.Error, Is.SameAs(boom));
            Assert.That(outcome.Result, Is.Null);
            Assert.That(console.CheatsUsed, Is.False);
        }

        [Test]
        public void UnknownAndUnregisteredCommandsAreRefused()
        {
            var console = Make();

            Assert.That(console.Submit("nope")[0].Refusal, Is.EqualTo(ConsoleRefusal.UnknownCommand));
            Assert.That(console.Submit("nope")[0].Command, Is.Null);
            Assert.That(console.Submit("tgm")[0].Refusal, Is.EqualTo(ConsoleRefusal.NotRegistered));
            Assert.That(console.Submit("tgm")[0].Command.Id, Is.EqualTo("tgm"));
        }

        [Test]
        public void TheArgumentCountIsChecked()
        {
            var console = Make();
            console.Register("money", _ => ConsoleResult.Ok());

            Assert.That(console.Submit("money add")[0].Refusal, Is.EqualTo(ConsoleRefusal.TooFewArguments));
            Assert.That(console.Submit("money add 1 2")[0].Refusal, Is.EqualTo(ConsoleRefusal.TooManyArguments));
            Assert.That(console.Submit("money add 1")[0].Refusal, Is.EqualTo(ConsoleRefusal.None));
        }

        [Test]
        public void OnlineRefusesCheatsButNotOtherCommands()
        {
            var console = Make();
            console.Register("tgm", _ => ConsoleResult.Ok());
            console.Register("help", _ => ConsoleResult.Ok());
            console.Online = true;

            Assert.That(console.Submit("tgm")[0].Refusal, Is.EqualTo(ConsoleRefusal.CheatsOffline));
            Assert.That(console.Submit("help")[0].Refusal, Is.EqualTo(ConsoleRefusal.None));
            Assert.That(console.CheatsUsed, Is.False);
        }

        [Test]
        public void OnlineCheatsRunWhenTheSpecAllowsThem()
        {
            var console = new CommandConsole(new CommandConsoleSpec(cheatsOnline: true, commands: Commands()));
            console.Register("tgm", _ => ConsoleResult.Ok());
            console.Online = true;

            Assert.That(console.Submit("tgm")[0].Refusal, Is.EqualTo(ConsoleRefusal.None));
        }

        [Test]
        public void ADisabledConsoleRunsNothing()
        {
            var off = new CommandConsole(new CommandConsoleSpec(enabled: false, commands: Commands()));
            var devOnlyInRelease = new CommandConsole(new CommandConsoleSpec(developmentOnly: true, commands: Commands()), developmentBuild: false);
            var devOnlyInDev = new CommandConsole(new CommandConsoleSpec(developmentOnly: true, commands: Commands()), developmentBuild: true);

            Assert.That(off.IsEnabled, Is.False);
            Assert.That(off.Submit("tgm")[0].Refusal, Is.EqualTo(ConsoleRefusal.Disabled));
            Assert.That(off.History.Entries, Is.Empty);
            Assert.That(devOnlyInRelease.IsEnabled, Is.False);
            Assert.That(devOnlyInDev.IsEnabled, Is.True);
        }

        [Test]
        public void ALineLongerThanTheLimitIsRefused()
        {
            var console = new CommandConsole(new CommandConsoleSpec(maxLineLength: 5, commands: Commands()));
            console.Register("tgm", _ => ConsoleResult.Ok());

            Assert.That(console.Submit("tgm 1")[0].Refusal, Is.EqualTo(ConsoleRefusal.None));
            Assert.That(console.Submit("tgm 10")[0].Refusal, Is.EqualTo(ConsoleRefusal.TooLong));
        }

        [Test]
        public void EmptyAndUnreadableLines()
        {
            var console = Make();

            Assert.That(console.Submit("   ")[0].Refusal, Is.EqualTo(ConsoleRefusal.Empty));
            Assert.That(console.History.Entries, Is.Empty);
            Assert.That(console.Submit("say \"x")[0].Refusal, Is.EqualTo(ConsoleRefusal.UnclosedQuote));
            Assert.That(console.History.Entries, Is.EqualTo(_unclosedEntries));
            Assert.Throws<ArgumentNullException>(() => console.Submit(null));
        }

        [Test]
        public void AnAliasRunsItsLineAndTakesTheTypedArgumentsOnItsLastCommand()
        {
            var console = Make();
            console.Register("money", call =>
            {
                _ran.Add("money " + string.Join(" ", call.Arguments));
                return ConsoleResult.Ok();
            });
            console.Register("tgm", _ =>
            {
                _ran.Add("tgm");
                return ConsoleResult.Ok();
            });

            var rosebud = console.Submit("ROSEBUD");
            var give = console.Submit("give 500");

            Assert.That(rosebud.Count, Is.EqualTo(2));
            Assert.That(give.Count, Is.EqualTo(1));
            Assert.That(give[0].Line.Arguments, Is.EqualTo(_moneyMore));
            Assert.That(_ran, Is.EqualTo(_aliasRuns));
            Assert.That(console.History.Entries, Is.EqualTo(_aliasEntries));
        }

        [Test]
        public void ARefusedCommandSkipsTheRestOfTheLine()
        {
            var console = Make();
            console.Register("tgm", _ =>
            {
                _ran.Add("tgm");
                return ConsoleResult.Ok();
            });

            var outcomes = console.Submit("nope; tgm");

            Assert.That(outcomes.Count, Is.EqualTo(2));
            Assert.That(outcomes[0].Refusal, Is.EqualTo(ConsoleRefusal.UnknownCommand));
            Assert.That(outcomes[1].Refusal, Is.EqualTo(ConsoleRefusal.Skipped));
            Assert.That(outcomes[1].Command.Id, Is.EqualTo("tgm"));
            Assert.That(_ran, Is.Empty);
        }

        [Test]
        public void AnAliasWithATargetIsNotExpanded()
        {
            var console = Make();

            Assert.That(console.Submit("player.rosebud")[0].Refusal, Is.EqualTo(ConsoleRefusal.UnknownCommand));
        }

        [Test]
        public void ACaseSensitiveConsoleTellsNamesApartByCase()
        {
            var console = new CommandConsole(new CommandConsoleSpec(caseSensitive: true, commands: Commands()));
            console.Register("tgm", _ => ConsoleResult.Ok());

            Assert.That(console.Submit("TGM")[0].Refusal, Is.EqualTo(ConsoleRefusal.UnknownCommand));
            Assert.That(console.Submit("tgm")[0].Refusal, Is.EqualTo(ConsoleRefusal.None));
            Assert.Throws<ArgumentException>(() => console.Register("TGM", _ => ConsoleResult.Ok()));
        }

        [Test]
        public void OnlyDeclaredCommandsCanBeRegisteredAndEachOnce()
        {
            var console = Make();
            console.Register("tgm", _ => ConsoleResult.Ok());

            Assert.Throws<ArgumentException>(() => console.Register("nope", _ => ConsoleResult.Ok()));
            Assert.Throws<ArgumentException>(() => console.Register("TGM", _ => ConsoleResult.Ok()));
            Assert.Throws<ArgumentNullException>(() => console.Register("tcl", null));
            Assert.That(console.IsRegistered("tgm"), Is.True);
            Assert.That(console.Unregister("tgm"), Is.True);
            Assert.That(console.IsRegistered("tgm"), Is.False);
            Assert.That(console.Unregister("tgm"), Is.False);
            Assert.That(console.Submit("tgm")[0].Refusal, Is.EqualTo(ConsoleRefusal.NotRegistered));
        }

        [Test]
        public void CompletesCommandAndAliasNames()
        {
            var console = Make();

            Assert.That(console.Complete("T"), Is.EqualTo(_completedPlainT));
            Assert.That(console.Complete("r"), Is.EqualTo(_completedR));
            Assert.That(console.Complete(string.Empty), Is.EqualTo(_completedEverything));
            Assert.That(console.Complete("player.t"), Is.EqualTo(_completedT));
            Assert.That(console.Complete("player."), Is.EqualTo(_completedAll));
            Assert.That(console.Complete("x"), Is.Empty);
        }

        [Test]
        public void TheHistoryKeepsTheSpecLimit()
        {
            var console = new CommandConsole(new CommandConsoleSpec(historyLimit: 1, commands: Commands()));

            console.Submit("tgm");
            console.Submit("help");

            Assert.That(console.History.Limit, Is.EqualTo(1));
            Assert.That(console.History.Entries, Is.EqualTo(_helpEntries));
        }

        [Test]
        public void ANullSpecIsRefused()
        {
            Assert.Throws<ArgumentNullException>(() => new CommandConsole(null));
        }

        private static CommandConsole Make()
        {
            return new CommandConsole(new CommandConsoleSpec(commands: Commands(), aliases: Aliases()));
        }

        private static ConsoleCommandDefinition[] Commands()
        {
            return new[]
            {
                new ConsoleCommandDefinition("tgm"),
                new ConsoleCommandDefinition("tcl"),
                new ConsoleCommandDefinition("money", minArguments: 2, maxArguments: 2),
                new ConsoleCommandDefinition("say"),
                new ConsoleCommandDefinition("help", cheat: false, helpKey: "console.help"),
            };
        }

        private static ConsoleAlias[] Aliases()
        {
            return new[]
            {
                new ConsoleAlias("rosebud", "tgm; money add 1000"),
                new ConsoleAlias("give", "money add"),
            };
        }
    }
}
