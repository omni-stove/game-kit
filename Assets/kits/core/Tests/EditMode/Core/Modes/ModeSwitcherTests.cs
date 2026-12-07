using System;
using System.Collections.Generic;
using System.Globalization;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class ModeSwitcherTests
    {
        private static readonly string[] _homeToFight = { "leave Home", "enter Fight" };
        private static readonly string[] _replacedHome = { "enter Home first", "leave Home first", "enter Home second" };
        private static readonly string[] _homeTick = { "tick Home 0.5" };
        private static readonly string[] _homeLeft = { "leave Home" };
        private static readonly string[] _hookOrder = { "leave Home", "after exit", "before enter", "enter Fight" };
        private static readonly string[] _resetInPlace = { "after exit", "before enter" };
        private static readonly string[] _homeToShop = { "Home>Shop" };
        private static readonly string[] _homeToFightChange = { "Home>Fight" };

        private enum Scene
        {
            Home,
            Fight,
            Shop,
        }

        [Test]
        public void StartsInTheGivenModeWithoutEnteringIt()
        {
            var log = new List<string>();
            var modes = new ModeSwitcher<Scene, List<string>>(log, Scene.Shop);

            Assert.That(modes.Current, Is.EqualTo(Scene.Shop));
            Assert.That(log, Is.Empty);
        }

        [Test]
        public void RejectsAMissingContextAndAnUndefinedStart()
        {
            Assert.Throws<ArgumentNullException>(() => new ModeSwitcher<Scene, List<string>>(null, Scene.Home));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ModeSwitcher<Scene, List<string>>(new List<string>(), (Scene)9));
        }

        [Test]
        public void SwitchingLeavesTheOldModeThenEntersTheNewOne()
        {
            var log = new List<string>();
            var modes = Switcher(log);
            var changes = new List<string>();
            modes.Changed += (from, to) => changes.Add(from + ">" + to);

            Assert.That(modes.Switch(Scene.Fight), Is.EqualTo(ModeSwitchOutcome.Switched));
            Assert.That(modes.Current, Is.EqualTo(Scene.Fight));
            Assert.That(log, Is.EqualTo(_homeToFight));
            Assert.That(changes, Is.EqualTo(_homeToFightChange));
        }

        [Test]
        public void TheHooksRunBetweenLeavingAndEntering()
        {
            var log = new List<string>();
            var modes = Switcher(log);

            modes.Switch(Scene.Fight, () => log.Add("after exit"), () => log.Add("before enter"));

            Assert.That(log, Is.EqualTo(_hookOrder));
        }

        [Test]
        public void SwitchingToTheCurrentModeIsAlreadyThere()
        {
            var log = new List<string>();
            var modes = Switcher(log);

            Assert.That(modes.Switch(Scene.Home), Is.EqualTo(ModeSwitchOutcome.AlreadyThere));
            Assert.That(log, Is.Empty);
        }

        [Test]
        public void TheRuleRefusesASwitchWithoutLeaving()
        {
            var log = new List<string>();
            var modes = Switcher(log, (from, to) => to != Scene.Shop);

            Assert.That(modes.Switch(Scene.Shop), Is.EqualTo(ModeSwitchOutcome.NotAllowed));
            Assert.That(modes.Current, Is.EqualTo(Scene.Home));
            Assert.That(log, Is.Empty);
        }

        [Test]
        public void ModesWithoutARuleCanSwitchAnywhere()
        {
            var modes = new ModeSwitcher<Scene, List<string>>(new List<string>(), Scene.Home);

            Assert.That(modes.Switch(Scene.Fight), Is.EqualTo(ModeSwitchOutcome.Switched));
            Assert.That(modes.Switch(Scene.Shop), Is.EqualTo(ModeSwitchOutcome.Switched));
            Assert.That(modes.Current, Is.EqualTo(Scene.Shop));
        }

        [Test]
        public void SwitchingToAnUnregisteredModeStillMoves()
        {
            var log = new List<string>();
            var modes = new ModeSwitcher<Scene, List<string>>(log, Scene.Home);
            modes.Register(new RecordingMode(Scene.Home));
            log.Clear();

            Assert.That(modes.Switch(Scene.Shop), Is.EqualTo(ModeSwitchOutcome.Switched));
            Assert.That(log, Is.EqualTo(_homeLeft));
        }

        [Test]
        public void SwitchingWhileAModeIsEnteredIsBusy()
        {
            var log = new List<string>();
            var modes = new ModeSwitcher<Scene, List<string>>(log, Scene.Home);
            var fight = new RecordingMode(Scene.Fight);
            ModeSwitchOutcome? inner = null;
            fight.OnEnter = () => inner = modes.Switch(Scene.Home);
            modes.Register(fight);

            modes.Switch(Scene.Fight);

            Assert.That(inner, Is.EqualTo(ModeSwitchOutcome.Busy));
            Assert.That(modes.Current, Is.EqualTo(Scene.Fight));
        }

        [Test]
        public void RegisteringWhileAModeIsEnteredThrows()
        {
            var log = new List<string>();
            var modes = new ModeSwitcher<Scene, List<string>>(log, Scene.Home);
            var fight = new RecordingMode(Scene.Fight);
            Exception thrown = null;
            fight.OnEnter = () => thrown = Assert.Throws<InvalidOperationException>(() => modes.Register(new RecordingMode(Scene.Shop)));
            modes.Register(fight);

            modes.Switch(Scene.Fight);

            Assert.That(thrown, Is.Not.Null);
            Assert.That(modes.Find(Scene.Shop), Is.Null);
        }

        [Test]
        public void RegisteringTheCurrentModeEntersItAndReplacingItLeavesTheOldOne()
        {
            var log = new List<string>();
            var modes = new ModeSwitcher<Scene, List<string>>(log, Scene.Home);

            modes.Register(new RecordingMode(Scene.Home, "first"));
            modes.Register(new RecordingMode(Scene.Home, "second"));

            Assert.That(log, Is.EqualTo(_replacedHome));
        }

        [Test]
        public void RegisteringTheSameModeTwiceDoesNotReenterIt()
        {
            var log = new List<string>();
            var modes = new ModeSwitcher<Scene, List<string>>(log, Scene.Home);
            var home = new RecordingMode(Scene.Home);
            modes.Register(home);
            log.Clear();

            modes.Register(home);

            Assert.That(log, Is.Empty);
            Assert.That(modes.Find(Scene.Home), Is.SameAs(home));
        }

        [Test]
        public void RegisteringRejectsNullAndAnUndefinedKind()
        {
            var modes = new ModeSwitcher<Scene, List<string>>(new List<string>(), Scene.Home);

            Assert.Throws<ArgumentNullException>(() => modes.Register(null));
            Assert.Throws<ArgumentOutOfRangeException>(() => modes.Register(new RecordingMode((Scene)9)));
        }

        [Test]
        public void TickReachesOnlyTheCurrentMode()
        {
            var log = new List<string>();
            var modes = Switcher(log);
            log.Clear();

            modes.Tick(0.5f);

            Assert.That(log, Is.EqualTo(_homeTick));
        }

        [Test]
        public void UnregisteringTheCurrentModeLeavesIt()
        {
            var log = new List<string>();
            var modes = Switcher(log);
            log.Clear();

            Assert.That(modes.Unregister(Scene.Home), Is.True);
            Assert.That(modes.Find(Scene.Home), Is.Null);
            Assert.That(log, Is.EqualTo(_homeLeft));
            Assert.That(modes.Unregister(Scene.Home), Is.False);
        }

        [Test]
        public void UnregisteringAnotherModeDoesNotLeaveTheCurrentOne()
        {
            var log = new List<string>();
            var modes = Switcher(log);
            log.Clear();

            Assert.That(modes.Unregister(Scene.Fight), Is.True);
            Assert.That(log, Is.Empty);
        }

        [Test]
        public void ResetMovesPastTheRule()
        {
            var log = new List<string>();
            var modes = Switcher(log, (from, to) => false);
            var changes = new List<string>();
            modes.Changed += (from, to) => changes.Add(from + ">" + to);

            modes.Reset(Scene.Shop);

            Assert.That(modes.Current, Is.EqualTo(Scene.Shop));
            Assert.That(changes, Is.EqualTo(_homeToShop));
        }

        [Test]
        public void ResetToTheCurrentModeRunsOnlyTheHooks()
        {
            var log = new List<string>();
            var modes = Switcher(log);
            log.Clear();
            var changed = false;
            modes.Changed += (from, to) => changed = true;

            modes.Reset(Scene.Home, () => log.Add("after exit"), () => log.Add("before enter"));

            Assert.That(log, Is.EqualTo(_resetInPlace));
            Assert.That(changed, Is.False);
        }

        [Test]
        public void ResetWhileAModeIsEnteredThrows()
        {
            var log = new List<string>();
            var modes = new ModeSwitcher<Scene, List<string>>(log, Scene.Home);
            var fight = new RecordingMode(Scene.Fight);
            Exception thrown = null;
            fight.OnEnter = () => thrown = Assert.Throws<InvalidOperationException>(() => modes.Reset(Scene.Home));
            modes.Register(fight);

            modes.Switch(Scene.Fight);

            Assert.That(thrown, Is.Not.Null);
            Assert.That(modes.Current, Is.EqualTo(Scene.Fight));
        }

        private static ModeSwitcher<Scene, List<string>> Switcher(List<string> log, Func<Scene, Scene, bool> canSwitch = null)
        {
            var modes = new ModeSwitcher<Scene, List<string>>(log, Scene.Home, canSwitch);
            modes.Register(new RecordingMode(Scene.Home));
            modes.Register(new RecordingMode(Scene.Fight));
            modes.Register(new RecordingMode(Scene.Shop));
            log.Clear();
            return modes;
        }

        private sealed class RecordingMode : IMode<Scene, List<string>>
        {
            private readonly string _tag;

            public RecordingMode(Scene kind, string tag = null)
            {
                Kind = kind;
                _tag = tag;
            }

            public Action OnEnter { get; set; }

            public Scene Kind { get; }

            public void Enter(List<string> context)
            {
                context.Add(Line("enter"));
                OnEnter?.Invoke();
            }

            public void Leave(List<string> context)
            {
                context.Add(Line("leave"));
            }

            public void Tick(List<string> context, float deltaSeconds)
            {
                context.Add("tick " + Kind + " " + deltaSeconds.ToString(CultureInfo.InvariantCulture));
            }

            private string Line(string verb)
            {
                var line = verb + " " + Kind;
                return _tag == null ? line : line + " " + _tag;
            }
        }
    }
}
