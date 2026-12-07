using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GameKit.Core
{
    // セーブに書く StoryFlags の形を 1 つにそろえる。フラグのキーを名前に、値を数にした 1 つの JSON オブジェクトで書き、キーの順に並べる。
    // 読むときは、キーと値の組を並べた配列 ([{"key": ..., "value": ...}]) で書いていた前の形も受ける。
    public static class StoryFlagsJson
    {
        // 前の形の配列の 1 つ 1 つが持つ項目
        public const string KeyItem = "key";
        public const string ValueItem = "value";

        private static readonly char[] _nonIntegerMarks = { '.', 'e', 'E' };

        public static IReadOnlyList<string> LegacyItemNames { get; } = new[] { KeyItem, ValueItem };

        public static string ToJson(StoryFlags flags)
        {
            if (flags == null)
            {
                throw new ArgumentNullException(nameof(flags));
            }

            return ToJson(flags.ToDictionary());
        }

        public static string ToJson(IReadOnlyDictionary<string, int> flags)
        {
            return Append(new StringBuilder(), flags).ToString();
        }

        // 既定値 (0) のフラグは書かない。立てていないフラグと 0 に戻したフラグを、保存でも同じに扱うため。
        public static StringBuilder Append(StringBuilder builder, IReadOnlyDictionary<string, int> flags)
        {
            if (builder == null)
            {
                throw new ArgumentNullException(nameof(builder));
            }

            if (flags == null)
            {
                throw new ArgumentNullException(nameof(flags));
            }

            // 保存の文字列が毎回同じになるよう、キーの順に書く。
            var keys = new List<string>(flags.Keys);
            keys.Sort(StringComparer.Ordinal);
            builder.Append('{');
            var first = true;
            foreach (var key in keys)
            {
                var value = flags[key];
                if (value == StoryFlags.DefaultValue)
                {
                    continue;
                }

                if (!first)
                {
                    builder.Append(',');
                }

                first = false;
                SaveJson.AppendString(builder, key);
                builder.Append(':').Append(value.ToString(CultureInfo.InvariantCulture));
            }

            return builder.Append('}');
        }

        // 壊れたフラグは FormatException で断る。
        public static Dictionary<string, int> FromJson(string json)
        {
            if (json == null)
            {
                throw new ArgumentNullException(nameof(json));
            }

            return FromParsed(SaveJson.Parse(json));
        }

        // value は SaveJson.Parse で読んだフラグの値。壊れたフラグは FormatException で断る。
        public static Dictionary<string, int> FromParsed(object value)
        {
            var flags = new Dictionary<string, int>(StringComparer.Ordinal);
            switch (value)
            {
                case Dictionary<string, object> map:
                    foreach (var pair in map)
                    {
                        Add(flags, pair.Key, Whole(pair.Value), pair.Key);
                    }

                    return flags;
                case List<object> list:
                    for (var i = 0; i < list.Count; i++)
                    {
                        var at = ElementPath(i);
                        if (!(list[i] is Dictionary<string, object> entry))
                        {
                            throw Error(at, "must be an object");
                        }

                        RejectUnknown(entry.Keys, at);
                        if (!entry.TryGetValue(KeyItem, out var key) || !(key is string text))
                        {
                            throw Error(at + "." + KeyItem, "must be a string");
                        }

                        entry.TryGetValue(ValueItem, out var number);
                        Add(flags, text, Whole(number), at + "." + ValueItem);
                    }

                    return flags;
                default:
                    throw Error(string.Empty, "must be an object of flag values");
            }
        }

        // node は JsonParser か ServerDataJson で読んだフラグの値。壊れたフラグは FormatException で断る。
        public static Dictionary<string, int> FromNode(JsonNode node)
        {
            if (node == null)
            {
                throw new ArgumentNullException(nameof(node));
            }

            var flags = new Dictionary<string, int>(StringComparer.Ordinal);
            switch (node.Kind)
            {
                case JsonNodeKind.Object:
                    foreach (var member in node.Members)
                    {
                        Add(flags, member.Key, Whole(member.Value), member.Key);
                    }

                    return flags;
                case JsonNodeKind.Array:
                    for (var i = 0; i < node.Elements.Count; i++)
                    {
                        var at = ElementPath(i);
                        var entry = node.Elements[i];
                        if (entry.Kind != JsonNodeKind.Object)
                        {
                            throw Error(at, "must be an object");
                        }

                        JsonNode key = null;
                        JsonNode number = null;
                        var names = new List<string>(entry.Members.Count);
                        foreach (var member in entry.Members)
                        {
                            names.Add(member.Key);
                            if (member.Key == KeyItem)
                            {
                                key = member.Value;
                            }
                            else if (member.Key == ValueItem)
                            {
                                number = member.Value;
                            }
                        }

                        RejectUnknown(names, at);
                        if (key == null || key.Kind != JsonNodeKind.String)
                        {
                            throw Error(at + "." + KeyItem, "must be a string");
                        }

                        Add(flags, key.Text, number != null ? Whole(number) : null, at + "." + ValueItem);
                    }

                    return flags;
                default:
                    throw Error(string.Empty, "must be an object of flag values, but is " + node.Describe());
            }
        }

        // 前後の空白を除くと同じキーになる 2 つを、どちらか一方に黙って寄せないよう断る。
        private static void Add(Dictionary<string, int> flags, string rawKey, long? value, string at)
        {
            if (string.IsNullOrWhiteSpace(rawKey))
            {
                throw Error(at, "has a blank flag key");
            }

            var key = rawKey.Trim();
            if (flags.ContainsKey(key))
            {
                throw Error(at, "the flag '" + key + "' is listed twice");
            }

            if (!value.HasValue || value.Value < int.MinValue || value.Value > int.MaxValue)
            {
                throw Error(at, "the flag '" + key + "' must be a 32-bit integer");
            }

            flags.Add(key, (int)value.Value);
        }

        private static long? Whole(object value)
        {
            return value is long number ? number : (long?)null;
        }

        private static long? Whole(JsonNode node)
        {
            if (node.Kind != JsonNodeKind.Number || node.Text.IndexOfAny(_nonIntegerMarks) >= 0)
            {
                return null;
            }

            return long.TryParse(node.Text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var value) ? value : (long?)null;
        }

        private static void RejectUnknown(IEnumerable<string> names, string at)
        {
            foreach (var name in names)
            {
                if (name != KeyItem && name != ValueItem)
                {
                    throw Error(at, "has the unknown item '" + name + "'");
                }
            }
        }

        private static string ElementPath(int index)
        {
            return "[" + index.ToString(CultureInfo.InvariantCulture) + "]";
        }

        private static FormatException Error(string at, string problem)
        {
            return new FormatException("invalid flags" + (at.Length > 0 ? " at " + at : string.Empty) + ": " + problem);
        }
    }
}
