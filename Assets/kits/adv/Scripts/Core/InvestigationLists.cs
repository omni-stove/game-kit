using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Adv.Core
{
    // 調査の段階の中身は入れ子の一覧が多いので、写しと検査の断り方をここでそろえる。
    internal static class InvestigationLists
    {
        // 書かなければ空として扱う。
        public static IReadOnlyList<T> Copy<T>(IReadOnlyList<T> items, string paramName)
            where T : class
        {
            if (items == null)
            {
                return Array.Empty<T>();
            }

            var copy = new T[items.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                copy[i] = items[i] ?? throw new ArgumentException(paramName + " must not contain null", paramName);
            }

            return Array.AsReadOnly(copy);
        }

        public static IReadOnlyList<T> Unique<T>(IReadOnlyList<T> items, Func<T, string> idOf, string paramName)
            where T : class
        {
            return items == null ? Array.Empty<T>() : Array.AsReadOnly(SpecLists.UniqueById(items, idOf, paramName));
        }

        public static IReadOnlyList<string> UniqueIds(IReadOnlyList<string> ids, string paramName)
        {
            if (ids == null)
            {
                return Array.Empty<string>();
            }

            var copy = new string[ids.Count];
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < copy.Length; i++)
            {
                var id = SpecLists.Id(ids[i], paramName);
                if (!seen.Add(id))
                {
                    throw new ArgumentException(paramName + " contains the id '" + id + "' twice", paramName);
                }

                copy[i] = id;
            }

            return Array.AsReadOnly(copy);
        }

        // 見つからなければ null
        public static string UnknownComparison(IReadOnlyList<StoryFlagCondition> conditions, StoryFlagRules rules)
        {
            foreach (var condition in conditions)
            {
                if (!rules.HasComparison(condition.Comparison))
                {
                    return condition.Comparison;
                }
            }

            return null;
        }
    }
}
