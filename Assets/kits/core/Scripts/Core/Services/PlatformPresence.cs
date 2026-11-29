using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace GameKit.Core
{
    // 文そのものはプラットフォーム側の訳に任せ、キットは文のキーと差し込む値だけを持つ。
    public sealed class PlatformPresence : IEquatable<PlatformPresence>
    {
        private static readonly IReadOnlyDictionary<string, string> _noValues =
            new ReadOnlyDictionary<string, string>(new Dictionary<string, string>(StringComparer.Ordinal));

        public static PlatformPresence None { get; } = new PlatformPresence(null);

        public PlatformPresence(string statusKey, IReadOnlyDictionary<string, string> values = null)
        {
            StatusKey = SpecGuard.NameKey(statusKey);
            Values = Copy(values);

            // 文の無い状態に値だけ載せても誰にも見えないので、作るところで止める。
            if (StatusKey.Length == 0 && Values.Count > 0)
            {
                throw new ArgumentException("values need a statusKey to show in", nameof(values));
            }
        }

        public string StatusKey { get; }

        public IReadOnlyDictionary<string, string> Values { get; }

        public bool IsNone => StatusKey.Length == 0;

        public string ValueOf(string key)
        {
            return key != null && Values.TryGetValue(key, out var value) ? value : null;
        }

        public bool Equals(PlatformPresence other)
        {
            if (other == null || !string.Equals(StatusKey, other.StatusKey, StringComparison.Ordinal) || Values.Count != other.Values.Count)
            {
                return false;
            }

            foreach (var pair in Values)
            {
                if (!other.Values.TryGetValue(pair.Key, out var value) || !string.Equals(pair.Value, value, StringComparison.Ordinal))
                {
                    return false;
                }
            }

            return true;
        }

        public override bool Equals(object obj)
        {
            return obj is PlatformPresence other && Equals(other);
        }

        // 値は順序を持たないので、キーと数だけで散らす。
        public override int GetHashCode()
        {
            return HashCode.Combine(StatusKey, Values.Count);
        }

        public override string ToString()
        {
            return "presence=" + (IsNone ? "-" : StatusKey) + " values=" + Values.Count;
        }

        private static IReadOnlyDictionary<string, string> Copy(IReadOnlyDictionary<string, string> values)
        {
            if (values == null || values.Count == 0)
            {
                return _noValues;
            }

            var copy = new Dictionary<string, string>(values.Count, StringComparer.Ordinal);
            foreach (var pair in values)
            {
                var key = SpecLists.Id(pair.Key, nameof(values));
                if (pair.Value == null)
                {
                    throw new ArgumentException("values['" + key + "'] must not be null", nameof(values));
                }

                // 前後の空白だけ違うキーは同じ欄に書かれるので、片方が黙って消えないよう重なりとして断る。
                if (copy.ContainsKey(key))
                {
                    throw new ArgumentException("values contains the key '" + key + "' twice", nameof(values));
                }

                copy.Add(key, pair.Value);
            }

            return new ReadOnlyDictionary<string, string>(copy);
        }
    }
}
