using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class CommandConsoleHostTests
    {
        private static readonly bool[] _openedThenClosed = { true, false };
        private static readonly string[] _tgmOnly = { "tgm" };

        private GameObject _host;
        private CommandConsoleHost _console;
        private List<bool> _openChanges;
        private List<string> _cheats;

        [SetUp]
        public void SetUp()
        {
            _host = new GameObject("CommandConsoleHostTests");
            _console = _host.AddComponent<CommandConsoleHost>();
            _console.Use(Spec());
            _openChanges = new List<bool>();
            _cheats = new List<string>();
            _console.OpenChanged += _openChanges.Add;
            _console.CheatUsed += c => _cheats.Add(c.Id);
        }

        [TearDown]
        public void TearDown()
        {
            if (_host != null)
            {
                Object.DestroyImmediate(_host);
            }
        }

        [Test]
        public void OpensClosesAndToggles()
        {
            Assert.That(_console.Toggle(), Is.True);
            Assert.That(_console.IsOpen, Is.True);
            Assert.That(_console.Open(), Is.False);
            Assert.That(_console.Toggle(), Is.True);
            Assert.That(_console.IsOpen, Is.False);
            Assert.That(_console.Close(), Is.False);
            Assert.That(_openChanges, Is.EqualTo(_openedThenClosed));
        }

        [Test]
        public void ADisabledConsoleDoesNotOpen()
        {
            _console.Use(new CommandConsoleSpec(enabled: false));

            Assert.That(_console.Open(), Is.False);
            Assert.That(_console.IsOpen, Is.False);
            Assert.That(_openChanges, Is.Empty);
        }

        [Test]
        public void SubmitRunsTheRegisteredCommandAndLogsIt()
        {
            _console.Register("tgm", _ => ConsoleResult.Ok("console.god_on"));

            LogAssert.Expect(LogType.Log, "[Console] cheat used id=tgm");
            LogAssert.Expect(LogType.Log, "[Console] ran id=tgm refusal=None");
            var outcomes = _console.Submit("TGM");

            Assert.That(outcomes[0].Ran, Is.True);
            Assert.That(outcomes[0].Result.MessageKey, Is.EqualTo("console.god_on"));
            Assert.That(_console.Console.CheatsUsed, Is.True);
            Assert.That(_cheats, Is.EqualTo(_tgmOnly));
        }

        [Test]
        public void ARefusalIsLoggedWithTheTypedName()
        {
            LogAssert.Expect(LogType.Log, "[Console] ran id=nope refusal=UnknownCommand");

            Assert.That(_console.Submit("nope")[0].Refusal, Is.EqualTo(ConsoleRefusal.UnknownCommand));
        }

        [Test]
        public void AThrowingCommandIsLoggedAsAnError()
        {
            _console.Register("tgm", _ => throw new InvalidOperationException("boom"));

            LogAssert.Expect(LogType.Error, "[Console] command 'tgm' threw: boom");
            LogAssert.Expect(LogType.Exception, new Regex("InvalidOperationException: boom"));
            Assert.That(_console.Submit("tgm")[0].Refusal, Is.EqualTo(ConsoleRefusal.Threw));
        }

        [Test]
        public void OnlineRefusesCheatsAndSurvivesASpecChange()
        {
            _console.Register("tgm", _ => ConsoleResult.Ok());
            _console.Online = true;

            Assert.That(_console.Submit("tgm")[0].Refusal, Is.EqualTo(ConsoleRefusal.CheatsOffline));

            _console.Use(Spec());

            Assert.That(_console.Console.Online, Is.True);
            Assert.That(_console.Submit("tgm")[0].Refusal, Is.EqualTo(ConsoleRefusal.CheatsOffline));
        }

        [Test]
        public void HandlersCarryOverToANewSpecThatStillHasTheirCommand()
        {
            _console.Register("tgm", _ => ConsoleResult.Ok());
            _console.Register("help", _ => ConsoleResult.Ok());

            LogAssert.Expect(LogType.Warning, "[Console] command 'help' is not in the new console spec; dropped");
            _console.Use(new CommandConsoleSpec(commands: new[] { new ConsoleCommandDefinition("tgm") }));

            Assert.That(_console.Console.IsRegistered("tgm"), Is.True);
            Assert.That(_console.Console.IsRegistered("help"), Is.False);
        }

        [Test]
        public void UnregisterStopsTheCommandAcrossSpecChanges()
        {
            _console.Register("tgm", _ => ConsoleResult.Ok());

            Assert.That(_console.Unregister("TGM"), Is.True);
            Assert.That(_console.Unregister("tgm"), Is.False);
            _console.Use(Spec());

            Assert.That(_console.Console.IsRegistered("tgm"), Is.False);
        }

        [Test]
        public void RegisteringAnUndeclaredCommandIsRefused()
        {
            Assert.Throws<ArgumentException>(() => _console.Register("nope", _ => ConsoleResult.Ok()));
            Assert.Throws<ArgumentNullException>(() => _console.Use(null));
        }

        [Test]
        public void ReadSpecFallsBackToTheDefaultsAndNamesTheBadItem()
        {
            Assert.That(CommandConsoleHost.ReadSpec(null, "console"), Is.SameAs(CommandConsoleSpec.Default));
            Assert.That(CommandConsoleHost.ReadSpec("{\"historyLimit\": 4}", "console").HistoryLimit, Is.EqualTo(4));

            LogAssert.Expect(LogType.Error, new Regex(@"^\[Console\] console JSON 'console' item 'historyLimit' .*; using the built-in defaults$", RegexOptions.Singleline));
            Assert.That(CommandConsoleHost.ReadSpec("{\"historyLimit\": -1}", "console"), Is.SameAs(CommandConsoleSpec.Default));
        }

        [Test]
        public void TheLogTagIsConsole()
        {
            Assert.That(CommandConsoleHost.LogTag, Is.EqualTo("[Console]"));
        }

        private static CommandConsoleSpec Spec()
        {
            return new CommandConsoleSpec(commands: new[]
            {
                new ConsoleCommandDefinition("tgm"),
                new ConsoleCommandDefinition("help", cheat: false),
            });
        }
    }
}
