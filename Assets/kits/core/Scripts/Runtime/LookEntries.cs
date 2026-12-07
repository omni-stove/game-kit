using System;
using System.Collections.Generic;
using Object = UnityEngine.Object;

namespace GameKit.Runtime
{
    public static class LookEntries
    {
        // 空の Id・入っていない Id・アセットの欄が空の行は null を返し、呼ぶ側に共通の差し替えか仮の形を選ばせる。
        // 同じ Id の行が並ぶときは、アセットの入った最初の行を使う。
        public static T Find<T>(IReadOnlyList<LookEntry<T>> entries, string id)
            where T : Object
        {
            if (string.IsNullOrEmpty(id) || entries == null)
            {
                return null;
            }

            for (var i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                if (entry != null && entry.Asset.IsSet && string.Equals(entry.Id, id, StringComparison.Ordinal))
                {
                    return entry.Asset.Asset;
                }
            }

            return null;
        }
    }
}
