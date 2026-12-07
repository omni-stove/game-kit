using System;
using System.Collections.Generic;
using System.Globalization;
using GameKit.Core;

namespace Rpg.Core
{
    // メニューの内容 (付けられる仲間・フィールドの道具・店・宿) を Resources/Rpg/menu.json から読む。
    // 内容の他のファイルを指す Id は読んだ Content と突き合わせ、誤りはファイルの名前と項目の場所を付けた TuningJsonException で断る。
    public static class MenuJson
    {
        public const string FileName = "menu";

        public const string WearersItem = "wearers";
        public const string ItemsItem = "items";
        public const string ShopsItem = "shops";
        public const string InnsItem = "inns";

        public const string MemberIdsItem = "memberIds";
        public const string TargetItem = "target";
        public const string HpItem = "hp";
        public const string MpItem = "mp";
        public const string CuresItem = "cures";
        public const string RevivesItem = "revives";
        public const string StockItem = "stock";
        public const string SellRateItem = "sellRate";
        public const string PriceItem = "price";

        private const string _kind = "rpg menu JSON";

        public static string ResourcePath => ContentFiles.Folder + "/" + FileName;

        public static IReadOnlyList<string> ItemNames { get; } = new[] { WearersItem, ItemsItem, ShopsItem, InnsItem };

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> WearerItemNames { get; } = new[] { ContentJsonParts.ItemIdItem, MemberIdsItem };

        public static IReadOnlyList<string> FieldItemNames { get; } = new[]
        {
            ContentJsonParts.ItemIdItem, TargetItem, HpItem, MpItem, CuresItem, RevivesItem,
        };

        public static IReadOnlyList<string> ShopItemNames { get; } = new[] { ContentJsonParts.IdItem, StockItem, ContentJsonParts.NameKeyItem, SellRateItem };

        public static IReadOnlyList<string> InnItemNames { get; } = new[] { ContentJsonParts.IdItem, ContentJsonParts.NameKeyItem, PriceItem };

        public static MenuSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var wearers = ReadUnique(fields, WearersItem, WearerItemNames, ReadWearers, w => w.ItemId, ContentJsonParts.ItemIdItem, "wearers entry");
                var items = ReadUnique(fields, ItemsItem, FieldItemNames, ReadFieldItem, i => i.ItemId, ContentJsonParts.ItemIdItem, "field item");
                var shops = ReadUnique(fields, ShopsItem, ShopItemNames, ReadShop, s => s.Id, ContentJsonParts.IdItem, "shop");
                var inns = ReadUnique(fields, InnsItem, InnItemNames, ReadInn, i => i.Id, ContentJsonParts.IdItem, "inn");
                return new MenuSpec(wearers, items, shops, inns);
            });
        }

        // 見つからないファイルは書いていないものとし、誰でも何でも付けられ、使える道具も店も宿も無い内容にする。
        public static MenuSpec Read(Content content, ContentSource source)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            if (!source.Found)
            {
                return MenuSpec.Empty;
            }

            var spec = Parse(source.Text, source.Name);
            var problem = FindReferenceProblem(content, spec, out var item);
            if (problem != null)
            {
                var name = ServerDataJson.SourceOf(source.Name, _kind);
                throw new TuningJsonException(name, item, _kind + " '" + name + "' item '" + item + "' is invalid: " + problem);
            }

            return spec;
        }

        private static List<T> ReadUnique<T>(
            ServerDataJson.Fields fields,
            string arrayName,
            IReadOnlyList<string> known,
            Func<ServerDataJson.Fields, T> read,
            Func<T, string> idOf,
            string idItem,
            string what)
        {
            var list = SpecJsonReader.ReadList(fields, arrayName, known, read) ?? new List<T>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < list.Count; i++)
            {
                var id = idOf(list[i]);
                if (!ids.Add(id))
                {
                    throw fields.Rejected(fields.ElementPath(arrayName, i) + "." + idItem, "id '" + id + "' is used by more than one " + what);
                }
            }

            return list;
        }

        // 付けられる仲間と品揃えは書き忘れると「誰も付けられない」「何も売らない」になるので、項目が無ければ断る。
        private static GearWearersSpec ReadWearers(ServerDataJson.Fields entry)
        {
            var itemId = SpecJsonReader.RequireText(entry, ContentJsonParts.ItemIdItem);
            entry.Require(MemberIdsItem);
            return new GearWearersSpec(itemId, SpecJsonReader.ReadStrings(entry, MemberIdsItem));
        }

        private static FieldItemSpec ReadFieldItem(ServerDataJson.Fields entry)
        {
            return new FieldItemSpec(
                SpecJsonReader.RequireText(entry, ContentJsonParts.ItemIdItem),
                entry.ReadEnum(TargetItem, FieldItemSpec.DefaultTarget),
                entry.ReadInt(HpItem, FieldItemSpec.DefaultHp),
                entry.ReadInt(MpItem, FieldItemSpec.DefaultMp),
                SpecJsonReader.ReadStrings(entry, CuresItem),
                entry.ReadBool(RevivesItem, FieldItemSpec.DefaultRevives));
        }

        private static ShopSpec ReadShop(ServerDataJson.Fields entry)
        {
            var id = SpecJsonReader.RequireText(entry, ContentJsonParts.IdItem);
            entry.Require(StockItem);
            return new ShopSpec(
                id,
                SpecJsonReader.ReadStrings(entry, StockItem),
                entry.ReadString(ContentJsonParts.NameKeyItem, null),
                entry.ReadFloat(SellRateItem, ShopSpec.DefaultSellRate));
        }

        private static InnSpec ReadInn(ServerDataJson.Fields entry)
        {
            return new InnSpec(
                SpecJsonReader.RequireText(entry, ContentJsonParts.IdItem),
                entry.ReadString(ContentJsonParts.NameKeyItem, null),
                entry.ReadInt(PriceItem, InnSpec.DefaultPrice));
        }

        private static string FindReferenceProblem(Content content, MenuSpec spec, out string item)
        {
            for (var i = 0; i < spec.Wearers.Count; i++)
            {
                var wearers = spec.Wearers[i];
                var at = At(WearersItem, i);
                if (content.FindGear(wearers.ItemId) == null)
                {
                    item = at + "." + ContentJsonParts.ItemIdItem;
                    return "uses the gear item '" + wearers.ItemId + "', which is not in the gear items";
                }

                for (var j = 0; j < wearers.MemberIds.Count; j++)
                {
                    if (content.FindMember(wearers.MemberIds[j]) == null)
                    {
                        item = At(at + "." + MemberIdsItem, j);
                        return "uses the member '" + wearers.MemberIds[j] + "', which is not in the members";
                    }
                }

                // 始めから付けている装備を外すと付け直せなくなるので、内容の食い違いとして断る。
                foreach (var member in content.Members)
                {
                    foreach (var equipped in member.Equipment)
                    {
                        if (string.Equals(equipped.ItemId, wearers.ItemId, StringComparison.Ordinal) && !wearers.Allows(member.Id))
                        {
                            item = at + "." + MemberIdsItem;
                            return "leaves out the member '" + member.Id + "', who starts wearing the gear item '" + wearers.ItemId + "'";
                        }
                    }
                }
            }

            for (var i = 0; i < spec.Items.Count; i++)
            {
                var itemId = spec.Items[i].ItemId;
                if (content.FindItem(itemId) == null)
                {
                    item = At(ItemsItem, i) + "." + ContentJsonParts.ItemIdItem;
                    return "uses the item '" + itemId + "', which is not in the items";
                }
            }

            for (var i = 0; i < spec.Shops.Count; i++)
            {
                var shop = spec.Shops[i];
                for (var j = 0; j < shop.Stock.Count; j++)
                {
                    var itemId = shop.Stock[j];
                    if (content.FindItem(itemId) == null && content.FindGear(itemId) == null)
                    {
                        item = At(At(ShopsItem, i) + "." + StockItem, j);
                        return "uses the item '" + itemId + "', which is in neither the items nor the gear items";
                    }
                }
            }

            item = null;
            return null;
        }

        private static string At(string arrayName, int index)
        {
            return arrayName + "[" + index.ToString(CultureInfo.InvariantCulture) + "]";
        }
    }
}
