using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace GameKit.Core
{
    // 時刻か道のりのどちらで並べるかを決めないのは、時間で進むゲームと進んだ距離で進むゲームの両方が同じ表を使えるようにするため。
    // 今の値を呼び手が渡すのは、刻みの誤差をどれだけ見込むかが進め方ごとに違うため。
    public sealed class SpawnSchedule<T>
    {
        private readonly ReadOnlyCollection<T> _entries;
        private readonly double[] _keys;

        public SpawnSchedule(IEnumerable<T> entries, Func<T, double> keyOf)
        {
            var ordered = StableOrder.By(entries, keyOf);
            _keys = new double[ordered.Count];
            for (var i = 0; i < ordered.Count; i++)
            {
                _keys[i] = keyOf(ordered[i]);
            }

            _entries = new ReadOnlyCollection<T>(ordered);
        }

        public IReadOnlyList<T> Entries => _entries;

        public int NextIndex { get; private set; }

        public bool Finished => NextIndex >= _entries.Count;

        public double KeyAt(int index)
        {
            if (index < 0 || index >= _keys.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index, "no entry with this index");
            }

            return _keys[index];
        }

        public bool TryNext(double reached, out T entry)
        {
            SpecGuard.Finite(reached, nameof(reached));
            if (NextIndex < _entries.Count && _keys[NextIndex] <= reached)
            {
                entry = _entries[NextIndex];
                NextIndex++;
                return true;
            }

            entry = default;
            return false;
        }

        public int TakeDue(double reached, ICollection<T> due)
        {
            if (due == null)
            {
                throw new ArgumentNullException(nameof(due));
            }

            var taken = 0;
            while (TryNext(reached, out var entry))
            {
                due.Add(entry);
                taken++;
            }

            return taken;
        }

        public void Restart()
        {
            NextIndex = 0;
        }
    }
}
