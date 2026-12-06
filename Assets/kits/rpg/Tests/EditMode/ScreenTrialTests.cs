using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Rpg.Core;
using Rpg.Runtime;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rpg.Tests
{
    // キットの Resources/Rpg の内容で、戦闘から店のメニューを通って次の戦闘まで、Play と同じ手順で進める。
    public sealed class ScreenTrialTests
    {
        private const int MaxSteps = 500;

        private GameObject _host;
        private GameObject _camera;
        private ScreenTrial _trial;

        [SetUp]
        public void SetUp()
        {
            _host = new GameObject("Trial");
            _camera = new GameObject("Test Camera");
            var battle = new GameObject("BattleScreen").AddComponent<BattleScreen>();
            battle.transform.SetParent(_host.transform, false);
            battle.Use(_camera.AddComponent<Camera>());
            _trial = _host.AddComponent<ScreenTrial>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_host);
            Object.DestroyImmediate(_camera);
        }

        [Test]
        public void TheShippedContentPlaysTwoBattlesWithTheShopBetweenAndLevelsUp()
        {
            var content = ScreenResources.LoadContent();
            _trial.Begin(content, ScreenResources.LoadMenu(content));

            Assert.That(_trial.Game.Modes.Current, Is.EqualTo(ModeKind.Battle));
            Assert.That(_trial.Battle.Battle.Troop.Id, Is.EqualTo(ScreenTrial.DefaultTroopIds[0]));

            var first = _trial.Battle.Battle;
            PlayToTheResult();
            Assert.That(first.Outcome, Is.EqualTo(BattleOutcome.Won));
            _trial.Tick(ScreenCommand.Confirm, 0f);

            Assert.That(_trial.Battles, Is.EqualTo(1));
            Assert.That(_trial.Game.Modes.Current, Is.EqualTo(ModeKind.Menu));
            Assert.That(_trial.MenuMode.Shop.Id, Is.EqualTo(ScreenTrial.DefaultShopId));
            Assert.That(_trial.Menu.Page, Is.EqualTo(MenuPage.Shop));

            _trial.Tick(ScreenCommand.Cancel, 0f);
            _trial.Tick(ScreenCommand.Cancel, 0f);

            Assert.That(_trial.Game.Modes.Current, Is.EqualTo(ModeKind.Battle));
            Assert.That(_trial.Battle.Battle.Troop.Id, Is.EqualTo(ScreenTrial.DefaultTroopIds[1]));

            LogAssert.Expect(LogType.Log, new Regex(Regex.Escape("[Rpg] 'hero' reached level 2")));
            PlayToTheResult();

            Assert.That(_trial.Game.Party.Find("hero").Level, Is.EqualTo(2), "6 and 7 experience pass the 10 needed for level 2");
        }

        [Test]
        public void AWipedPartyIsSentToTheInnInsteadOfTheNextBattle()
        {
            var content = ScreenResources.LoadContent();
            _trial.Begin(content, ScreenResources.LoadMenu(content));
            _trial.Game.EndBattle();
            foreach (var member in _trial.Game.Party.Members)
            {
                member.SetHp(0);
            }

            LogAssert.Expect(LogType.Log, new Regex(Regex.Escape("[Rpg] the battle with '" + ScreenTrial.DefaultTroopIds[0] + "' could not start (NotAllowed)")));
            var result = _trial.StartNextBattle();

            Assert.That(result, Is.EqualTo(ModeSwitchResult.NotAllowed));
            Assert.That(_trial.Game.Modes.Current, Is.EqualTo(ModeKind.Menu));
            Assert.That(_trial.MenuMode.Inn.Id, Is.EqualTo(ScreenTrial.DefaultInnId));
            Assert.That(_trial.Menu.Page, Is.EqualTo(MenuPage.Inn));
        }

        [Test]
        public void AWipedPartyThatCannotPayTheInnStartsOverFromTheFirstBattle()
        {
            var content = ScreenResources.LoadContent();
            _trial.Begin(content, ScreenResources.LoadMenu(content));
            PlayToTheResult();
            _trial.Tick(ScreenCommand.Confirm, 0f);
            Assert.That(_trial.Battles, Is.EqualTo(1));
            Assert.That(_trial.Game.Modes.Current, Is.EqualTo(ModeKind.Menu));

            var broke = _trial.Game;
            Assert.That(broke.TrySpendMoney(broke.Money), Is.True);
            Assert.That(broke.Money, Is.LessThan(_trial.MenuMode.Spec.FindInn(ScreenTrial.DefaultInnId).Price));
            foreach (var member in broke.Party.Members)
            {
                member.SetHp(0);
            }

            LogAssert.Expect(LogType.Log, new Regex(Regex.Escape("[Rpg] the battle with '" + ScreenTrial.DefaultTroopIds[1] + "' could not start (NotAllowed)")));
            _trial.Tick(ScreenCommand.Cancel, 0f);
            _trial.Tick(ScreenCommand.Cancel, 0f);

            Assert.That(_trial.Game, Is.Not.SameAs(broke));
            Assert.That(_trial.Battles, Is.EqualTo(0));
            Assert.That(_trial.Game.Modes.Current, Is.EqualTo(ModeKind.Battle));
            Assert.That(_trial.Battle.Battle.Troop.Id, Is.EqualTo(ScreenTrial.DefaultTroopIds[0]));
            Assert.That(_trial.Game.Party.Members.All(m => !m.IsDown), Is.True);
        }

        private void PlayToTheResult()
        {
            for (var step = 0; step < MaxSteps && _trial.Battle.Phase != BattlePhase.Result; step++)
            {
                _trial.Tick(_trial.Battle.Phase == BattlePhase.Playing ? (ScreenCommand?)null : ScreenCommand.Confirm, 1f);
            }

            Assert.That(_trial.Battle.Phase, Is.EqualTo(BattlePhase.Result));
        }
    }
}
