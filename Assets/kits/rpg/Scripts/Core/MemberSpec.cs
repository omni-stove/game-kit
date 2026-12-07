using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Rpg.Core
{
    // stats は Lv 1 の基礎の値で、上がった分はレベル曲線の伸びを足す。書かないステータスは StatSheetSpec の基礎の値を使う。
    public sealed class MemberSpec
    {
        public const int DefaultLevel = 1;

        public MemberSpec(
            string id,
            string nameKey = null,
            string descriptionKey = null,
            string visualId = null,
            int level = DefaultLevel,
            IReadOnlyList<StatValue> stats = null,
            IReadOnlyList<string> skillIds = null,
            IReadOnlyList<EquippedItem> equipment = null,
            IReadOnlyList<ElementRate> elementRates = null)
        {
            Id = SpecLists.Id(id, nameof(id));
            NameKey = SpecGuard.NameKey(nameKey);
            DescriptionKey = SpecGuard.NameKey(descriptionKey);
            VisualId = SpecGuard.ReferenceId(visualId);
            Level = SpecGuard.AtLeast(level, 1, nameof(level));
            Stats = StatValues.Listed(stats, nameof(stats));
            SkillIds = SpecLists.Ids(skillIds, false, nameof(skillIds));
            Equipment = SpecLists.Copy(equipment, nameof(equipment));
            ElementRates = BattleSpecParts.Rates(elementRates, nameof(elementRates));
            var slots = new HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in Equipment)
            {
                if (!slots.Add(entry.SlotId))
                {
                    throw new ArgumentException(nameof(equipment) + " puts two items in the slot '" + entry.SlotId + "'", nameof(equipment));
                }
            }
        }

        public string Id { get; }

        public string NameKey { get; }

        public string DescriptionKey { get; }

        public string VisualId { get; }

        public int Level { get; }

        public IReadOnlyList<StatValue> Stats { get; }

        public IReadOnlyList<string> SkillIds { get; }

        public IReadOnlyList<EquippedItem> Equipment { get; }

        public IReadOnlyList<ElementRate> ElementRates { get; }

        public StatValue FindStat(string statId)
        {
            return StatValues.Find(Stats, statId);
        }
    }
}
