using System.Collections.Generic;
using GameKit.Core;

namespace Rpg.Core
{
    // 書かないステータスは StatSheetSpec の基礎の値を使う。行動を書かない敵はたたかうだけを選び、drops が無ければ何も落とさない。
    public sealed class EnemySpec
    {
        public const int DefaultExperience = 0;
        public const int DefaultMoney = 0;

        public EnemySpec(
            string id,
            string nameKey = null,
            string descriptionKey = null,
            string visualId = null,
            IReadOnlyList<StatValue> stats = null,
            IReadOnlyList<string> skillIds = null,
            int experience = DefaultExperience,
            int money = DefaultMoney,
            IReadOnlyList<EnemyActionSpec> actions = null,
            LootTable drops = null,
            IReadOnlyList<ElementRate> elementRates = null)
        {
            Id = SpecLists.Id(id, nameof(id));
            NameKey = SpecGuard.NameKey(nameKey);
            DescriptionKey = SpecGuard.NameKey(descriptionKey);
            VisualId = SpecGuard.ReferenceId(visualId);
            Stats = StatValues.Listed(stats, nameof(stats));
            SkillIds = SpecLists.Ids(skillIds, false, nameof(skillIds));
            Experience = SpecGuard.NonNegative(experience, nameof(experience));
            Money = SpecGuard.NonNegative(money, nameof(money));
            Actions = SpecLists.Copy(actions, nameof(actions));
            Drops = drops;
            ElementRates = BattleSpecParts.Rates(elementRates, nameof(elementRates));
        }

        public string Id { get; }

        public string NameKey { get; }

        public string DescriptionKey { get; }

        public string VisualId { get; }

        public IReadOnlyList<StatValue> Stats { get; }

        public IReadOnlyList<string> SkillIds { get; }

        public int Experience { get; }

        public int Money { get; }

        public IReadOnlyList<EnemyActionSpec> Actions { get; }

        public LootTable Drops { get; }

        public IReadOnlyList<ElementRate> ElementRates { get; }

        public StatValue FindStat(string statId)
        {
            return StatValues.Find(Stats, statId);
        }
    }
}
