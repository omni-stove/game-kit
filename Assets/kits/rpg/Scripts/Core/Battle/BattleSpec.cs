using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Rpg.Core
{
    // 書いていないスキルと道具は戦闘で使えず、書いていない敵はたたかうだけを選んで何も落とさない。
    public sealed class BattleSpec
    {
        public const float DefaultEscapeChance = 0.5f;

        public static BattleSpec Default { get; } = new BattleSpec();

        public BattleSpec(
            BattleFormulaSpec formula = null,
            float escapeChance = DefaultEscapeChance,
            TurnOrderSpec turnOrder = null,
            BattleEffectSpec attack = null,
            IReadOnlyList<BattleStatusSpec> statuses = null,
            IReadOnlyList<BattleUseSpec> skills = null,
            IReadOnlyList<BattleUseSpec> items = null,
            IReadOnlyList<BattleEnemySpec> enemies = null,
            IReadOnlyList<BattleMemberSpec> members = null)
        {
            Formula = formula ?? BattleFormulaSpec.Default;
            EscapeChance = SpecGuard.Fraction(escapeChance, nameof(escapeChance));
            TurnOrder = turnOrder ?? TurnOrderSpec.Default;
            Attack = attack ?? BattleEffectSpec.DefaultAttack;
            Statuses = Unique(statuses, s => s.Id, nameof(statuses));
            Skills = Unique(skills, s => s.Id, nameof(skills));
            Items = Unique(items, i => i.Id, nameof(items));
            Enemies = Unique(enemies, e => e.EnemyId, nameof(enemies));
            Members = Unique(members, m => m.MemberId, nameof(members));

            CheckStatus(Attack, nameof(attack));
            CheckStatuses(Skills, nameof(skills));
            CheckStatuses(Items, nameof(items));
            foreach (var enemy in Enemies)
            {
                foreach (var action in enemy.Actions)
                {
                    if (action.Command == BattleCommand.Skill && FindSkill(action.SkillId) == null)
                    {
                        throw new ArgumentException(
                            "the enemy '" + enemy.EnemyId + "' uses the skill '" + action.SkillId + "', which has no battle effect in " + nameof(skills), nameof(enemies));
                    }
                }
            }
        }

        public BattleFormulaSpec Formula { get; }

        public float EscapeChance { get; }

        public TurnOrderSpec TurnOrder { get; }

        public BattleEffectSpec Attack { get; }

        public IReadOnlyList<BattleStatusSpec> Statuses { get; }

        public IReadOnlyList<BattleUseSpec> Skills { get; }

        public IReadOnlyList<BattleUseSpec> Items { get; }

        public IReadOnlyList<BattleEnemySpec> Enemies { get; }

        public IReadOnlyList<BattleMemberSpec> Members { get; }

        public BattleStatusSpec FindStatus(string id) => SpecLists.FindById(Statuses, s => s.Id, id);

        public BattleUseSpec FindSkill(string id) => SpecLists.FindById(Skills, s => s.Id, id);

        public BattleUseSpec FindItem(string id) => SpecLists.FindById(Items, i => i.Id, id);

        public BattleEnemySpec FindEnemy(string enemyId) => SpecLists.FindById(Enemies, e => e.EnemyId, enemyId);

        public BattleMemberSpec FindMember(string memberId) => SpecLists.FindById(Members, m => m.MemberId, memberId);

        // 内容と突き合わせ、戦闘を始めてから知らない Id で止まるのを避ける。
        public void Check(Content content)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            RequireStat(content, Formula.AttackStatId, "the formula attack stat");
            RequireStat(content, Formula.DefenseStatId, "the formula defense stat");
            RequireStat(content, TurnOrder.SpeedStatId, "the turn order speed stat");
            RequireEffectStat(content, Attack, "the attack");
            foreach (var skill in Skills)
            {
                if (content.FindSkill(skill.Id) == null)
                {
                    throw new ArgumentException("the battle skill '" + skill.Id + "' is not in the skills", nameof(content));
                }

                RequireEffectStat(content, skill.Effect, "the skill '" + skill.Id + "'");
            }

            foreach (var item in Items)
            {
                if (content.FindItem(item.Id) == null)
                {
                    throw new ArgumentException("the battle item '" + item.Id + "' is not in the items", nameof(content));
                }

                RequireEffectStat(content, item.Effect, "the item '" + item.Id + "'");
            }

            foreach (var enemy in Enemies)
            {
                if (content.FindEnemy(enemy.EnemyId) == null)
                {
                    throw new ArgumentException("the battle enemy '" + enemy.EnemyId + "' is not in the enemies", nameof(content));
                }

                if (enemy.Drops == null)
                {
                    continue;
                }

                foreach (var entry in enemy.Drops.Entries)
                {
                    if (!content.ItemCatalog.TryFind(entry.ItemId, out _))
                    {
                        throw new ArgumentException(
                            "the enemy '" + enemy.EnemyId + "' drops the item '" + entry.ItemId + "', which is in neither the items nor the gear items", nameof(content));
                    }
                }
            }

            foreach (var member in Members)
            {
                if (content.FindMember(member.MemberId) == null)
                {
                    throw new ArgumentException("the battle member '" + member.MemberId + "' is not in the members", nameof(content));
                }
            }
        }

        private static System.Collections.ObjectModel.ReadOnlyCollection<T> Unique<T>(IReadOnlyList<T> list, Func<T, string> idOf, string paramName)
            where T : class
        {
            return Array.AsReadOnly(SpecLists.UniqueById(list ?? Array.Empty<T>(), idOf, paramName));
        }

        private static void RequireStat(Content content, string statId, string what)
        {
            if (content.Stats.Find(statId) == null)
            {
                throw new ArgumentException(what + " '" + statId + "' is not in the stats", nameof(content));
            }
        }

        private static void RequireEffectStat(Content content, BattleEffectSpec effect, string what)
        {
            if (effect.StatId.Length > 0)
            {
                RequireStat(content, effect.StatId, "the stat of " + what);
            }
        }

        private void CheckStatuses(IReadOnlyList<BattleUseSpec> uses, string paramName)
        {
            foreach (var use in uses)
            {
                CheckStatus(use.Effect, paramName);
            }
        }

        private void CheckStatus(BattleEffectSpec effect, string paramName)
        {
            if (effect.StatusId.Length > 0 && FindStatus(effect.StatusId) == null)
            {
                throw new ArgumentException("the status '" + effect.StatusId + "' is not in the statuses", paramName);
            }
        }
    }
}
