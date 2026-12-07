using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // Id で引く種類の一覧。どの一覧も同じ断り方 (空・null・Id の重なり) と引き方をそろえるために 1 つにまとめる。
    public sealed class IdTable<T>
        where T : class
    {
        private readonly Dictionary<string, T> _byId = new Dictionary<string, T>(StringComparer.Ordinal);
        private readonly Func<T, string> _idOf;

        // what は誤りの文で「どの一覧か」を示す名前 (units・patterns など)。
        public IdTable(IReadOnlyList<T> items, Func<T, string> idOf, string what, bool allowEmpty)
            : this(items, idOf, what, allowEmpty, nameof(items))
        {
        }

        // 一覧を受け取った型の引数名で断ると、JSON の読み込みなどが誤りをどの項目かに結び付けられる。paramName はその名前。
        public IdTable(IReadOnlyList<T> items, Func<T, string> idOf, string what, bool allowEmpty, string paramName)
        {
            if (items == null)
            {
                throw new ArgumentNullException(nameof(items));
            }

            _idOf = idOf ?? throw new ArgumentNullException(nameof(idOf));
            if (string.IsNullOrWhiteSpace(what))
            {
                throw new ArgumentException("what must not be empty", nameof(what));
            }

            if (string.IsNullOrWhiteSpace(paramName))
            {
                throw new ArgumentException("paramName must not be empty", nameof(paramName));
            }

            What = what;
            if (items.Count == 0 && !allowEmpty)
            {
                throw new ArgumentException(what + " must list at least one entry", paramName);
            }

            var copy = SpecLists.UniqueById(
                items, item => idOf(item) ?? throw new ArgumentException(paramName + " has an entry without an id", paramName), paramName);
            var ids = new string[copy.Length];
            for (var i = 0; i < copy.Length; i++)
            {
                ids[i] = idOf(copy[i]);
                _byId.Add(ids[i], copy[i]);
            }

            Items = Array.AsReadOnly(copy);
            Ids = Array.AsReadOnly(ids);
        }

        public string What { get; }

        public IReadOnlyList<T> Items { get; }

        // Items と同じ順に並べる。
        public IReadOnlyList<string> Ids { get; }

        public int Count => Items.Count;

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
            if (item == null)
            {
                throw new ArgumentNullException(nameof(item));
            }

            return _idOf(item);
        }
    }
}
