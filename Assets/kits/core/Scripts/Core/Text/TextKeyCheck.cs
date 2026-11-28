using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace GameKit.Core
{
    public sealed class TextKeyCheck
    {
        private TextKeyCheck(List<string> missing, List<string> unused)
        {
            Missing = new ReadOnlyCollection<string>(missing);
            Unused = new ReadOnlyCollection<string>(unused);
        }

        public IReadOnlyList<string> Missing { get; }

        public IReadOnlyList<string> Unused { get; }

        public bool IsClean => Missing.Count == 0 && Unused.Count == 0;

        public static TextKeyCheck Compare(IEnumerable<string> usedKeys, StringTable table)
        {
            if (table == null)
            {
                throw new ArgumentNullException(nameof(table));
            }

            return Compare(usedKeys, table.Keys);
        }

        // 結果を序数順に並べるのは、監査の出力やテストの期待値が入力の順で揺れないようにするため。
        public static TextKeyCheck Compare(IEnumerable<string> usedKeys, IEnumerable<string> tableKeys)
        {
            var used = ToSet(usedKeys, nameof(usedKeys));
            var inTable = ToSet(tableKeys, nameof(tableKeys));

            var missing = new List<string>();
            foreach (var key in used)
            {
                if (!inTable.Contains(key))
                {
                    missing.Add(key);
                }
            }

            var unused = new List<string>();
            foreach (var key in inTable)
            {
                if (!used.Contains(key))
                {
                    unused.Add(key);
                }
            }

            return new TextKeyCheck(missing, unused);
        }

        private static SortedSet<string> ToSet(IEnumerable<string> keys, string name)
        {
            if (keys == null)
            {
                throw new ArgumentNullException(name);
            }

            var set = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var key in keys)
            {
                if (key == null)
                {
                    throw new ArgumentException("keys must not contain null", name);
                }

                set.Add(key);
            }

            return set;
        }
    }
}
