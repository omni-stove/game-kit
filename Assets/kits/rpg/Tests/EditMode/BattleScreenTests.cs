using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using GameKit.Core;
using NUnit.Framework;
using Rpg.Core;
using Rpg.Runtime;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rpg.Tests
{
    public sealed class BattleScreenTests
    {
        private readonly List<Object> _created = new List<Object>();
        private Game _game;
        private BattleMode _mode;
        private BattleScreen _screen;

        [SetUp]
        public void SetUp()
        {
            _game = new Game(ScreenTestContent.Read());
            _mode = new BattleMode(ScreenTestContent.Spec(), 1);
            _game.Modes.Register(_mode);
            _screen = NewScreen(new BattleLook(stepSeconds: 1f));
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var created in _created)
            {
                if (created != null)
                {
                    Object.DestroyImmediate(created);
                }
            }

            _created.Clear();
        }

        [Test]
        public void StartingABattleShowsTheTroopAndAsksTheFirstMember()
        {
            LogAssert.Expect(LogType.Log, new Regex(Regex.Escape("[Rpg] battle with 'slimes' started (1 enemies")));
            _screen.Begin(_game, _mode);

            Assert.That(_game.StartBattle("slimes"), Is.EqualTo(ModeSwitchResult.Switched));

            Assert.That(_screen.Battle, Is.SameAs(_mode.Current));
            Assert.That(_screen.Phase, Is.EqualTo(BattlePhase.Command));
            Assert.That(_screen.ActingId, Is.EqualTo(ScreenTestContent.Hero));
            Assert.That(_screen.RowIds, Is.EqualTo(new[] { "Attack", "Skill", "Item", "Guard", "Escape" }));
            Assert.That(_screen.Rows.Select(r => r.Label), Is.EqualTo(new[]
            {
                ScreenKeys.DefaultAttack, ScreenKeys.DefaultSkill, ScreenKeys.DefaultItem, ScreenKeys.DefaultGuard, ScreenKeys.DefaultEscape,
            }));
            Assert.That(_screen.Rows.All(r => r.Enabled), Is.True, "the hero knows fireball and carries potions");
            Assert.That(_screen.Message, Is.EqualTo(ScreenKeys.DefaultAppeared), "without a text table the key is shown");
            Assert.That(_screen.Stage.Count, Is.EqualTo(1));
            Assert.That(_screen.Stage.FigureOf(ScreenTestContent.Slime).GetComponentInChildren<MeshRenderer>(), Is.Not.Null, "no sprite was set, so a stand-in box is built");

            var view = (StandInBattleView)_screen.View;
            Assert.That(view.IsVisible, Is.True);
            Assert.That(view.Current.Party.Select(p => p.Name), Is.EqualTo(new[] { "member.hero" }));
            Assert.That(view.Current.Enemies.Select(e => e.Name), Is.EqualTo(new[] { "enemy.slime" }));
            Assert.That(view.Current.Title, Is.EqualTo("member.hero"));
        }

        [Test]
        public void AnEnemySpriteReplacesTheStandIn()
        {
            var texture = Track(new Texture2D(4, 4));
            var sprite = Track(Sprite.Create(texture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0f), 2f));
            var screen = NewScreen(new BattleLook(new[] { new GameKit.Runtime.LookEntry<Sprite>("slime", sprite) }));
            screen.Begin(_game, _mode);

            _game.StartBattle("slimes");

            var figure = screen.Stage.FigureOf(ScreenTestContent.Slime);
            Assert.That(figure.GetComponentInChildren<SpriteRenderer>().sprite, Is.SameAs(sprite));
            Assert.That(figure.GetComponentInChildren<MeshRenderer>(), Is.Null);
        }

        [Test]
        public void AttackingThroughTheScreenWinsGainsExperienceAndLevelsUp()
        {
            LogAssert.Expect(LogType.Log, new Regex(Regex.Escape("[Rpg] battle with 'slimes' started")));
            LogAssert.Expect(LogType.Log, new Regex(Regex.Escape("[Rpg] 'hero' reached level 2")));
            LogAssert.Expect(LogType.Log, new Regex(Regex.Escape("[Rpg] battle with 'slimes' ended: Won after 2 rounds")));
            _screen.Begin(_game, _mode);
            _game.StartBattle("slimes");
            var battle = _screen.Battle;
            var closed = new List<Battle>();
            _screen.Closed += closed.Add;

            for (var round = 0; round < 2; round++)
            {
                Assert.That(_screen.Phase, Is.EqualTo(BattlePhase.Command));
                _screen.Tick(ScreenCommand.Confirm, 0f);
                Assert.That(_screen.Phase, Is.EqualTo(BattlePhase.Target));
                Assert.That(_screen.RowIds, Is.EqualTo(new[] { ScreenTestContent.Slime }));
                _screen.Tick(ScreenCommand.Confirm, 0f);
                Assert.That(_screen.Phase, Is.EqualTo(BattlePhase.Playing));
                _screen.Tick(null, 100f);
            }

            var hero = _game.Party.Find(ScreenTestContent.Hero);
            Assert.That(_screen.Phase, Is.EqualTo(BattlePhase.Result));
            Assert.That(battle.Outcome, Is.EqualTo(BattleOutcome.Won));
            Assert.That(hero.Experience, Is.EqualTo(12));
            Assert.That(hero.Level, Is.EqualTo(2));
            Assert.That(_screen.Message, Is.EqualTo(ScreenKeys.DefaultEventPrefix + "itemGained"), "the drop is the last event shown");

            _screen.Tick(ScreenCommand.Confirm, 0f);

            Assert.That(_game.Modes.Current, Is.EqualTo(ModeKind.Field));
            Assert.That(_screen.Battle, Is.Null);
            Assert.That(_screen.Phase, Is.EqualTo(BattlePhase.Idle));
            Assert.That(closed, Is.EqualTo(new[] { battle }));
            Assert.That(((StandInBattleView)_screen.View).IsVisible, Is.False);
            Assert.That(_screen.Stage.Count, Is.EqualTo(0));
        }

        [Test]
        public void TheRoundIsShownOneEventAtATime()
        {
            _screen.Begin(_game, _mode);
            _game.StartBattle("slimes");
            _screen.Tick(ScreenCommand.Confirm, 0f);

            _screen.Tick(ScreenCommand.Confirm, 0f);

            Assert.That(_screen.Phase, Is.EqualTo(BattlePhase.Playing));
            Assert.That(_screen.Message, Is.EqualTo(ScreenKeys.DefaultEventPrefix + "attacked"));
            var view = (StandInBattleView)_screen.View;
            Assert.That(view.Current.Party.Single().IsActing, Is.True, "the hero moves first");

            _screen.Tick(ScreenCommand.Confirm, 0f);

            Assert.That(_screen.Message, Is.EqualTo(ScreenKeys.DefaultEventPrefix + "damaged"));
            Assert.That(_screen.PopupCount, Is.EqualTo(1));
            var popup = view.Current.Popups.Single();
            Assert.That(popup.BattlerId, Is.EqualTo(ScreenTestContent.Slime));
            Assert.That(popup.Heal, Is.False);
            Assert.That(popup.Amount, Is.EqualTo(_screen.Battle.Find(ScreenTestContent.Slime).MaxHp - _screen.Battle.Find(ScreenTestContent.Slime).Hp));
            Assert.That(view.Current.Enemies.Single().IsTargeted, Is.True);

            _screen.Tick(null, BattleLook.DefaultPopupSeconds + 0.1f);
            Assert.That(_screen.PopupCount, Is.EqualTo(0), "the number fades after the popup seconds");
        }

        [Test]
        public void TheBarsShowThePointsAsOfTheEventShown()
        {
            _screen.Begin(_game, _mode);
            _game.StartBattle("slimes");
            var slime = _screen.Battle.Find(ScreenTestContent.Slime);
            var slimeBefore = slime.Hp;
            var heroBefore = _game.Party.Find(ScreenTestContent.Hero).Hp;
            _screen.Tick(ScreenCommand.Confirm, 0f);

            _screen.Tick(ScreenCommand.Confirm, 0f);

            var view = (StandInBattleView)_screen.View;
            Assert.That(_screen.Message, Is.EqualTo(ScreenKeys.DefaultEventPrefix + "attacked"));
            Assert.That(slime.Hp, Is.LessThan(slimeBefore), "the whole round has already run");
            Assert.That(view.Current.Enemies.Single().Hp, Is.EqualTo(slimeBefore));
            Assert.That(view.Current.Enemies.Single().IsDown, Is.False);
            Assert.That(view.Current.Party.Single().Hp, Is.EqualTo(heroBefore));

            _screen.Tick(ScreenCommand.Confirm, 0f);

            Assert.That(_screen.Message, Is.EqualTo(ScreenKeys.DefaultEventPrefix + "damaged"));
            Assert.That(view.Current.Enemies.Single().Hp, Is.EqualTo(slimeBefore - view.Current.Popups.Single().Amount));

            _screen.Tick(null, 100f);

            Assert.That(_screen.Phase, Is.EqualTo(BattlePhase.Command));
            Assert.That(view.Current.Enemies.Single().Hp, Is.EqualTo(slime.Hp));
            Assert.That(view.Current.Party.Single().Hp, Is.EqualTo(_game.Party.Find(ScreenTestContent.Hero).Hp));
        }

        [TestCase(1, 0.1125f)]
        [TestCase(2, 0f)]
        public void TheShakeSwingsAsManyTimesAsTheLookSays(int shakeCount, float expectedX)
        {
            var screen = NewScreen(new BattleLook(stepSeconds: 1f, shakeDistance: 0.15f, shakeCount: shakeCount));
            screen.Begin(_game, _mode);
            _game.StartBattle("slimes");

            screen.Stage.Shake(ScreenTestContent.Slime);
            screen.Stage.Animate(0.25f);

            Assert.That(screen.Stage.FigureOf(ScreenTestContent.Slime).localPosition.x, Is.EqualTo(expectedX).Within(1e-4f));
        }

        [Test]
        public void ANegativeShakeCountIsReadAsNoShake()
        {
            Assert.That(new BattleLook().ShakeCount, Is.EqualTo(BattleLook.DefaultShakeCount));
            Assert.That(new BattleLook(shakeCount: -2).ShakeCount, Is.EqualTo(0));
        }

        [Test]
        public void CancelGoesBackToTheCommandsAndToThePreviousMember()
        {
            _game.Party.TryAdd(ScreenTestContent.Mage);
            _screen.Begin(_game, _mode);
            _game.StartBattle("slimes");

            _screen.Tick(ScreenCommand.Confirm, 0f);
            Assert.That(_screen.Phase, Is.EqualTo(BattlePhase.Target));
            _screen.Tick(ScreenCommand.Cancel, 0f);
            Assert.That(_screen.Phase, Is.EqualTo(BattlePhase.Command));
            Assert.That(_screen.SelectedId, Is.EqualTo("Attack"));

            _screen.Tick(ScreenCommand.Down, 0f);
            _screen.Tick(ScreenCommand.Down, 0f);
            _screen.Tick(ScreenCommand.Down, 0f);
            Assert.That(_screen.SelectedId, Is.EqualTo("Guard"));
            _screen.Tick(ScreenCommand.Confirm, 0f);
            Assert.That(_screen.ActingId, Is.EqualTo(ScreenTestContent.Mage));
            Assert.That(_screen.Battle.ChoiceOf(ScreenTestContent.Hero).Command, Is.EqualTo(BattleCommand.Guard));

            _screen.Tick(ScreenCommand.Cancel, 0f);

            Assert.That(_screen.ActingId, Is.EqualTo(ScreenTestContent.Hero));
            Assert.That(_screen.Battle.ChoiceOf(ScreenTestContent.Hero), Is.Null);
            Assert.That(_screen.Phase, Is.EqualTo(BattlePhase.Command));
        }

        [Test]
        public void TheSkillListHoldsOnlySkillsWithABattleEffect()
        {
            _screen.Begin(_game, _mode);
            _game.StartBattle("slimes");
            _screen.Tick(ScreenCommand.Down, 0f);

            _screen.Tick(ScreenCommand.Confirm, 0f);

            Assert.That(_screen.Phase, Is.EqualTo(BattlePhase.Use));
            Assert.That(_screen.RowIds, Is.EqualTo(new[] { "fireball" }), "dance has no battle effect");
            Assert.That(_screen.Rows.Single().Label, Is.EqualTo("skill.fireball"));
            Assert.That(_screen.Rows.Single().Value, Is.EqualTo("3"));

            _screen.Tick(ScreenCommand.Confirm, 0f);

            Assert.That(_screen.Phase, Is.EqualTo(BattlePhase.Playing), "a skill on every foe needs no target");
            Assert.That(_game.Party.Find(ScreenTestContent.Hero).Mp, Is.EqualTo(7));
        }

        [Test]
        public void ASkillWithoutEnoughMpIsRefused()
        {
            _game.Party.Find(ScreenTestContent.Hero).SetMp(0);
            _screen.Begin(_game, _mode);
            _game.StartBattle("slimes");
            _screen.Tick(ScreenCommand.Down, 0f);
            _screen.Tick(ScreenCommand.Confirm, 0f);

            Assert.That(_screen.Rows.Single().Enabled, Is.False);
            _screen.Tick(ScreenCommand.Confirm, 0f);

            Assert.That(_screen.Phase, Is.EqualTo(BattlePhase.Use));
            Assert.That(_screen.Battle.ChoiceOf(ScreenTestContent.Hero), Is.Null);
        }

        [Test]
        public void AnItemOnAnAllyAsksForTheAllyAndIsUsedUp()
        {
            _screen.Begin(_game, _mode);
            _game.StartBattle("slimes");
            _screen.Tick(ScreenCommand.Down, 0f);
            _screen.Tick(ScreenCommand.Down, 0f);
            _screen.Tick(ScreenCommand.Confirm, 0f);

            Assert.That(_screen.RowIds, Is.EqualTo(new[] { ScreenTestContent.Potion }));
            Assert.That(_screen.Rows.Single().Value, Is.EqualTo("2"));
            _screen.Tick(ScreenCommand.Confirm, 0f);
            Assert.That(_screen.Phase, Is.EqualTo(BattlePhase.Target));
            Assert.That(_screen.RowIds, Is.EqualTo(new[] { ScreenTestContent.Hero }));
            _screen.Tick(ScreenCommand.Confirm, 0f);

            Assert.That(_screen.Phase, Is.EqualTo(BattlePhase.Playing));
            Assert.That(_game.Inventory.CountOf(ScreenTestContent.Potion), Is.EqualTo(1));
        }

        [Test]
        public void EscapingEndsTheBattleAndReturnsToTheField()
        {
            var mode = new BattleMode(ScreenTestContent.Spec(escapeChance: 1f), 1);
            _game.Modes.Register(mode);
            LogAssert.Expect(LogType.Log, new Regex(Regex.Escape("[Rpg] battle with 'slimes' ended: Escaped after 1 rounds")));
            _screen.Begin(_game, mode);
            _game.StartBattle("slimes");
            for (var i = 0; i < 4; i++)
            {
                _screen.Tick(ScreenCommand.Down, 0f);
            }

            _screen.Tick(ScreenCommand.Confirm, 0f);
            _screen.Tick(null, 100f);

            Assert.That(_screen.Phase, Is.EqualTo(BattlePhase.Result));
            Assert.That(_screen.Message, Is.EqualTo(ScreenKeys.DefaultEventPrefix + "escaped"));
            _screen.Tick(ScreenCommand.Confirm, 0f);
            Assert.That(_game.Modes.Current, Is.EqualTo(ModeKind.Field));
        }

        [Test]
        public void EndingTheScreenLeavesTheBattleRunning()
        {
            _screen.Begin(_game, _mode);
            _game.StartBattle("slimes");

            _screen.End();

            Assert.That(_screen.Battle, Is.Null);
            Assert.That(_mode.Current, Is.Not.Null);
            Assert.That(_game.Modes.Current, Is.EqualTo(ModeKind.Battle));
        }

        [Test]
        public void AStatusEventNamesTheStatusByItsNameKey()
        {
            var spec = new BattleSpec(
                statuses: new[] { new BattleStatusSpec("poison", nameKey: "status.poison") },
                skills: new[]
                {
                    new BattleUseSpec("fireball", new BattleEffectSpec(BattleTarget.AllFoes, BattleEffectKind.Afflict, statusId: "poison", statusChance: 1f)),
                });
            var mode = new BattleMode(spec, 1);
            var game = new Game(ScreenTestContent.Read());
            game.Modes.Register(mode);
            var table = new StringTable(new Dictionary<string, string>
            {
                [ScreenKeys.DefaultEventPrefix + "statusAfflicted"] = "{2}",
                ["status.poison"] = "Poison",
            });
            _screen.Use(new TextLookup(() => table));
            _screen.Begin(game, mode);
            game.StartBattle("slimes");
            _screen.Tick(ScreenCommand.Down, 0f);
            _screen.Tick(ScreenCommand.Confirm, 0f);
            _screen.Tick(ScreenCommand.Confirm, 0f);

            var shown = new List<string>();
            for (var step = 0; step < 20 && _screen.Phase == BattlePhase.Playing; step++)
            {
                shown.Add(_screen.Message);
                _screen.Tick(ScreenCommand.Confirm, 0f);
            }

            Assert.That(shown, Does.Contain("Poison"), "{2} is the status's name key looked up, not its Id");
        }

        private BattleScreen NewScreen(BattleLook look)
        {
            var camera = Track(new GameObject("Test Camera")).AddComponent<Camera>();
            var screen = Track(new GameObject("Battle")).AddComponent<BattleScreen>();
            screen.Use(look);
            screen.Use(camera);
            return screen;
        }

        private T Track<T>(T created)
            where T : Object
        {
            _created.Add(created);
            return created;
        }
    }
}
