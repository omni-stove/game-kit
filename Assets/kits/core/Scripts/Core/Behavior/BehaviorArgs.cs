using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 条件と行動の節に JSON から渡す調整値。扱い手を木ごとに作り直さずに、同じキーの扱い手を値だけ変えて使い回すために置く。
    public sealed class BehaviorArgs
    {
        private readonly Dictionary<string, BlackboardValue> _values = new Dictionary<string, BlackboardValue>(StringComparer.Ordinal);
        private readonly List<string> _keys = new List<string>();

        public BehaviorArgs(IEnumerable<KeyValuePair<string, BlackboardValue>> values)
        {
            if (values == null)
            {
                throw new ArgumentNullException(nameof(values));
            }

            foreach (var pair in values)
            {
                string key;
                try
                {
                    key = BlackboardLookup.Key(pair.Key);
                }
                catch (ArgumentException e)
                {
                    throw new ArgumentException("an args key must not be blank", nameof(values), e);
                }

                if (!pair.Value.IsSet)
                {
                    throw new ArgumentException("args '" + key + "' has no value", nameof(values));
                }

                if (_values.ContainsKey(key))
                {
                    throw new ArgumentException("args '" + key + "' is given more than once", nameof(values));
                }

                _values.Add(key, pair.Value);
                _keys.Add(key);
            }
        }

        public static BehaviorArgs Empty { get; } = new BehaviorArgs(Array.Empty<KeyValuePair<string, BlackboardValue>>());

        public int Count => _keys.Count;

        public IReadOnlyList<string> Keys => _keys;

        public bool Has(string key) => _values.ContainsKey(BlackboardLookup.Key(key));

        public bool TryGet(string key, out BlackboardValue value) => _values.TryGetValue(BlackboardLookup.Key(key), out value);

        public bool GetBool(string key, bool fallback) => BlackboardLookup.Bool(_values, key, fallback);

        public int GetInt(string key, int fallback) => BlackboardLookup.Int(_values, key, fallback);

        public float GetFloat(string key, float fallback) => BlackboardLookup.Float(_values, key, fallback);

        public string GetText(string key, string fallback) => BlackboardLookup.Text(_values, key, fallback);
    }
}
