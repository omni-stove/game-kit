using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Rpg.Core
{
    // 内容の Spec が一覧を受け取るときの検査。引数名を JSON の項目名にそろえて投げ、読み込みの誤りがどの項目かを示せるようにする。
    internal static class ContentGuard
    {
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
                copy[i] = SpecLists.Id(ids[i], paramName);
                if (!seen.Add(copy[i]) && !allowRepeats)
                {
                    throw new ArgumentException(paramName + " contains the id '" + copy[i] + "' twice", paramName);
                }
            }

            return Array.AsReadOnly(copy);
        }

        // 同じステータスを 2 度書くと、どちらが効くかを読み手が取り違えるので断る。
        public static IReadOnlyList<StatValue> Stats(IReadOnlyList<StatValue> stats, string paramName)
        {
            if (stats == null)
            {
                return Array.AsReadOnly(Array.Empty<StatValue>());
            }

            return Array.AsReadOnly(SpecLists.UniqueById(stats, s => s.StatId, paramName));
        }

        public static StatValue FindStat(IReadOnlyList<StatValue> stats, string statId)
        {
            return SpecLists.FindById(stats, s => s.StatId, statId);
        }

        public static IReadOnlyList<T> List<T>(IReadOnlyList<T> items, string paramName)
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
    }
}
