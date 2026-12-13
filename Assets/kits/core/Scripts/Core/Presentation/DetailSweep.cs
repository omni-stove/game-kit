using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 一覧を前の回の続きから順に回し、1 回に調べる数を上限で止める。数の多い一覧でも、何回かに分けて全部に行き渡らせるため。
    public sealed class DetailSweep
    {
        private int _cursor;

        // 次の回に最初に調べる位置。
        public int Cursor => _cursor;

        // items を Cursor から順に visit へ渡し、limit 個を調べたか 1 周したら止めて、調べた数を返す。
        // visit が false を返した物は消えた物として一覧から外し、調べた数に入れない。外すときは末尾の物をその位置へ移し、一覧を詰め直さずに済ませる。
        public int Step<T>(IList<T> items, int limit, Func<T, bool> visit)
        {
            if (items == null)
            {
                throw new ArgumentNullException(nameof(items));
            }

            if (visit == null)
            {
                throw new ArgumentNullException(nameof(visit));
            }

            SpecGuard.AtLeast(limit, 1, nameof(limit));
            var visited = 0;
            var remaining = items.Count;
            while (visited < limit && remaining > 0 && items.Count > 0)
            {
                if (_cursor >= items.Count)
                {
                    _cursor = 0;
                }

                remaining--;
                if (visit(items[_cursor]))
                {
                    visited++;
                    _cursor++;
                    continue;
                }

                var end = items.Count - 1;
                items[_cursor] = items[end];
                items.RemoveAt(end);
            }

            if (_cursor >= items.Count)
            {
                _cursor = 0;
            }

            return visited;
        }

        // 一覧を作り直したときに、最初から回し直す。
        public void Reset()
        {
            _cursor = 0;
        }
    }
}
