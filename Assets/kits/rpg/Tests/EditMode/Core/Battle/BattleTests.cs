using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Rpg.Core.Tests
{
    public sealed class BattleTests
    {
        private const string _hero = "hero";

        private static readonly int[] _poisonedHp = { 30, 28, 26, 24, 24 };
        private static readonly int[] _poisonedRounds = { 2, 3, 4 };
        private static readonly string[] _bothSlimes = { "slime#1", "slime#2" };
        private static readonly BattleEventKind[] _snakeActs = { BattleEventKind.SkillUsed, BattleEventKind.Guarded, BattleEventKind.Guarded };

        [Test]
        public void AFixedSeedGivesTheDamageOfTheRollsDrawnFromThatSeed()
        {
            const int seed = 1234;
            var spec = BattleTestContent.Spec(variance: 0.2f, criticalChance: 0.5f);
            var battle = BattleTestContent.Start(BattleTestContent.NewGame(), "golem", spec, seed);

            Assert.That(battle.Choose(_hero, BattleChoice.Attack("golem#1")), Is.EqualTo(BattleChoiceResult.Accepted));
            var events = battle.RunRound();

            // 戦闘は同じ乱数から行動順の種を先に 1 つ引くので、それを飛ばしてから勇者の攻撃の分を引く。
            var random = new Random(seed);
            _ = random.Next();
            var expected = BattleFormula.Damage(spec.Formula, spec.Attack, 20f, 4f, 1f, false, random.NextDouble(), random.NextDouble());
            var hit = events.Single(e => e.Kind == BattleEventKind.Damaged && e.ActorId == _hero);
            Assert.That(hit.TargetId, Is.EqualTo("golem#1"));
            Assert.That(hit.Amount, Is.EqualTo(expected.Amount));
            Assert.That(hit.Critical, Is.EqualTo(expected.Critical));
            Assert.That(battle.Find("golem#1").Hp, Is.EqualTo(500 - expected.Amount));
        }

        [Test]
        public void TheSameSeedAndChoicesGiveTheSameEvents()
        {
            var spec = BattleTestContent.Spec(variance: 0.3f, criticalChance: 0.3f);

            var first = Play(spec, 42);
            var second = Play(spec, 42);

            Assert.That(first, Is.EqualTo(second));
        }

        [Test]
        public void WithoutVarianceTheAttackDealsTheFormulaDamage()
        {
            var game = BattleTestContent.NewGame();
            var battle = BattleTestContent.Start(game, "slimes", BattleTestContent.Spec());

            battle.Choose(_hero, BattleChoice.Attack());
            var events = battle.RunRound().ToList();

            var heroHit = events.Single(e => e.Kind == BattleEventKind.Damaged && e.ActorId == _hero);
            var slimeHit = events.Single(e => e.Kind == BattleEventKind.Damaged && e.ActorId == "slime#1");
            Assert.That(heroHit.Amount, Is.EqualTo(9), "20 x 0.5 - 4 x 0.25");
            Assert.That(slimeHit.Amount, Is.EqualTo(3), "8 x 0.5 - 4 x 0.25");
            Assert.That(events.IndexOf(heroHit), Is.LessThan(events.IndexOf(slimeHit)), "the faster hero acts first");
            Assert.That(game.Party.Find(_hero).Hp, Is.EqualTo(27));
        }

        [Test]
        public void PoisonTakesHpAtTheEndOfEveryTurnUntilItWearsOff()
        {
            var game = BattleTestContent.NewGame();
            var hero = game.Party.Find(_hero);
            var battle = BattleTestContent.Start(game, "snake", BattleTestContent.Spec());
            var hpAfterRound = new List<int>();

            for (var round = 0; round < 5; round++)
            {
                battle.Choose(_hero, BattleChoice.Guard());
                battle.RunRound();
                hpAfterRound.Add(hero.Hp);
            }

            Assert.That(hpAfterRound, Is.EqualTo(_poisonedHp), "poisoned by the snake after the hero's turn in round 1, for 3 turns");
            var poison = battle.Events.Where(e => e.Kind == BattleEventKind.StatusDamaged).ToList();
            Assert.That(poison.Select(e => e.Round), Is.EqualTo(_poisonedRounds));
            Assert.That(poison.All(e => e.TargetId == _hero && e.Id == "poison" && e.Amount == 2), Is.True);
            Assert.That(battle.Events.Count(e => e.Kind == BattleEventKind.StatusEnded && e.TargetId == _hero), Is.EqualTo(1));
            Assert.That(battle.Find(_hero).HasStatus("poison"), Is.False);
        }

        [Test]
        public void WinningGivesExperienceMoneyAndDropsAndRaisesTheLevel()
        {
            var game = BattleTestContent.NewGame();
            var hero = game.Party.Find(_hero);
            var battle = BattleTestContent.Start(game, "slimes", BattleTestContent.Spec());

            for (var round = 0; round < 2; round++)
            {
                battle.Choose(_hero, BattleChoice.Attack());
                battle.RunRound();
            }

            Assert.That(battle.Outcome, Is.EqualTo(BattleOutcome.Won));
            Assert.That(hero.Experience, Is.EqualTo(12));
            Assert.That(hero.Level, Is.EqualTo(2), "10 experience reaches level 2");
            Assert.That(hero.MaxHp, Is.EqualTo(35), "30 and 5 for reaching level 2");
            Assert.That(game.Money, Is.EqualTo(5));
            Assert.That(game.Inventory.CountOf(BattleTestContent.Potion), Is.EqualTo(3), "2 at the start and 1 dropped");

            var kinds = battle.Events.Select(e => e.Kind).ToList();
            Assert.That(kinds, Does.Contain(BattleEventKind.Defeated));
            Assert.That(kinds, Does.Contain(BattleEventKind.Won));
            Assert.That(battle.Events.Single(e => e.Kind == BattleEventKind.ExperienceGained).Amount, Is.EqualTo(12));
            Assert.That(battle.Events.Single(e => e.Kind == BattleEventKind.LeveledUp).Amount, Is.EqualTo(2));
            Assert.That(battle.Events.Single(e => e.Kind == BattleEventKind.MoneyGained).Amount, Is.EqualTo(5));
            Assert.That(battle.Events.Single(e => e.Kind == BattleEventKind.ItemGained).Id, Is.EqualTo(BattleTestContent.Potion));
            Assert.That(battle.AwaitingChoice, Is.Empty);
        }

        [Test]
        public void LosingEveryMemberLosesTheBattle()
        {
            var game = BattleTestContent.NewGame();
            var battle = BattleTestContent.Start(game, "brute", BattleTestContent.Spec());

            battle.Choose(_hero, BattleChoice.Attack());
            var events = battle.RunRound();

            Assert.That(battle.Outcome, Is.EqualTo(BattleOutcome.Lost));
            Assert.That(game.Party.Find(_hero).Hp, Is.EqualTo(0));
            Assert.That(events[events.Count - 1].Kind, Is.EqualTo(BattleEventKind.Lost));
            Assert.That(events.Any(e => e.Kind == BattleEventKind.Damaged && e.ActorId == _hero), Is.False, "the faster brute knocks the hero down first");
            Assert.That(game.Party.Find(_hero).Experience, Is.EqualTo(0));
            Assert.That(battle.Choose(_hero, BattleChoice.Attack()), Is.EqualTo(BattleChoiceResult.BattleOver));
            Assert.That(() => battle.RunRound(), Throws.InvalidOperationException);
        }

        [Test]
        public void EscapingFollowsTheEscapeChance()
        {
            var sure = BattleTestContent.Start(BattleTestContent.NewGame(), "slimes", BattleTestContent.Spec(escapeChance: 1f));
            sure.Choose(_hero, BattleChoice.Escape());
            sure.RunRound();

            var never = BattleTestContent.Start(BattleTestContent.NewGame(), "slimes", BattleTestContent.Spec(escapeChance: 0f));
            never.Choose(_hero, BattleChoice.Escape());
            var events = never.RunRound();

            Assert.That(sure.Outcome, Is.EqualTo(BattleOutcome.Escaped));
            Assert.That(sure.Events.Any(e => e.Kind == BattleEventKind.Won), Is.False);
            Assert.That(never.Outcome, Is.EqualTo(BattleOutcome.Ongoing));
            Assert.That(events.Select(e => e.Kind), Does.Contain(BattleEventKind.EscapeFailed));
        }

        [Test]
        public void AnItemIsUsedUpAndHealsAnAlly()
        {
            var game = BattleTestContent.NewGame();
            var battle = BattleTestContent.Start(game, "slimes", BattleTestContent.Spec());
            battle.Choose(_hero, BattleChoice.Guard());
            battle.RunRound();
            var hurt = game.Party.Find(_hero).Hp;

            Assert.That(battle.Choose(_hero, BattleChoice.Item(BattleTestContent.Potion, _hero)), Is.EqualTo(BattleChoiceResult.Accepted));
            var events = battle.RunRound();

            Assert.That(hurt, Is.EqualTo(28), "3 halved by guarding is 1.5, rounded to 2");
            Assert.That(events.Single(e => e.Kind == BattleEventKind.Healed).Amount, Is.EqualTo(2), "healed only up to the max HP");
            Assert.That(game.Inventory.CountOf(BattleTestContent.Potion), Is.EqualTo(1));
        }

        [Test]
        public void ASkillTakesMpAndHitsEveryFoeWithItsElement()
        {
            var game = BattleTestContent.NewGame();
            var battle = BattleTestContent.Start(game, "golem", BattleTestContent.Spec());

            Assert.That(battle.Choose(_hero, BattleChoice.Skill("fireball")), Is.EqualTo(BattleChoiceResult.Accepted));
            var events = battle.RunRound();

            Assert.That(game.Party.Find(_hero).Mp, Is.EqualTo(7));
            var hit = events.Single(e => e.Kind == BattleEventKind.Damaged && e.ActorId == _hero);
            Assert.That(hit.Amount, Is.EqualTo(27), "9 x 1.5 x 2 for the golem's weakness to fire");
            Assert.That(hit.Id, Is.EqualTo("fire"));
        }

        [Test]
        public void AllFoeSkillsHitEveryLivingEnemy()
        {
            var battle = BattleTestContent.Start(BattleTestContent.NewGame(), "twoSlimes", BattleTestContent.Spec());

            battle.Choose(_hero, BattleChoice.Skill("fireball"));
            var events = battle.RunRound();

            var targets = events.Where(e => e.Kind == BattleEventKind.Damaged && e.ActorId == _hero).Select(e => e.TargetId);
            Assert.That(targets, Is.EqualTo(_bothSlimes));
        }

        [Test]
        public void ChoicesThatCannotBeCarriedOutAreRefused()
        {
            var game = BattleTestContent.NewGame();
            var battle = BattleTestContent.Start(game, "slimes", BattleTestContent.Spec());

            Assert.That(battle.Choose("nobody", BattleChoice.Guard()), Is.EqualTo(BattleChoiceResult.UnknownBattler));
            Assert.That(battle.Choose("slime#1", BattleChoice.Guard()), Is.EqualTo(BattleChoiceResult.NotAMember));
            Assert.That(battle.Choose(_hero, BattleChoice.Skill("venom")), Is.EqualTo(BattleChoiceResult.UnknownSkill));
            Assert.That(battle.Choose(_hero, BattleChoice.Attack(_hero)), Is.EqualTo(BattleChoiceResult.InvalidTarget));
            Assert.That(battle.Choose(_hero, BattleChoice.Skill("fireball", "slime#1")), Is.EqualTo(BattleChoiceResult.InvalidTarget));
            Assert.That(battle.Choose(_hero, BattleChoice.Item(TestContent.Sword)), Is.EqualTo(BattleChoiceResult.UnknownItem));
            Assert.That(battle.CanRunRound, Is.False);
            Assert.That(() => battle.RunRound(), Throws.InvalidOperationException);

            game.Party.Find(_hero).SetMp(2);
            Assert.That(battle.Choose(_hero, BattleChoice.Skill("fireball")), Is.EqualTo(BattleChoiceResult.NotEnoughMp));

            game.Inventory.Remove(BattleTestContent.Potion, 2);
            Assert.That(battle.Choose(_hero, BattleChoice.Item(BattleTestContent.Potion)), Is.EqualTo(BattleChoiceResult.NoItemLeft));
        }

        [Test]
        public void EnemiesOnlyPickActionsWhoseConditionsHold()
        {
            var battle = BattleTestContent.Start(BattleTestContent.NewGame(), "snake", BattleTestContent.Spec());

            for (var round = 0; round < 3; round++)
            {
                battle.Choose(_hero, BattleChoice.Guard());
                battle.RunRound();
            }

            var snakeActs = battle.Events.Where(e => e.ActorId == "snake#1" && (e.Kind == BattleEventKind.SkillUsed || e.Kind == BattleEventKind.Guarded)).ToList();
            Assert.That(snakeActs.Select(e => e.Kind), Is.EqualTo(_snakeActs));
        }

        [Test]
        public void ASpecThatDoesNotMatchTheContentIsRefused()
        {
            var game = BattleTestContent.NewGame();
            var spec = new BattleSpec(skills: new[] { new BattleUseSpec("meteor", BattleEffectSpec.DefaultAttack) });

            Assert.That(() => BattleTestContent.Start(game, "slimes", spec), Throws.ArgumentException.With.Message.Contains("meteor"));
        }

        private static List<string> Play(BattleSpec spec, int seed)
        {
            var battle = BattleTestContent.Start(BattleTestContent.NewGame(), "golem", spec, seed);
            for (var round = 0; round < 3; round++)
            {
                battle.Choose(_hero, BattleChoice.Attack());
                battle.RunRound();
            }

            return battle.Events.Select(e => e.ToString()).ToList();
        }
    }
}
