using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Rts.Core
{
    // 複数の JSON が共に使う欄の読み方。
    public static class RtsJson
    {
        public const string IdItem = "id";
        public const string NameKeyItem = "nameKey";
        public const string VisualIdItem = "visualId";
        public const string CellItem = "cell";

        // 種類の一覧を読む。一覧を書かなければ既定の一覧を使う。Id の重なりは、2 つ目の要素の id を場所として断る。
        public static Catalog<T> ReadCatalog<T>(
            ServerDataJson.Fields fields,
            string arrayName,
            IReadOnlyList<string> itemNames,
            Func<ServerDataJson.Fields, T> read,
            Func<T, string> idOf,
            Func<IReadOnlyList<T>, Catalog<T>> create,
            Catalog<T> fallback)
            where T : class
        {
            var items = SpecJsonReader.ReadList(fields, arrayName, itemNames, read);
            if (items == null)
            {
                return fallback;
            }

            if (items.Count == 0)
            {
                throw fields.Rejected(fields.ItemPath(arrayName), arrayName + " must list at least one entry");
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < items.Count; i++)
            {
                var id = idOf(items[i]);
                if (!ids.Add(id))
                {
                    throw fields.Rejected(fields.ElementPath(arrayName, i) + "." + IdItem, "id '" + id + "' is used by more than one entry of " + arrayName);
                }
            }

            return create(items);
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

        public static IReadOnlyList<string> IdsOf<T>(Catalog<T> catalog)
            where T : class
        {
            var ids = new string[catalog.All.Count];
            for (var i = 0; i < ids.Length; i++)
            {
                ids[i] = catalog.IdOf(catalog.All[i]);
            }

            return ids;
        }
    }
}
