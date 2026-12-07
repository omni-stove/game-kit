using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace GameKit.Core
{
    // ゲームが Id で足し替えられる種類 (命令の種類・段階の種類など) の組。どの組も Id の重なりと、読む側が使う項目名の取り合いを同じ断り方で止めるために 1 つにまとめる。
    public sealed class StoryTypeSet<T>
        where T : class
    {
        private readonly Dictionary<string, T> _types;
        private readonly Rules _rules;

        // what は誤りの文で種類を示す名前 (command type など)。reservedItems は組を読む側が自分で読む項目の名前で、種類が自分の項目に持つと断る。
        public StoryTypeSet(
            IReadOnlyList<T> types, Func<T, string> idOf, Func<T, IReadOnlyList<string>> itemNamesOf, string what, IReadOnlyList<string> reservedItems)
        {
            if (types == null)
            {
                throw new ArgumentNullException(nameof(types));
            }

            _rules = new Rules(idOf, itemNamesOf, what, reservedItems);
            _types = new Dictionary<string, T>(StringComparer.Ordinal);
            foreach (var type in types)
            {
                var id = _rules.Check(type, nameof(types));
                if (_types.ContainsKey(id))
                {
                    throw new ArgumentException("types contains the id '" + id + "' twice", nameof(types));
                }

                _types.Add(id, type);
            }

            Ids = SortedIds(_types.Keys);
        }

        private StoryTypeSet(Dictionary<string, T> types, Rules rules)
        {
            _types = types;
            _rules = rules;
            Ids = SortedIds(types.Keys);
        }

        // 序数順に並べる。足した順に依らず、誤りの文と画面で同じ並びにするため。
        public IReadOnlyList<string> Ids { get; }

        public string What => _rules.What;

        public IReadOnlyList<string> ReservedItems => _rules.ReservedItems;

        // 同じ Id を渡すと置き換える。キットが既定で持つ種類の意味をゲームが変えられるようにするため。
        public StoryTypeSet<T> With(T type)
        {
            var id = _rules.Check(type, nameof(type));
            var types = new Dictionary<string, T>(_types, StringComparer.Ordinal) { [id] = type };
            return new StoryTypeSet<T>(types, _rules);
        }

        public bool Has(string id)
        {
            return id != null && _types.ContainsKey(id);
        }

        // 無ければ null
        public T Find(string id)
        {
            return id != null && _types.TryGetValue(id, out var type) ? type : null;
        }

        private static ReadOnlyCollection<string> SortedIds(IEnumerable<string> ids)
        {
            var list = new List<string>(ids);
            list.Sort(StringComparer.Ordinal);
            return list.AsReadOnly();
        }

        private sealed class Rules
        {
            private readonly Func<T, string> _idOf;
            private readonly Func<T, IReadOnlyList<string>> _itemNamesOf;

            public Rules(Func<T, string> idOf, Func<T, IReadOnlyList<string>> itemNamesOf, string what, IReadOnlyList<string> reservedItems)
            {
                _idOf = idOf ?? throw new ArgumentNullException(nameof(idOf));
                _itemNamesOf = itemNamesOf ?? throw new ArgumentNullException(nameof(itemNamesOf));
                if (string.IsNullOrWhiteSpace(what))
                {
                    throw new ArgumentException("what must not be empty", nameof(what));
                }

                What = what;
                if (reservedItems == null)
                {
                    throw new ArgumentNullException(nameof(reservedItems));
                }

                var reserved = new string[reservedItems.Count];
                for (var i = 0; i < reserved.Length; i++)
                {
                    reserved[i] = !string.IsNullOrEmpty(reservedItems[i])
                        ? reservedItems[i]
                        : throw new ArgumentException("reservedItems must not contain an empty name", nameof(reservedItems));
                }

                ReservedItems = Array.AsReadOnly(reserved);
            }

            public string What { get; }

            public IReadOnlyList<string> ReservedItems { get; }

            // 種類の Id を返す。
            public string Check(T type, string paramName)
            {
                if (type == null)
                {
                    throw new ArgumentNullException(paramName);
                }

                var id = _idOf(type);
                SpecLists.Id(id, paramName);
                var itemNames = _itemNamesOf(type);
                if (itemNames == null)
                {
                    throw new ArgumentException("the " + What + " '" + id + "' has no item names", paramName);
                }

                foreach (var name in itemNames)
                {
                    foreach (var reserved in ReservedItems)
                    {
                        if (string.Equals(name, reserved, StringComparison.Ordinal))
                        {
                            throw new ArgumentException("the " + What + " '" + id + "' cannot have its own '" + name + "' item", paramName);
                        }
                    }
                }

                return id;
            }
        }
    }
}
