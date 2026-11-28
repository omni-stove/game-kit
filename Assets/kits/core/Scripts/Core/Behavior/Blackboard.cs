using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class Blackboard
    {
        private readonly Dictionary<string, BlackboardValue> _values = new Dictionary<string, BlackboardValue>(StringComparer.Ordinal);

        public int Count => _values.Count;

        public IEnumerable<string> Keys => _values.Keys;

        public bool Has(string key) => _values.ContainsKey(BlackboardLookup.Key(key));

        public bool TryGet(string key, out BlackboardValue value) => _values.TryGetValue(BlackboardLookup.Key(key), out value);

        public void Set(string key, BlackboardValue value)
        {
            BlackboardLookup.Key(key);
            if (!value.IsSet)
            {
                throw new ArgumentException("value must be set; use Remove to clear a key", nameof(value));
            }

            _values[key] = value;
        }

        public void SetBool(string key, bool value) => Set(key, BlackboardValue.FromBool(value));

        public void SetInt(string key, int value) => Set(key, BlackboardValue.FromInt(value));

        public void SetFloat(string key, float value) => Set(key, BlackboardValue.FromFloat(value));

        public void SetText(string key, string value) => Set(key, BlackboardValue.FromText(value));

        public bool GetBool(string key, bool fallback) => BlackboardLookup.Bool(_values, key, fallback);

        public int GetInt(string key, int fallback) => BlackboardLookup.Int(_values, key, fallback);

        public float GetFloat(string key, float fallback) => BlackboardLookup.Float(_values, key, fallback);

        public string GetText(string key, string fallback) => BlackboardLookup.Text(_values, key, fallback);

        public bool Remove(string key) => _values.Remove(BlackboardLookup.Key(key));

        public void Clear() => _values.Clear();
    }
}
