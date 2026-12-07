using System.Collections.Generic;
using GameKit.Core;

namespace Rpg.Core
{
    public static class EnemyJson
    {
        public const string EnemiesItem = "enemies";

        public const string StatsItem = "stats";
        public const string SkillIdsItem = "skillIds";
        public const string ExperienceItem = "experience";
        public const string MoneyItem = "money";

        private const string _kind = "rpg enemies JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { EnemiesItem };

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> EnemyItemNames { get; } = new[]
        {
            ContentJsonParts.IdItem, ContentJsonParts.NameKeyItem, ContentJsonParts.DescriptionKeyItem, ContentJsonParts.VisualIdItem,
            StatsItem, SkillIdsItem, ExperienceItem, MoneyItem, BattleJson.ActionsItem, BattleJson.DropsItem, BattleJson.ElementRatesItem,
        };

        public static IReadOnlyList<EnemySpec> Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
                SpecJsonReader.ReadUniqueList(fields, EnemiesItem, EnemyItemNames, ReadEnemy, e => e.Id, "enemy", MissingList.Empty));
        }

        private static EnemySpec ReadEnemy(ServerDataJson.Fields entry)
        {
            var id = SpecJsonReader.RequireText(entry, ContentJsonParts.IdItem);
            return new EnemySpec(
                id,
                entry.ReadString(ContentJsonParts.NameKeyItem, null),
                entry.ReadString(ContentJsonParts.DescriptionKeyItem, null),
                entry.ReadString(ContentJsonParts.VisualIdItem, null),
                ContentJsonParts.ReadStats(entry, StatsItem),
                SpecJsonReader.ReadStrings(entry, SkillIdsItem),
                entry.ReadInt(ExperienceItem, EnemySpec.DefaultExperience),
                entry.ReadInt(MoneyItem, EnemySpec.DefaultMoney),
                BattleJson.ReadActions(entry),
                BattleJson.ReadDrops(entry, id),
                BattleJson.ReadElementRates(entry));
        }
    }
}
