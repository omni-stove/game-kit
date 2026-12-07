using System.Collections.Generic;
using GameKit.Core;

namespace Rpg.Core
{
    public static class RpgItemJson
    {
        public const string ItemsItem = "items";

        public const string PriceItem = "price";
        public const string MaxStackItem = "maxStack";

        private const string _kind = "rpg items JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { ItemsItem };

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> EntryItemNames { get; } = new[]
        {
            ContentJsonParts.IdItem, ContentJsonParts.NameKeyItem, ContentJsonParts.DescriptionKeyItem, ContentJsonParts.IconIdItem,
            PriceItem, MaxStackItem, BattleJson.BattleItem,
        };

        public static IReadOnlyList<RpgItemSpec> Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
                SpecJsonReader.ReadUniqueList(fields, ItemsItem, EntryItemNames, ReadItem, i => i.Id, "item", MissingList.Empty));
        }

        private static RpgItemSpec ReadItem(ServerDataJson.Fields entry)
        {
            return new RpgItemSpec(
                SpecJsonReader.RequireText(entry, ContentJsonParts.IdItem),
                entry.ReadString(ContentJsonParts.NameKeyItem, null),
                entry.ReadString(ContentJsonParts.DescriptionKeyItem, null),
                entry.ReadString(ContentJsonParts.IconIdItem, null),
                entry.ReadInt(PriceItem, RpgItemSpec.DefaultPrice),
                entry.ReadInt(MaxStackItem, RpgItemSpec.DefaultMaxStack),
                BattleJson.ReadEffect(entry, BattleJson.BattleItem));
        }
    }
}
