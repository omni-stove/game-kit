using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Navigation;

namespace Rts.Core
{
    // 複数の JSON が共に使う欄の読み方。
    public static class RtsJson
    {
        public const string IdItem = SpecJsonReader.IdItem;
        public const string NameKeyItem = "nameKey";
        public const string VisualIdItem = "visualId";
        public const string CellItem = "cell";

        // 種類の一覧を読む。一覧を書かなければ既定の一覧を使う。空の一覧は、種類の無い内容で遊べないので断る。
        public static IdTable<T> ReadCatalog<T>(
            ServerDataJson.Fields fields,
            string arrayName,
            IReadOnlyList<string> itemNames,
            Func<ServerDataJson.Fields, T> read,
            Func<T, string> idOf,
            Func<IReadOnlyList<T>, IdTable<T>> create,
            IdTable<T> fallback)
            where T : class
        {
            var items = ReadUniqueList(fields, arrayName, IdItem, itemNames, read, idOf);
            if (items == null)
            {
                return fallback;
            }

            if (items.Count == 0)
            {
                throw fields.Rejected(fields.ItemPath(arrayName), arrayName + " must list at least one entry");
            }

            return create(items);
        }

        // 書かなければ null を返す。Id の重なりは、2 つ目の要素の idItem を場所として断る。
        public static List<T> ReadUniqueList<T>(
            ServerDataJson.Fields fields,
            string arrayName,
            string idItem,
            IReadOnlyList<string> itemNames,
            Func<ServerDataJson.Fields, T> read,
            Func<T, string> idOf)
        {
            return SpecJsonReader.ReadUniqueList(fields, arrayName, idItem, itemNames, read, idOf, "entry of " + arrayName, MissingList.UseDefault);
        }

        // { "x": .., "y": .. } でなく [x, y] で書かせるのは、置き場所を 1 行に並べて rows と見比べやすくするため。
        public static Cell ReadCell(ServerDataJson.Fields fields, string name)
        {
            var item = fields.ItemPath(name);
            var node = fields.Require(name);
            if (node.Kind != JsonNodeKind.Array || node.Elements.Count != 2)
            {
                throw fields.Invalid(item, node, "must be an array of 2 whole numbers (x, y), but is " + node.Describe());
            }

            return new Cell(fields.ToInt(item + "[0]", node.Elements[0]), fields.ToInt(item + "[1]", node.Elements[1]));
        }

        // 一覧に無い Id を断る文。どの一覧に何があるかを添え、作り手が綴りの誤りに気づけるようにする。
        public static string Unknown<T>(string id, IdTable<T> table)
            where T : class
        {
            return "'" + id + "' is not in the " + table.What + " (known: " + string.Join(", ", table.Ids) + ")";
        }
    }
}
