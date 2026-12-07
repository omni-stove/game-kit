using System.Collections.Generic;
using GameKit.Core;

namespace Rpg.Core
{
    public static class SkillJson
    {
        public const string SkillsItem = "skills";

        public const string MpCostItem = "mpCost";

        private const string _kind = "rpg skills JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { SkillsItem };

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> SkillItemNames { get; } = new[]
        {
            ContentJsonParts.IdItem, ContentJsonParts.NameKeyItem, ContentJsonParts.DescriptionKeyItem, ContentJsonParts.IconIdItem, MpCostItem, BattleJson.BattleItem,
        };

        public static IReadOnlyList<SkillSpec> Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
                SpecJsonReader.ReadUniqueList(fields, SkillsItem, SkillItemNames, ReadSkill, s => s.Id, "skill", MissingList.Empty));
        }

        private static SkillSpec ReadSkill(ServerDataJson.Fields entry)
        {
            return new SkillSpec(
                SpecJsonReader.RequireText(entry, ContentJsonParts.IdItem),
                entry.ReadString(ContentJsonParts.NameKeyItem, null),
                entry.ReadString(ContentJsonParts.DescriptionKeyItem, null),
                entry.ReadString(ContentJsonParts.IconIdItem, null),
                entry.ReadInt(MpCostItem, SkillSpec.DefaultMpCost),
                BattleJson.ReadEffect(entry, BattleJson.BattleItem));
        }
    }
}
