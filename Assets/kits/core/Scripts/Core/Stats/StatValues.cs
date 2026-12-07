using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // Spec が能力値の一覧を受け取るときの検査。引数名を JSON の項目名にそろえて投げ、読み込みの誤りがどの項目かを示せるようにする。
    public static class StatValues
    {
        private static readonly IReadOnlyList<StatValue> _none = Array.AsReadOnly(Array.Empty<StatValue>());

        // 同じ能力値を 2 度書くと、どちらが効くかを読み手が取り違えるので断る。
        public static IReadOnlyList<StatValue> Listed(IReadOnlyList<StatValue> stats, string paramName)
        {
            if (stats == null)
            {
                return _none;
            }

            return Array.AsReadOnly(SpecLists.UniqueById(stats, s => s.StatId, paramName));
        }

        public static StatValue Find(IReadOnlyList<StatValue> stats, string statId)
        {
            return stats == null ? null : SpecLists.FindById(stats, s => s.StatId, statId);
        }
    }
}
