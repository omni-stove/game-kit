using System.Collections.Generic;
using GameKit.Core;

namespace Rpg.Core
{
    public static class TroopJson
    {
        public const string TroopsItem = "troops";

        public const string EnemyIdsItem = "enemyIds";

        private const string _kind = "rpg troops JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { TroopsItem };

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> TroopItemNames { get; } = new[] { ContentJsonParts.IdItem, EnemyIdsItem, ContentJsonParts.NameKeyItem };

        public static IReadOnlyList<TroopSpec> Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
                SpecJsonReader.ReadUniqueList(fields, TroopsItem, TroopItemNames, ReadTroop, t => t.Id, "troop", MissingList.Empty));
        }

        private static TroopSpec ReadTroop(ServerDataJson.Fields entry)
        {
            var id = SpecJsonReader.RequireText(entry, ContentJsonParts.IdItem);
            entry.Require(EnemyIdsItem);
            return new TroopSpec(id, SpecJsonReader.ReadStrings(entry, EnemyIdsItem), entry.ReadString(ContentJsonParts.NameKeyItem, null));
        }
    }
}
