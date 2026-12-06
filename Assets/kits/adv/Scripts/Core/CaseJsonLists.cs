using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Adv.Core
{
    // Id で引く一覧の JSON を読む手順。重なった Id を、一覧全体でなく 2 つ目の要素の id の場所で断るために置く。
    public static class CaseJsonLists
    {
        public const string IdItem = "id";

        // 書き忘れを空の一覧と取り違えないよう、一覧の項目は必ず書かせる。
        public static List<T> ReadUnique<T>(
            ServerDataJson.Fields fields, string arrayName, IReadOnlyList<string> known, Func<ServerDataJson.Fields, T> read, Func<T, string> idOf, string what)
        {
            if (fields == null)
            {
                throw new ArgumentNullException(nameof(fields));
            }

            if (idOf == null)
            {
                throw new ArgumentNullException(nameof(idOf));
            }

            fields.Require(arrayName);
            var list = SpecJsonReader.ReadList(fields, arrayName, known, read);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < list.Count; i++)
            {
                var id = idOf(list[i]);
                if (!ids.Add(id))
                {
                    throw fields.Rejected(fields.ElementPath(arrayName, i) + "." + IdItem, "id '" + id + "' is used by more than one " + what);
                }
            }

            return list;
        }
    }
}
