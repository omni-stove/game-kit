using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 長いシナリオでも持つ量が増え続けないよう、件数で切り、古いものから捨てる。
    public sealed class Backlog
    {
        private readonly BacklogEntry[] _entries;
        private int _next;

        public Backlog(int capacity = MessageSpec.DefaultBacklogCapacity)
        {
            _entries = new BacklogEntry[SpecGuard.AtLeast(capacity, 1, nameof(capacity))];
        }

        public event Action<BacklogEntry> Added;

        public int Capacity => _entries.Length;

        public int Count { get; private set; }

        // 新しい順に返すのは、バックログを開いたときに直前の台詞から遡って読めるようにするため。
        public IReadOnlyList<BacklogEntry> Entries
        {
            get
            {
                var list = new List<BacklogEntry>(Count);
                for (var i = 0; i < Count; i++)
                {
                    list.Add(this[i]);
                }

                return list.AsReadOnly();
            }
        }

        public BacklogEntry this[int index]
        {
            get
            {
                if (index < 0 || index >= Count)
                {
                    throw new ArgumentOutOfRangeException(nameof(index), index, "index must be less than the number of entries");
                }

                return _entries[((_next - 1 - index) % _entries.Length + _entries.Length) % _entries.Length];
            }
        }

        public BacklogEntry Add(string lineKey, string speakerKey = null)
        {
            var entry = new BacklogEntry(lineKey, speakerKey);
            _entries[_next] = entry;
            _next = (_next + 1) % _entries.Length;
            Count = Math.Min(Count + 1, _entries.Length);
            Added?.Invoke(entry);
            return entry;
        }

        public void Clear()
        {
            Array.Clear(_entries, 0, _entries.Length);
            _next = 0;
            Count = 0;
        }
    }
}
