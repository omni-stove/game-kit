using System.Collections.Generic;
using GameKit.Core;

namespace Rpg.Core
{
    // 書かないステータスは StatSheetSpec の基礎の値を使う。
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
            int money = DefaultMoney)
        {
            Id = SpecLists.Id(id, nameof(id));
            NameKey = SpecGuard.NameKey(nameKey);
            DescriptionKey = SpecGuard.NameKey(descriptionKey);
            VisualId = SpecGuard.ReferenceId(visualId);
            Stats = ContentGuard.Stats(stats, nameof(stats));
            SkillIds = ContentGuard.Ids(skillIds, false, nameof(skillIds));
            Experience = SpecGuard.NonNegative(experience, nameof(experience));
            Money = SpecGuard.NonNegative(money, nameof(money));
        }

        public string Id { get; }

        public string NameKey { get; }

        public string DescriptionKey { get; }

        public string VisualId { get; }

        public IReadOnlyList<StatValue> Stats { get; }

        public IReadOnlyList<string> SkillIds { get; }

        public int Experience { get; }

        public int Money { get; }

        public StatValue FindStat(string statId)
        {
            return ContentGuard.FindStat(Stats, statId);
        }
    }
}
