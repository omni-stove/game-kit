using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Rpg.Core
{
    // 内容の Spec がステータスの一覧を受け取るときの検査。引数名を JSON の項目名にそろえて投げ、読み込みの誤りがどの項目かを示せるようにする。
    internal static class ContentGuard
    {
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
    }
}
