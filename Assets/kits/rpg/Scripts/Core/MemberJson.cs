using System.Collections.Generic;
using GameKit.Core;

namespace Rpg.Core
{
    public static class MemberJson
    {
        public const string MembersItem = "members";

        public const string LevelItem = "level";
        public const string StatsItem = "stats";
        public const string SkillIdsItem = "skillIds";
        public const string EquipmentItem = "equipment";

        private const string _kind = "rpg members JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { MembersItem };

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> MemberItemNames { get; } = new[]
        {
            ContentJsonParts.IdItem, ContentJsonParts.NameKeyItem, ContentJsonParts.DescriptionKeyItem, ContentJsonParts.VisualIdItem,
            LevelItem, StatsItem, SkillIdsItem, EquipmentItem, BattleJson.ElementRatesItem,
        };

        public static IReadOnlyList<MemberSpec> Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
                SpecJsonReader.ReadUniqueList(fields, MembersItem, MemberItemNames, ReadMember, m => m.Id, "member", MissingList.Empty));
        }

        private static MemberSpec ReadMember(ServerDataJson.Fields entry)
        {
            return new MemberSpec(
                SpecJsonReader.RequireText(entry, ContentJsonParts.IdItem),
                entry.ReadString(ContentJsonParts.NameKeyItem, null),
                entry.ReadString(ContentJsonParts.DescriptionKeyItem, null),
                entry.ReadString(ContentJsonParts.VisualIdItem, null),
                entry.ReadInt(LevelItem, MemberSpec.DefaultLevel),
                ContentJsonParts.ReadStats(entry, StatsItem),
                SpecJsonReader.ReadStrings(entry, SkillIdsItem),
                ContentJsonParts.ReadEquipped(entry, EquipmentItem),
                BattleJson.ReadElementRates(entry));
        }
    }
}
