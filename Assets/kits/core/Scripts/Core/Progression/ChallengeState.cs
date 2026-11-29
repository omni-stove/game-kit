using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GameKit.Core
{
    // 数そのものは持たず、期間が始まったときのプロフィールの数 (Baseline) を持つ。数をプロフィールと 2 か所に持つと、保存と画面の数が食い違うため。
    public sealed class ChallengeEntry : IEquatable<ChallengeEntry>
    {
        public ChallengeEntry(string id, string period, int baseline, bool completed)
        {
            Id = SpecLists.Id(id, nameof(id));
            Period = SpecLists.Id(period, nameof(period));
            Baseline = SpecGuard.NonNegative(baseline, nameof(baseline));
            Completed = completed;
        }

        public string Id { get; }

        // ChallengePeriod.Key
        public string Period { get; }

        public int Baseline { get; }

        public bool Completed { get; }

        public ChallengeEntry WithCompleted()
        {
            return Completed ? this : new ChallengeEntry(Id, Period, Baseline, true);
        }

        public bool Equals(ChallengeEntry other)
        {
            return other != null
                && string.Equals(Id, other.Id, StringComparison.Ordinal)
                && string.Equals(Period, other.Period, StringComparison.Ordinal)
                && Baseline == other.Baseline
                && Completed == other.Completed;
        }

        public override bool Equals(object obj)
        {
            return obj is ChallengeEntry other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(StringComparer.Ordinal.GetHashCode(Id), StringComparer.Ordinal.GetHashCode(Period), Baseline, Completed);
        }

        public override string ToString()
        {
            return string.Format(
                CultureInfo.InvariantCulture, "{0}@{1} baseline={2}{3}", Id, Period, Baseline, Completed ? " completed" : string.Empty);
        }
    }

    public sealed class ChallengeState : IEquatable<ChallengeState>
    {
        public const int CurrentVersion = 1;

        public const int OldestReadableVersion = 1;

        private const string _versionKey = "version";
        private const string _challengesKey = "challenges";
        private const string _idKey = "id";
        private const string _periodKey = "period";
        private const string _baselineKey = "baseline";
        private const string _completedKey = "completed";

        private static readonly string[] _keys = { _versionKey, _challengesKey };
        private static readonly string[] _entryKeys = { _idKey, _periodKey, _baselineKey, _completedKey };

        public static readonly ChallengeState Empty = new ChallengeState(null);

        private readonly ChallengeEntry[] _entries;

        public ChallengeState(IReadOnlyList<ChallengeEntry> entries)
        {
            if (entries == null || entries.Count == 0)
            {
                _entries = Array.Empty<ChallengeEntry>();
                return;
            }

            _entries = new ChallengeEntry[entries.Count];
            for (var i = 0; i < _entries.Length; i++)
            {
                var entry = entries[i] ?? throw new ArgumentException("entries must not contain null", nameof(entries));
                if (Find(entry.Id, entry.Period, i) != null)
                {
                    throw new ArgumentException($"entries contains '{entry.Id}' for '{entry.Period}' twice", nameof(entries));
                }

                _entries[i] = entry;
            }
        }

        public int Version => CurrentVersion;

        public IReadOnlyList<ChallengeEntry> Entries => Array.AsReadOnly(_entries);

        public ChallengeEntry Find(string id, string period)
        {
            return Find(id, period, _entries.Length);
        }

        public string ToJson()
        {
            var builder = new StringBuilder();
            builder.Append('{');
            SaveJson.AppendString(builder, _versionKey);
            builder.Append(':').Append(Version.ToString(CultureInfo.InvariantCulture)).Append(',');
            SaveJson.AppendString(builder, _challengesKey);
            builder.Append(":[");
            for (var i = 0; i < _entries.Length; i++)
            {
                var entry = _entries[i];
                if (i > 0)
                {
                    builder.Append(',');
                }

                builder.Append('{');
                SaveJson.AppendString(builder, _idKey);
                builder.Append(':');
                SaveJson.AppendString(builder, entry.Id);
                builder.Append(',');
                SaveJson.AppendString(builder, _periodKey);
                builder.Append(':');
                SaveJson.AppendString(builder, entry.Period);
                builder.Append(',');
                SaveJson.AppendString(builder, _baselineKey);
                builder.Append(':').Append(entry.Baseline.ToString(CultureInfo.InvariantCulture)).Append(',');
                SaveJson.AppendString(builder, _completedKey);
                builder.Append(':').Append(entry.Completed ? "true" : "false");
                builder.Append('}');
            }

            builder.Append("]}");
            return builder.ToString();
        }

        public static ChallengeState FromJson(string json)
        {
            if (json == null)
            {
                throw new ArgumentNullException(nameof(json));
            }

            if (!(SaveJson.Parse(json) is Dictionary<string, object> root))
            {
                throw new FormatException("invalid challenge data: the root must be an object");
            }

            var version = ReadInt(root, _versionKey, _versionKey);
            if (version < OldestReadableVersion || version > CurrentVersion)
            {
                throw new FormatException(
                    $"unsupported challenge data version {version.ToString(CultureInfo.InvariantCulture)} "
                    + $"(expected {OldestReadableVersion.ToString(CultureInfo.InvariantCulture)} to {CurrentVersion.ToString(CultureInfo.InvariantCulture)})");
            }

            RejectUnknown(root, _keys, string.Empty);
            if (!root.TryGetValue(_challengesKey, out var value))
            {
                throw new FormatException($"invalid challenge data: missing '{_challengesKey}'");
            }

            if (!(value is List<object> items))
            {
                throw new FormatException($"invalid challenge data: '{_challengesKey}' must be an array");
            }

            var entries = new List<ChallengeEntry>(items.Count);
            for (var i = 0; i < items.Count; i++)
            {
                var path = _challengesKey + "[" + i.ToString(CultureInfo.InvariantCulture) + "]";
                if (!(items[i] is Dictionary<string, object> fields))
                {
                    throw new FormatException($"invalid challenge data: '{path}' must be an object");
                }

                RejectUnknown(fields, _entryKeys, path + ".");
                var id = ReadText(fields, _idKey, path + "." + _idKey);
                var period = ReadText(fields, _periodKey, path + "." + _periodKey);
                var baseline = ReadInt(fields, _baselineKey, path + "." + _baselineKey);
                var completed = ReadBool(fields, _completedKey, path + "." + _completedKey);
                try
                {
                    entries.Add(new ChallengeEntry(id, period, baseline, completed));
                }
                catch (ArgumentException e)
                {
                    throw new FormatException($"invalid challenge data: '{path}': {e.Message}", e);
                }
            }

            try
            {
                return new ChallengeState(entries);
            }
            catch (ArgumentException e)
            {
                // 値が組み立てられないのも、壊れたデータとして扱う。
                throw new FormatException("invalid challenge data: " + e.Message, e);
            }
        }

        public bool Equals(ChallengeState other)
        {
            if (other == null || other._entries.Length != _entries.Length)
            {
                return false;
            }

            for (var i = 0; i < _entries.Length; i++)
            {
                if (!_entries[i].Equals(other._entries[i]))
                {
                    return false;
                }
            }

            return true;
        }

        public override bool Equals(object obj)
        {
            return obj is ChallengeState other && Equals(other);
        }

        public override int GetHashCode()
        {
            var hash = new HashCode();
            foreach (var entry in _entries)
            {
                hash.Add(entry);
            }

            return hash.ToHashCode();
        }

        public override string ToString()
        {
            return "challenges=[" + string.Join(", ", (object[])_entries) + "]";
        }

        private ChallengeEntry Find(string id, string period, int count)
        {
            if (id == null || period == null)
            {
                return null;
            }

            for (var i = 0; i < count; i++)
            {
                var entry = _entries[i];
                if (string.Equals(entry.Id, id, StringComparison.Ordinal) && string.Equals(entry.Period, period, StringComparison.Ordinal))
                {
                    return entry;
                }
            }

            return null;
        }

        private static void RejectUnknown(Dictionary<string, object> fields, string[] known, string prefix)
        {
            foreach (var key in fields.Keys)
            {
                if (Array.IndexOf(known, key) < 0)
                {
                    throw new FormatException($"invalid challenge data: unknown key '{prefix}{key}'");
                }
            }
        }

        private static int ReadInt(Dictionary<string, object> fields, string key, string path)
        {
            if (!fields.TryGetValue(key, out var value))
            {
                throw new FormatException($"invalid challenge data: missing '{path}'");
            }

            if (!(value is long number) || number < int.MinValue || number > int.MaxValue)
            {
                throw new FormatException($"invalid challenge data: '{path}' must be a 32-bit integer");
            }

            return (int)number;
        }

        private static string ReadText(Dictionary<string, object> fields, string key, string path)
        {
            if (!fields.TryGetValue(key, out var value))
            {
                throw new FormatException($"invalid challenge data: missing '{path}'");
            }

            if (!(value is string text))
            {
                throw new FormatException($"invalid challenge data: '{path}' must be a string");
            }

            return text;
        }

        private static bool ReadBool(Dictionary<string, object> fields, string key, string path)
        {
            if (!fields.TryGetValue(key, out var value))
            {
                throw new FormatException($"invalid challenge data: missing '{path}'");
            }

            if (!(value is bool flag))
            {
                throw new FormatException($"invalid challenge data: '{path}' must be true or false");
            }

            return flag;
        }
    }
}
