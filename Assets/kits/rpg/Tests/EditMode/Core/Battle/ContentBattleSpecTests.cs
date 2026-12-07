using GameKit.Core;
using NUnit.Framework;

namespace Rpg.Core.Tests
{
    // 内容の JSON に書いた戦闘の項目から Content.BattleSpec が組まれ、書かない項目だけがキットの既定になるかを確かめる。
    public sealed class ContentBattleSpecTests
    {
        private static readonly string _skills = @"{
  ""skills"": [
    { ""id"": ""slash"" },
    { ""id"": ""fire"", ""mpCost"": 4, ""battle"": { ""target"": ""AllFoes"", ""power"": 1.5, ""elementId"": ""fire"" } },
    { ""id"": ""heal"", ""battle"": { ""target"": ""OneAlly"", ""kind"": ""Heal"", ""power"": 0, ""flat"": 10 } }
  ]
}";

        private static readonly string _rules = @"{
  ""maxMoney"": 1000,
  ""start"": { ""mapId"": ""village"", ""members"": [""hero""] },
  ""battle"": {
    ""escapeChance"": 0.25,
    ""formula"": { ""attackRatio"": 1, ""minDamage"": 2, ""rounding"": ""Floor"" },
    ""statuses"": [{ ""id"": ""poison"", ""damagePerTurn"": 2, ""staysAfterBattle"": true }]
  }
}";

        [Test]
        public void SkillsWithABattleEffectGoIntoTheBattleSpec()
        {
            var spec = TestContent.With(ContentFile.Skills, _skills).BattleSpec;

            Assert.That(spec.FindSkill("slash"), Is.Null, "a skill without battle cannot be used in battle");
            var fire = spec.FindSkill("fire");
            Assert.That(fire, Is.Not.Null);
            Assert.That(fire.Effect.Target, Is.EqualTo(BattleTarget.AllFoes));
            Assert.That(fire.Effect.Kind, Is.EqualTo(BattleEffectKind.Damage));
            Assert.That(fire.Effect.Power, Is.EqualTo(1.5f));
            Assert.That(fire.Effect.ElementId, Is.EqualTo("fire"));
            var heal = spec.FindSkill("heal");
            Assert.That(heal, Is.Not.Null);
            Assert.That(heal.Effect.Kind, Is.EqualTo(BattleEffectKind.Heal));
            Assert.That(heal.Effect.Flat, Is.EqualTo(10));
        }

        [Test]
        public void TheRulesSetTheEscapeChanceTheFormulaAndTheStatuses()
        {
            var spec = TestContent.With(ContentFile.Rules, _rules).BattleSpec;

            Assert.That(spec.EscapeChance, Is.EqualTo(0.25f));
            Assert.That(spec.Formula.AttackRatio, Is.EqualTo(1f));
            Assert.That(spec.Formula.MinDamage, Is.EqualTo(2));
            Assert.That(spec.Formula.Rounding, Is.EqualTo(DamageRounding.Floor));
            Assert.That(spec.Formula.DefenseRatio, Is.EqualTo(BattleFormulaSpec.DefaultDefenseRatio), "an unwritten item keeps the kit default");
            var poison = spec.FindStatus("poison");
            Assert.That(poison.DamagePerTurn, Is.EqualTo(2));
            Assert.That(poison.Turns, Is.EqualTo(BattleStatusSpec.DefaultTurns));
            Assert.That(poison.StaysAfterBattle, Is.True);
        }

        [Test]
        public void WithoutBattleItemsTheSpecUsesTheKitDefaults()
        {
            var spec = TestContent.Read().BattleSpec;

            Assert.That(spec.EscapeChance, Is.EqualTo(BattleSpec.DefaultEscapeChance));
            Assert.That(spec.Formula.AttackRatio, Is.EqualTo(BattleFormulaSpec.DefaultAttackRatio));
            Assert.That(spec.Formula.Rounding, Is.EqualTo(BattleFormulaSpec.DefaultRounding));
            Assert.That(spec.Skills, Is.Empty);
            Assert.That(spec.Statuses, Is.Empty);
            Assert.That(spec.FindEnemy("slime"), Is.Not.Null);
        }

        [Test]
        public void EnemyActionsDropsAndRatesGoIntoTheBattleSpec()
        {
            var files = TestContent.Files();
            files[ContentFile.Skills] = _skills;
            files[ContentFile.Enemies] = @"{
  ""enemies"": [
    {
      ""id"": ""slime"",
      ""skillIds"": [""fire""],
      ""actions"": [{ ""command"": ""Skill"", ""skillId"": ""fire"", ""weight"": 2 }, { ""command"": ""Guard"", ""fromTurn"": 2 }],
      ""drops"": { ""rolls"": 2, ""entries"": [{ ""itemId"": """ + TestContent.Potion + @""", ""weight"": 1 }] },
      ""elementRates"": [{ ""elementId"": ""fire"", ""rate"": 0 }]
    }
  ]
}";
            var enemy = TestContent.Read(files).BattleSpec.FindEnemy("slime");

            Assert.That(enemy.Actions, Has.Count.EqualTo(2));
            Assert.That(enemy.Actions[0].SkillId, Is.EqualTo("fire"));
            Assert.That(enemy.Actions[0].Weight, Is.EqualTo(2f));
            Assert.That(enemy.Actions[1].Command, Is.EqualTo(BattleCommand.Guard));
            Assert.That(enemy.Drops.Rolls, Is.EqualTo(2));
            Assert.That(enemy.Drops.Entries[0].ItemId, Is.EqualTo(TestContent.Potion));
            Assert.That(enemy.ElementRates[0].Rate, Is.EqualTo(0f));
        }

        [Test]
        public void AnEffectWithAnUnknownStatusIsRejectedWithItsPlace()
        {
            var e = Assert.Throws<TuningJsonException>(() => TestContent.With(
                ContentFile.Skills, "{ \"skills\": [ { \"id\": \"slash\", \"battle\": { \"kind\": \"Afflict\", \"statusId\": \"curse\" } }, { \"id\": \"fire\" } ] }"));

            Assert.That(e.Message, Does.Contain("Rpg/skills.json").And.Contain("skills[0].battle.statusId").And.Contain("curse"));
        }

        [Test]
        public void AnEnemyActionWithASkillThatHasNoBattleEffectIsRejected()
        {
            var e = Assert.Throws<TuningJsonException>(() => TestContent.With(
                ContentFile.Enemies, "{ \"enemies\": [ { \"id\": \"slime\", \"actions\": [ { \"command\": \"Skill\", \"skillId\": \"slash\" } ] } ] }"));

            Assert.That(e.Message, Does.Contain("Rpg/enemies.json").And.Contain("enemies[0].actions[0].skillId").And.Contain("slash"));
        }

        [Test]
        public void ADropOfAnUnknownItemIsRejected()
        {
            var e = Assert.Throws<TuningJsonException>(() => TestContent.With(
                ContentFile.Enemies,
                "{ \"enemies\": [ { \"id\": \"slime\", \"drops\": { \"entries\": [ { \"itemId\": \"99999999-9999-4999-8999-999999999999\", \"weight\": 1 } ] } } ] }"));

            Assert.That(e.Message, Does.Contain("Rpg/enemies.json").And.Contain("enemies[0].drops.entries[0].itemId"));
        }
    }
}
