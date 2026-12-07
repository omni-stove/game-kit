using System.Collections.Generic;
using NUnit.Framework;

namespace Rpg.Core.Tests
{
    public sealed class ModeSwitcherTests
    {
        private static readonly string[] _fieldToBattle = { "exit Field", "enter Battle slimes" };
        private static readonly string[] _battleToField = { "exit Battle slimes", "enter Field" };
        private static readonly string[] _menuRoundTrip = { "Field>Menu", "Menu>Field" };
        private static readonly string[] _replacedField = { "enter Field first", "exit Field first", "enter Field second" };
        private static readonly string[] _fieldTick = { "tick Field 0.5" };
        private static readonly string[] _fieldExit = { "exit Field" };

        [Test]
        public void AGameStartsInTheField()
        {
            var game = new Game(TestContent.Read());

            Assert.That(game.Modes.Current, Is.EqualTo(ModeKind.Field));
            Assert.That(game.Encounter, Is.Null);
        }

        [Test]
        public void StartingABattleSwitchesToTheBattleModeWithTheTroop()
        {
            var game = new Game(TestContent.Read());
            var log = new List<string>();
            game.Modes.Register(new RecordingMode(ModeKind.Field, log));
            game.Modes.Register(new RecordingMode(ModeKind.Battle, log));
            log.Clear();

            var result = game.StartBattle("slimes");

            Assert.That(result, Is.EqualTo(ModeSwitchResult.Switched));
            Assert.That(game.Modes.Current, Is.EqualTo(ModeKind.Battle));
            Assert.That(log, Is.EqualTo(_fieldToBattle));
        }

        [Test]
        public void EndingABattleReturnsToTheFieldAndForgetsTheTroop()
        {
            var game = new Game(TestContent.Read());
            var log = new List<string>();
            game.Modes.Register(new RecordingMode(ModeKind.Field, log));
            game.Modes.Register(new RecordingMode(ModeKind.Battle, log));
            game.StartBattle("slimes");
            log.Clear();

            var result = game.EndBattle();

            Assert.That(result, Is.EqualTo(ModeSwitchResult.Switched));
            Assert.That(game.Modes.Current, Is.EqualTo(ModeKind.Field));
            Assert.That(game.Encounter, Is.Null);
            Assert.That(log, Is.EqualTo(_battleToField));
        }

        [Test]
        public void TheMenuOpensFromTheFieldAndClosesBackToIt()
        {
            var game = new Game(TestContent.Read());
            var changes = new List<string>();
            game.Modes.Changed += (from, to) => changes.Add(from + ">" + to);

            Assert.That(game.OpenMenu(), Is.EqualTo(ModeSwitchResult.Switched));
            Assert.That(game.Modes.Current, Is.EqualTo(ModeKind.Menu));
            Assert.That(game.CloseMenu(), Is.EqualTo(ModeSwitchResult.Switched));
            Assert.That(game.Modes.Current, Is.EqualTo(ModeKind.Field));
            Assert.That(changes, Is.EqualTo(_menuRoundTrip));
        }

        [Test]
        public void TheMenuCannotOpenDuringABattle()
        {
            var game = new Game(TestContent.Read());
            game.StartBattle("slimes");

            Assert.That(game.OpenMenu(), Is.EqualTo(ModeSwitchResult.NotAllowed));
            Assert.That(game.CloseMenu(), Is.EqualTo(ModeSwitchResult.NotAllowed));
            Assert.That(game.Modes.Current, Is.EqualTo(ModeKind.Battle));
        }

        [Test]
        public void ABattleCannotStartFromTheMenu()
        {
            var game = new Game(TestContent.Read());
            game.OpenMenu();

            Assert.That(game.StartBattle("slimes"), Is.EqualTo(ModeSwitchResult.NotAllowed));
            Assert.That(game.EndBattle(), Is.EqualTo(ModeSwitchResult.NotAllowed));
            Assert.That(game.Modes.Current, Is.EqualTo(ModeKind.Menu));
            Assert.That(game.Encounter, Is.Null);
        }

        [Test]
        public void AnUnknownTroopDoesNotStartABattle()
        {
            var game = new Game(TestContent.Read());

            Assert.That(game.StartBattle("dragons"), Is.EqualTo(ModeSwitchResult.UnknownTroop));
            Assert.That(game.Modes.Current, Is.EqualTo(ModeKind.Field));
        }

        [Test]
        public void SwitchingToTheSameModeIsRefused()
        {
            var game = new Game(TestContent.Read());
            game.OpenMenu();

            Assert.That(game.OpenMenu(), Is.EqualTo(ModeSwitchResult.AlreadyThere));
        }

        [Test]
        public void SwitchingWhileAModeIsEnteredIsBusy()
        {
            var game = new Game(TestContent.Read());
            var battle = new RecordingMode(ModeKind.Battle, new List<string>());
            ModeSwitchResult? inner = null;
            battle.OnEnter = g => inner = g.EndBattle();
            game.Modes.Register(battle);

            game.StartBattle("slimes");

            Assert.That(inner, Is.EqualTo(ModeSwitchResult.Busy));
            Assert.That(game.Modes.Current, Is.EqualTo(ModeKind.Battle));
        }

        [Test]
        public void RegisteringTheCurrentModeEntersItAndReplacingItLeavesTheOldOne()
        {
            var game = new Game(TestContent.Read());
            var log = new List<string>();

            game.Modes.Register(new RecordingMode(ModeKind.Field, log, "first"));
            game.Modes.Register(new RecordingMode(ModeKind.Field, log, "second"));

            Assert.That(log, Is.EqualTo(_replacedField));
        }

        [Test]
        public void TickReachesOnlyTheCurrentMode()
        {
            var game = new Game(TestContent.Read());
            var log = new List<string>();
            game.Modes.Register(new RecordingMode(ModeKind.Field, log));
            game.Modes.Register(new RecordingMode(ModeKind.Menu, log));
            log.Clear();

            game.Tick(0.5f);

            Assert.That(log, Is.EqualTo(_fieldTick));
        }

        [Test]
        public void UnregisteringTheCurrentModeLeavesIt()
        {
            var game = new Game(TestContent.Read());
            var log = new List<string>();
            game.Modes.Register(new RecordingMode(ModeKind.Field, log));
            log.Clear();

            Assert.That(game.Modes.Unregister(ModeKind.Field), Is.True);
            Assert.That(game.Modes.Find(ModeKind.Field), Is.Null);
            Assert.That(log, Is.EqualTo(_fieldExit));
        }

        [TestCase(ModeKind.Field, ModeKind.Battle, true)]
        [TestCase(ModeKind.Field, ModeKind.Menu, true)]
        [TestCase(ModeKind.Battle, ModeKind.Field, true)]
        [TestCase(ModeKind.Menu, ModeKind.Field, true)]
        [TestCase(ModeKind.Battle, ModeKind.Menu, false)]
        [TestCase(ModeKind.Menu, ModeKind.Battle, false)]
        [TestCase(ModeKind.Field, ModeKind.Field, false)]
        public void CanSwitchFollowsTheFieldHub(ModeKind from, ModeKind to, bool expected)
        {
            Assert.That(ModeRules.CanSwitch(from, to), Is.EqualTo(expected));
        }

        private sealed class RecordingMode : GameKit.Core.IMode<ModeKind, Game>
        {
            private readonly List<string> _log;
            private readonly string _tag;

            public RecordingMode(ModeKind kind, List<string> log, string tag = null)
            {
                Kind = kind;
                _log = log;
                _tag = tag;
            }

            public System.Action<Game> OnEnter { get; set; }

            public ModeKind Kind { get; }

            public void Enter(Game game)
            {
                _log.Add(Line("enter", game));
                OnEnter?.Invoke(game);
            }

            public void Leave(Game game)
            {
                _log.Add(Line("exit", game));
            }

            public void Tick(Game game, float deltaSeconds)
            {
                _log.Add("tick " + Kind + " " + deltaSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }

            private string Line(string verb, Game game)
            {
                var line = verb + " " + Kind;
                if (Kind == ModeKind.Battle && game.Encounter != null)
                {
                    line += " " + game.Encounter.Id;
                }

                return _tag == null ? line : line + " " + _tag;
            }
        }
    }
}
