using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Rts.Core
{
    // Id で引く種類の一覧。陣営・資源・地形・ユニット・建物の一覧が同じ断り方 (空・null・Id の重なり) と引き方をそろえるために 1 つにまとめる。
    public sealed class Catalog<T>
        where T : class
    {
        private readonly Dictionary<string, T> _byId = new Dictionary<string, T>(StringComparer.Ordinal);
        private readonly Func<T, string> _idOf;

        public Catalog(IReadOnlyList<T> items, Func<T, string> idOf, string what)
        {
            if (items == null)
            {
                throw new ArgumentNullException(nameof(items));
            }

            _idOf = idOf ?? throw new ArgumentNullException(nameof(idOf));
            What = string.IsNullOrWhiteSpace(what) ? throw new ArgumentException("what must not be empty", nameof(what)) : what;
            if (items.Count == 0)
            {
                throw new ArgumentException(what + " must list at least one entry", nameof(items));
            }

            var copy = SpecLists.UniqueById(items, idOf, nameof(items));
            foreach (var item in copy)
            {
                _byId.Add(idOf(item), item);
            }

            All = Array.AsReadOnly(copy);
        }

        // 誤りの文で「どの一覧に無いか」を示す名前 (units・buildings など)。
        public string What { get; }

        public IReadOnlyList<T> All { get; }

        public bool Contains(string id)
        {
            return id != null && _byId.ContainsKey(id);
        }

        public T Find(string id)
        {
            if (id == null)
            {
                throw new ArgumentNullException(nameof(id));
            }

            if (!_byId.TryGetValue(id, out var item))
            {
                throw new ArgumentOutOfRangeException(nameof(id), id, "no entry with this id in the " + What);
            }

            return item;
        }

        public bool TryFind(string id, out T item)
        {
            if (id == null)
            {
                item = null;
                return false;
            }

            return _byId.TryGetValue(id, out item);
        }

        public string IdOf(T item)
        {
            return _idOf(item);
        }
    }
}
