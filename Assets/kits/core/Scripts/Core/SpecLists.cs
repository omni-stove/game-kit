using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // Id で引く一覧の検査。綴りの違う同じ Id を読み込みで止めるため、空・重なり・null をここでそろえて断る。
    public static class SpecLists
    {
        public static string Id(string id, string paramName)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException(paramName + " must not be empty", paramName);
            }

            return id.Trim();
        }

        // 書かなければ空として扱う。Id は前後の空白を落として写す。
        public static IReadOnlyList<string> UniqueIds(IReadOnlyList<string> ids, string paramName)
        {
            return Ids(ids, false, paramName);
        }

        // 同じ Id を何度でも並べてよい一覧 (同じ敵を 2 体出す群れなど) は allowRepeats を true にする。
        public static IReadOnlyList<string> Ids(IReadOnlyList<string> ids, bool allowRepeats, string paramName)
        {
            if (ids == null)
            {
                return Array.AsReadOnly(Array.Empty<string>());
            }

            var copy = new string[ids.Count];
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < copy.Length; i++)
            {
                copy[i] = Id(ids[i], paramName);
                if (!seen.Add(copy[i]) && !allowRepeats)
                {
                    throw new ArgumentException(paramName + " contains the id '" + copy[i] + "' twice", paramName);
                }
            }

            return Array.AsReadOnly(copy);
        }

        // 書かなければ空として扱う。
        public static IReadOnlyList<T> Copy<T>(IReadOnlyList<T> items, string paramName)
            where T : class
        {
            if (items == null)
            {
                return Array.AsReadOnly(Array.Empty<T>());
            }

            var copy = new T[items.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                copy[i] = items[i] ?? throw new ArgumentException(paramName + " must not contain null", paramName);
            }

            return Array.AsReadOnly(copy);
        }

        public static T[] UniqueById<T>(IReadOnlyList<T> items, Func<T, string> idOf, string paramName)
            where T : class
        {
            var copy = new T[items.Count];
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < copy.Length; i++)
            {
                var item = items[i] ?? throw new ArgumentException(paramName + " must not contain null", paramName);
                var id = idOf(item);
                if (!seen.Add(id))
                {
                    throw new ArgumentException(paramName + " contains the id '" + id + "' twice", paramName);
                }

                copy[i] = item;
            }

            return copy;
        }

        public static T FindById<T>(IReadOnlyList<T> items, Func<T, string> idOf, string id)
            where T : class
        {
            if (id == null)
            {
                return null;
            }

            foreach (var item in items)
            {
                if (string.Equals(idOf(item), id, StringComparison.Ordinal))
                {
                    return item;
                }
            }

            return null;
        }
    }
}
