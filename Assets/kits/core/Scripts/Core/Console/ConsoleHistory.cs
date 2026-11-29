using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class ConsoleHistory
    {
        private readonly List<string> _entries = new List<string>();

        // _entries.Count なら、さかのぼっていない (打ちかけの行にいる)。
        private int _cursor;

        public ConsoleHistory(int limit = CommandConsoleSpec.DefaultHistoryLimit)
        {
            Limit = SpecGuard.NonNegative(limit, nameof(limit));
        }

        public int Limit { get; }

        // 古い順
        public IReadOnlyList<string> Entries => _entries.AsReadOnly();

        public void Add(string line)
        {
            if (line == null)
            {
                throw new ArgumentNullException(nameof(line));
            }

            var trimmed = line.Trim();

            // 同じ行を続けて打っても 1 つだけ残すのは、↑ で一つ前の別の行へすぐ戻れるようにするため。
            if (trimmed.Length > 0 && Limit > 0 && (_entries.Count == 0 || _entries[_entries.Count - 1] != trimmed))
            {
                _entries.Add(trimmed);
                if (_entries.Count > Limit)
                {
                    _entries.RemoveRange(0, _entries.Count - Limit);
                }
            }

            _cursor = _entries.Count;
        }

        // 一番古い行で止まる。履歴が無ければ null
        public string Older()
        {
            if (_entries.Count == 0)
            {
                return null;
            }

            if (_cursor > 0)
            {
                _cursor--;
            }

            return _entries[_cursor];
        }

        // 一番新しい行より先は、打ちかけの空の行に戻る。
        public string Newer()
        {
            if (_cursor >= _entries.Count - 1)
            {
                _cursor = _entries.Count;
                return string.Empty;
            }

            _cursor++;
            return _entries[_cursor];
        }

        public void Clear()
        {
            _entries.Clear();
            _cursor = 0;
        }
    }
}
