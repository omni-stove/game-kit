using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 周回の始まりに開いていた解放を写して持つ。周回の途中で解放が増えても、同じ周回の部屋と報酬の出方を変えないため。
    public sealed class RunUnlockSet
    {
        private readonly HashSet<string> _set;

        public RunUnlockSet(IEnumerable<string> ids)
        {
            if (ids == null)
            {
                throw new ArgumentNullException(nameof(ids));
            }

            _set = new HashSet<string>(StringComparer.Ordinal);
            var list = new List<string>();
            foreach (var id in ids)
            {
                var trimmed = SpecLists.Id(id, nameof(ids));
                if (_set.Add(trimmed))
                {
                    list.Add(trimmed);
                }
            }

            // 渡した順で保存の文が変わらないよう、順を Id でそろえる。
            list.Sort(StringComparer.Ordinal);
            Ids = list.AsReadOnly();
        }

        public static RunUnlockSet Empty { get; } = new RunUnlockSet(Array.Empty<string>());

        public IReadOnlyList<string> Ids { get; }

        public bool Contains(string id)
        {
            return id != null && _set.Contains(id);
        }
    }
}
