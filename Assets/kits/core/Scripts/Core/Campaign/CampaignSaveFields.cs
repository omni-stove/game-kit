using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 部品も同じ文言の FormatException を投げるよう、読み方をここにまとめる。呼び出し側はどの部品が壊れていても同じに扱える。
    public static class CampaignSaveFields
    {
        public static object ReadValue(IReadOnlyDictionary<string, object> fields, string key)
        {
            if (fields == null)
            {
                throw new ArgumentNullException(nameof(fields));
            }

            if (!fields.TryGetValue(key, out var value))
            {
                throw new FormatException($"invalid save data: missing '{key}'");
            }

            return value;
        }

        public static string ReadString(IReadOnlyDictionary<string, object> fields, string key)
        {
            if (!(ReadValue(fields, key) is string value))
            {
                throw new FormatException($"invalid save data: '{key}' must be a string");
            }

            return value;
        }

        public static int ReadInt(IReadOnlyDictionary<string, object> fields, string key)
        {
            if (!(ReadValue(fields, key) is long value) || value < int.MinValue || value > int.MaxValue)
            {
                throw new FormatException($"invalid save data: '{key}' must be a 32-bit integer");
            }

            return (int)value;
        }

        public static IReadOnlyList<object> ReadArray(IReadOnlyDictionary<string, object> fields, string key)
        {
            if (!(ReadValue(fields, key) is List<object> items))
            {
                throw new FormatException($"invalid save data: '{key}' must be an array");
            }

            return items;
        }

        public static IReadOnlyList<IReadOnlyDictionary<string, object>> ReadObjects(IReadOnlyDictionary<string, object> fields, string key)
        {
            var items = ReadArray(fields, key);
            var objects = new List<IReadOnlyDictionary<string, object>>(items.Count);
            foreach (var item in items)
            {
                if (!(item is Dictionary<string, object> entry))
                {
                    throw new FormatException($"invalid save data: each of '{key}' must be an object");
                }

                objects.Add(entry);
            }

            return objects;
        }

        public static IReadOnlyList<string> ReadStrings(IReadOnlyDictionary<string, object> fields, string key)
        {
            var items = ReadArray(fields, key);
            var strings = new List<string>(items.Count);
            foreach (var item in items)
            {
                if (!(item is string text))
                {
                    throw new FormatException($"invalid save data: each of '{key}' must be a string");
                }

                strings.Add(text);
            }

            return strings;
        }

        public static void RejectUnknownKeys(IReadOnlyDictionary<string, object> fields, ICollection<string> known)
        {
            if (fields == null)
            {
                throw new ArgumentNullException(nameof(fields));
            }

            if (known == null)
            {
                throw new ArgumentNullException(nameof(known));
            }

            foreach (var key in fields.Keys)
            {
                if (!known.Contains(key))
                {
                    throw new FormatException($"invalid save data: unknown key '{key}'");
                }
            }
        }
    }
}
