using System;
using GameKit.Core;
using NUnit.Framework;

namespace Rpg.Core.Tests
{
    public sealed class BattleSpecTests
    {
        [Test]
        public void AnEffectThatAfflictsOrCuresNeedsAStatus()
        {
            Assert.That(() => new BattleEffectSpec(kind: BattleEffectKind.Afflict), Throws.ArgumentException);
            Assert.That(() => new BattleEffectSpec(kind: BattleEffectKind.Cure), Throws.ArgumentException);
        }

        [Test]
        public void AnEffectNamingAnUnknownStatusIsRefused()
        {
            var skills = new[] { new BattleUseSpec("venom", new BattleEffectSpec(kind: BattleEffectKind.Afflict, statusId: "poison")) };

            Assert.That(() => new BattleSpec(skills: skills), Throws.ArgumentException.With.Message.Contains("poison"));
        }

        [Test]
        public void AnEnemyActionNeedsASkillWithABattleEffect()
        {
            var enemies = new[] { new BattleEnemySpec("snake", new[] { new EnemyActionSpec(BattleCommand.Skill, "venom") }) };

            Assert.That(() => new BattleSpec(enemies: enemies), Throws.ArgumentException.With.Message.Contains("venom"));
        }

        [Test]
        public void EnemiesCannotUseItemsOrEscape()
        {
            Assert.That(() => new EnemyActionSpec(BattleCommand.Item), Throws.ArgumentException);
            Assert.That(() => new EnemyActionSpec(BattleCommand.Escape), Throws.ArgumentException);
            Assert.That(() => new EnemyActionSpec(BattleCommand.Guard, "venom"), Throws.ArgumentException);
            Assert.That(() => new EnemyActionSpec(BattleCommand.Skill), Throws.ArgumentException);
        }

        [Test]
        public void AnEnemyActionAllowsOnlyItsHpAndTurnRange()
        {
            var action = new EnemyActionSpec(BattleCommand.Attack, minHpFraction: 0f, maxHpFraction: 0.5f, fromTurn: 2, untilTurn: 3);

            Assert.That(action.Allows(0.5f, 2), Is.True);
            Assert.That(action.Allows(0.25f, 3), Is.True);
            Assert.That(action.Allows(0.6f, 2), Is.False);
            Assert.That(action.Allows(0.5f, 1), Is.False);
            Assert.That(action.Allows(0.5f, 4), Is.False);
            Assert.That(new EnemyActionSpec(BattleCommand.Attack).Allows(1f, 999), Is.True);
        }

        [Test]
        public void BadRangesAreRefused()
        {
            Assert.That(() => new EnemyActionSpec(BattleCommand.Attack, minHpFraction: 0.6f, maxHpFraction: 0.5f), Throws.InstanceOf<ArgumentOutOfRangeException>());
            Assert.That(() => new EnemyActionSpec(BattleCommand.Attack, fromTurn: 3, untilTurn: 2), Throws.InstanceOf<ArgumentOutOfRangeException>());
            Assert.That(() => new BattleSpec(escapeChance: 1.5f), Throws.InstanceOf<ArgumentOutOfRangeException>());
            Assert.That(() => new BattleFormulaSpec(variance: -0.1f), Throws.InstanceOf<ArgumentOutOfRangeException>());
            Assert.That(() => new ElementRate("fire", -1f), Throws.InstanceOf<ArgumentOutOfRangeException>());
        }

        [Test]
        public void ADropOutsideTheItemsIsRefusedAgainstTheContent()
        {
            const string unknown = "99999999-9999-4999-8999-999999999999";
            var spec = new BattleSpec(enemies: new[] { new BattleEnemySpec("slime", drops: new LootTable("drops", new[] { new LootEntry(unknown, 1f) })) });

            Assert.That(() => spec.Check(BattleTestContent.Read()), Throws.ArgumentException.With.Message.Contains(unknown));
        }

        [Test]
        public void TheStatusUsesOneSecondPerTurn()
        {
            var status = new BattleStatusSpec("poison", turns: 3, damagePerTurn: 2);

            Assert.That(status.Effect.DurationSeconds, Is.EqualTo(3f));
            Assert.That(status.Effect.TickSeconds, Is.EqualTo(1f));
            Assert.That(status.Effect.DamagePerTick, Is.EqualTo(2));
        }
    }
}
