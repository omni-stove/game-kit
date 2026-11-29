using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace GameKit.Core
{
    public sealed class TextKeyCheck
    {
        private static readonly string[] _noKeys = Array.Empty<string>();

        private TextKeyCheck(List<string> missing, List<string> missingPlural, List<string> unused)
        {
            Missing = new ReadOnlyCollection<string>(missing);
            MissingPlural = new ReadOnlyCollection<string>(missingPlural);
            Unused = new ReadOnlyCollection<string>(unused);
        }

        public IReadOnlyList<string> Missing { get; }

        // 複数形のキーのうち、表の言語が使う形 (key.one, key.few など) で表に無いもの。
        public IReadOnlyList<string> MissingPlural { get; }

        public IReadOnlyList<string> Unused { get; }

        public bool IsClean => Missing.Count == 0 && MissingPlural.Count == 0 && Unused.Count == 0;

        public static TextKeyCheck Compare(IEnumerable<string> usedKeys, StringTable table)
        {
            if (table == null)
            {
                throw new ArgumentNullException(nameof(table));
            }

            return Compare(usedKeys, table.Keys);
        }

        public static TextKeyCheck Compare(IEnumerable<string> usedKeys, IEnumerable<string> tableKeys)
        {
            return Compare(usedKeys, _noKeys, tableKeys, PluralRules.OtherOnly);
        }

        // 表の言語の規則で要る形を見るので、規則は表から取る。
        public static TextKeyCheck Compare(IEnumerable<string> usedKeys, IEnumerable<string> usedPluralKeys, StringTable table)
        {
            if (table == null)
            {
                throw new ArgumentNullException(nameof(table));
            }

            return Compare(usedKeys, usedPluralKeys, table.Keys, table.Rules.Plural);
        }

        // 結果を序数順に並べるのは、監査の出力やテストの期待値が入力の順で揺れないようにするため。
        // 言語が使わない形 (ja の key.one など) は画面に出ないので、表にあれば使われていないキーとして出す。
        public static TextKeyCheck Compare(
            IEnumerable<string> usedKeys,
            IEnumerable<string> usedPluralKeys,
            IEnumerable<string> tableKeys,
            PluralRules rules)
        {
            if (rules == null)
            {
                throw new ArgumentNullException(nameof(rules));
            }

            var used = ToSet(usedKeys, nameof(usedKeys));
            var plural = ToSet(usedPluralKeys, nameof(usedPluralKeys));
            var inTable = ToSet(tableKeys, nameof(tableKeys));

            var missing = new List<string>();
            foreach (var key in used)
            {
                if (!inTable.Contains(key))
                {
                    missing.Add(key);
                }
            }

            var pluralForms = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var key in plural)
            {
                foreach (var category in rules.Categories)
                {
                    pluralForms.Add(PluralRules.KeyOf(key, category));
                }
            }

            var missingPlural = new List<string>();
            foreach (var key in pluralForms)
            {
                if (!inTable.Contains(key))
                {
                    missingPlural.Add(key);
                }
            }

            var unused = new List<string>();
            foreach (var key in inTable)
            {
                if (!used.Contains(key) && !pluralForms.Contains(key))
                {
                    unused.Add(key);
                }
            }

            return new TextKeyCheck(missing, missingPlural, unused);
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
