using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class StoryFlags
    {
        public const int DefaultValue = 0;

        private readonly Dictionary<string, int> _values = new Dictionary<string, int>(StringComparer.Ordinal);

        public StoryFlags()
        {
        }

        public StoryFlags(IReadOnlyDictionary<string, int> values)
        {
            if (values == null)
            {
                throw new ArgumentNullException(nameof(values));
            }

            foreach (var pair in values)
            {
                var key = SpecLists.Id(pair.Key, nameof(values));
                if (_values.ContainsKey(key))
                {
                    throw new ArgumentException("values contains the flag '" + key + "' twice", nameof(values));
                }

                if (pair.Value != DefaultValue)
                {
                    _values.Add(key, pair.Value);
                }
            }
        }

        public int Count => _values.Count;

        // 保存の文字列が毎回同じになるよう、キーの順に並べて返す。
        public IReadOnlyList<string> Keys
        {
            get
            {
                var keys = new List<string>(_values.Keys);
                keys.Sort(StringComparer.Ordinal);
                return keys;
            }
        }

        public int Get(string key)
        {
            return _values.TryGetValue(SpecLists.Id(key, nameof(key)), out var value) ? value : DefaultValue;
        }

        public bool IsSet(string key)
        {
            return _values.ContainsKey(SpecLists.Id(key, nameof(key)));
        }

        // 既定値と同じ値は持たないのは、立てていないフラグと 0 に戻したフラグを保存でも比べるときでも同じに扱うため。
        public void Set(string key, int value)
        {
            var trimmed = SpecLists.Id(key, nameof(key));
            if (value == DefaultValue)
            {
                _values.Remove(trimmed);
            }
            else
            {
                _values[trimmed] = value;
            }
        }

        public void Clear()
        {
            _values.Clear();
        }

        public IReadOnlyDictionary<string, int> ToDictionary()
        {
            return new Dictionary<string, int>(_values, StringComparer.Ordinal);
        }
    }
}
