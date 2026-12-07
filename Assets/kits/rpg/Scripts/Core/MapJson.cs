using System.Collections.Generic;
using GameKit.Core;

namespace Rpg.Core
{
    public static class MapJson
    {
        public const string MapsItem = "maps";

        public const string TroopIdsItem = "troopIds";

        private const string _kind = "rpg maps JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { MapsItem };

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> MapItemNames { get; } = new[]
        {
            ContentJsonParts.IdItem, ContentJsonParts.NameKeyItem, ContentJsonParts.VisualIdItem, TroopIdsItem,
        };

        public static IReadOnlyList<MapSpec> Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
                SpecJsonReader.ReadUniqueList(fields, MapsItem, MapItemNames, ReadMap, m => m.Id, "map", MissingList.Empty));
        }

        private static MapSpec ReadMap(ServerDataJson.Fields entry)
        {
            return new MapSpec(
                SpecJsonReader.RequireText(entry, ContentJsonParts.IdItem),
                entry.ReadString(ContentJsonParts.NameKeyItem, null),
                entry.ReadString(ContentJsonParts.VisualIdItem, null),
                SpecJsonReader.ReadStrings(entry, TroopIdsItem));
        }
    }
}
