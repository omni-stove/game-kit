using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class CommandConsoleJsonTests
    {
        private const string _source = "console.json";

        private static readonly string[] _expectedItemNames =
        {
            "enabled", "developmentOnly", "cheatsOnline", "caseSensitive", "historyLimit", "maxLineLength", "commands", "aliases",
        };

        private static readonly string[] _expectedCommandItemNames = { "id", "minArguments", "maxArguments", "cheat", "helpKey" };
        private static readonly string[] _expectedAliasItemNames = { "name", "line" };

        [Test]
        public void ReadsEveryItem()
        {
            var spec = CommandConsoleJson.Parse(
                "{\"enabled\": false, \"developmentOnly\": true, \"cheatsOnline\": true, \"caseSensitive\": true, \"historyLimit\": 5, \"maxLineLength\": 80,"
                + " \"commands\": [{\"id\": \"tgm\", \"minArguments\": 0, \"maxArguments\": 1, \"cheat\": true, \"helpKey\": \"console.tgm\"},"
                + " {\"id\": \"help\", \"cheat\": false}],"
                + " \"aliases\": [{\"name\": \"iddqd\", \"line\": \"tgm 1\"}]}",
                _source);

            Assert.That(spec.Enabled, Is.False);
            Assert.That(spec.DevelopmentOnly, Is.True);
            Assert.That(spec.CheatsOnline, Is.True);
            Assert.That(spec.CaseSensitive, Is.True);
            Assert.That(spec.HistoryLimit, Is.EqualTo(5));
            Assert.That(spec.MaxLineLength, Is.EqualTo(80));
            Assert.That(spec.Commands.Count, Is.EqualTo(2));
            Assert.That(spec.Commands[0].Id, Is.EqualTo("tgm"));
            Assert.That(spec.Commands[0].MaxArguments, Is.EqualTo(1));
            Assert.That(spec.Commands[0].HelpKey, Is.EqualTo("console.tgm"));
            Assert.That(spec.Commands[1].Cheat, Is.False);
            Assert.That(spec.Commands[1].HasMaxArguments, Is.False);
            Assert.That(spec.Aliases[0].Name, Is.EqualTo("iddqd"));
            Assert.That(spec.Aliases[0].Line, Is.EqualTo("tgm 1"));
            Assert.That(spec.Aliases[0].Commands[0].Name, Is.EqualTo("tgm"));
        }

        [Test]
        public void LeftOutItemsUseTheDefaults()
        {
            var spec = CommandConsoleJson.Parse("{}", _source);

            Assert.That(spec.Enabled, Is.True);
            Assert.That(spec.DevelopmentOnly, Is.False);
            Assert.That(spec.CheatsOnline, Is.False);
            Assert.That(spec.CaseSensitive, Is.False);
            Assert.That(spec.HistoryLimit, Is.EqualTo(32));
            Assert.That(spec.MaxLineLength, Is.EqualTo(256));
            Assert.That(spec.Commands, Is.Empty);
            Assert.That(spec.Aliases, Is.Empty);
        }

        [Test]
        public void ACommandLeftAtItsDefaultsIsACheatWithAnyArguments()
        {
            var command = CommandConsoleJson.Parse("{\"commands\": [{\"id\": \"tcl\"}]}", _source).Commands[0];

            Assert.That(command.MinArguments, Is.EqualTo(0));
            Assert.That(command.MaxArguments, Is.EqualTo(-1));
            Assert.That(command.Cheat, Is.True);
            Assert.That(command.HelpKey, Is.Empty);
        }

        [Test]
        public void TheItemNamesAreTheConstructorArguments()
        {
            Assert.That(CommandConsoleJson.ItemNames, Is.EqualTo(_expectedItemNames));
            Assert.That(CommandConsoleJson.CommandItemNames, Is.EqualTo(_expectedCommandItemNames));
            Assert.That(CommandConsoleJson.AliasItemNames, Is.EqualTo(_expectedAliasItemNames));
            Assert.That(CommandConsoleJson.ResourcePath, Is.EqualTo("Tuning/console"));
        }

        [Test]
        public void ABadValueNamesItsItem()
        {
            Assert.That(Reject("{\"enabled\": 1}").Item, Is.EqualTo("enabled"));
            Assert.That(Reject("{\"historyLimit\": -1}").Item, Is.EqualTo("historyLimit"));
            Assert.That(Reject("{\"maxLineLength\": 0}").Item, Is.EqualTo("maxLineLength"));
            Assert.That(Reject("{\"commandz\": []}").Item, Is.EqualTo("commandz"));
            Assert.That(Reject("{\"commands\": [{\"minArguments\": 1}]}").Item, Is.EqualTo("commands[0].id"));
            Assert.That(Reject("{\"commands\": [{\"id\": \"a\", \"minArguments\": -1}]}").Item, Is.EqualTo("commands[0].minArguments"));
            Assert.That(Reject("{\"commands\": [{\"id\": \"a\", \"minArguments\": 2, \"maxArguments\": 1}]}").Item, Is.EqualTo("commands[0].maxArguments"));
            Assert.That(Reject("{\"commands\": [{\"id\": \"player.a\"}]}").Item, Is.EqualTo("commands[0].id"));
            Assert.That(Reject("{\"aliases\": [{\"name\": \"x\"}]}").Item, Is.EqualTo("aliases[0].line"));
            Assert.That(Reject("{\"aliases\": [{\"name\": \"x\", \"line\": \"say \\\"oops\"}]}").Item, Is.EqualTo("aliases[0].line"));
        }

        [Test]
        public void ClashingNamesAndUnknownAliasCommandsAreRefused()
        {
            Assert.That(Reject("{\"commands\": [{\"id\": \"tgm\"}, {\"id\": \"TGM\"}]}").Item, Is.EqualTo("commands"));
            Assert.That(Reject("{\"commands\": [{\"id\": \"tgm\"}], \"aliases\": [{\"name\": \"TGM\", \"line\": \"tgm\"}]}").Item, Is.EqualTo("aliases"));
            Assert.That(Reject("{\"commands\": [{\"id\": \"tgm\"}], \"aliases\": [{\"name\": \"a\", \"line\": \"nope\"}]}").Item, Is.EqualTo("aliases"));
            Assert.That(Reject("{\"commands\": [{\"id\": \"tgm\"}], \"aliases\": [{\"name\": \"a\", \"line\": \"tgm\"}, {\"name\": \"b\", \"line\": \"a\"}]}").Item, Is.EqualTo("aliases"));
        }

        [Test]
        public void ACaseSensitiveSpecLetsNamesDifferOnlyByCase()
        {
            var spec = CommandConsoleJson.Parse("{\"caseSensitive\": true, \"commands\": [{\"id\": \"tgm\"}, {\"id\": \"TGM\"}]}", _source);

            Assert.That(spec.Commands.Count, Is.EqualTo(2));
            Assert.That(spec.FindCommand("TGM"), Is.SameAs(spec.Commands[1]));
        }

        [Test]
        public void BrokenJsonIsRefused()
        {
            Assert.Throws<TuningJsonException>(() => CommandConsoleJson.Parse("{\"enabled\": ", _source));
            Assert.Throws<TuningJsonException>(() => CommandConsoleJson.Parse("[]", _source));
            Assert.Throws<ArgumentNullException>(() => CommandConsoleJson.Parse(null, _source));
        }

        private static TuningJsonException Reject(string json)
        {
            return Assert.Throws<TuningJsonException>(() => CommandConsoleJson.Parse(json, _source));
        }
    }
}
