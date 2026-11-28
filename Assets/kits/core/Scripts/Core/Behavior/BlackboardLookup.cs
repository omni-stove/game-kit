using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    internal static class BlackboardLookup
    {
        public static string Key(string key)
        {
            if (key == null)
            {
                throw new ArgumentNullException(nameof(key));
            }

            if (key.Trim().Length == 0)
            {
                throw new ArgumentException("key must not be blank", nameof(key));
            }

            return key;
        }

        public static bool Bool(IReadOnlyDictionary<string, BlackboardValue> values, string key, bool fallback)
        {
            return values.TryGetValue(Key(key), out var value) ? Read(key, value, BlackboardValueKind.Bool).AsBool() : fallback;
        }

        public static int Int(IReadOnlyDictionary<string, BlackboardValue> values, string key, int fallback)
        {
            return values.TryGetValue(Key(key), out var value) ? Read(key, value, BlackboardValueKind.Int).AsInt() : fallback;
        }

        public static float Float(IReadOnlyDictionary<string, BlackboardValue> values, string key, float fallback)
        {
            return values.TryGetValue(Key(key), out var value) ? Read(key, value, BlackboardValueKind.Float).AsFloat() : fallback;
        }

        public static string Text(IReadOnlyDictionary<string, BlackboardValue> values, string key, string fallback)
        {
            return values.TryGetValue(Key(key), out var value) ? Read(key, value, BlackboardValueKind.Text).AsText() : fallback;
        }

        // 型の違う値を既定値で黙って埋めると、書き手の取り違えが条件の誤判定として隠れるので、キーを添えて断る。
        private static BlackboardValue Read(string key, BlackboardValue value, BlackboardValueKind wanted)
        {
            var widens = wanted == BlackboardValueKind.Float && value.Kind == BlackboardValueKind.Int;
            if (value.Kind != wanted && !widens)
            {
                throw new InvalidOperationException("'" + key + "' holds " + value.Kind + ", not " + wanted);
            }

            return value;
        }
    }
}
