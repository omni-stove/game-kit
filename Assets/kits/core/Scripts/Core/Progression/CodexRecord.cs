using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GameKit.Core
{
    // 段階は並びの番号でなく Id で持つ。番号で持つと、ゲームが段階を間に足したときに保存の意味がずれるため。
    public sealed class CodexMark : IEquatable<CodexMark>
    {
        public CodexMark(string id, string stage)
        {
            Id = SpecLists.Id(id, nameof(id));
            Stage = SpecLists.Id(stage, nameof(stage));
        }

        public string Id { get; }

        public string Stage { get; }

        public bool Equals(CodexMark other)
        {
            return other != null
                && string.Equals(Id, other.Id, StringComparison.Ordinal)
                && string.Equals(Stage, other.Stage, StringComparison.Ordinal);
        }

        public override bool Equals(object obj)
        {
            return obj is CodexMark other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(StringComparer.Ordinal.GetHashCode(Id), StringComparer.Ordinal.GetHashCode(Stage));
        }

        public override string ToString()
        {
            return Id + "@" + Stage;
        }
    }

    public sealed class CodexRecord : IEquatable<CodexRecord>
    {
        public const int CurrentVersion = 1;

        public const int OldestReadableVersion = 1;

        private const string _versionKey = "version";
        private const string _entriesKey = "entries";
        private const string _idKey = "id";
        private const string _stageKey = "stage";

        private static readonly string[] _keys = { _versionKey, _entriesKey };
        private static readonly string[] _markKeys = { _idKey, _stageKey };

        public static readonly CodexRecord Empty = new CodexRecord(null);

        private readonly CodexMark[] _marks;

        public CodexRecord(IReadOnlyList<CodexMark> marks)
        {
            if (marks == null || marks.Count == 0)
            {
                _marks = Array.Empty<CodexMark>();
                return;
            }

            _marks = new CodexMark[marks.Count];
            for (var i = 0; i < _marks.Length; i++)
            {
                var mark = marks[i] ?? throw new ArgumentException("marks must not contain null", nameof(marks));
                if (IndexOf(mark.Id, i) >= 0)
                {
                    throw new ArgumentException($"marks contains '{mark.Id}' twice", nameof(marks));
                }

                _marks[i] = mark;
            }
        }

        public IReadOnlyList<CodexMark> Marks => Array.AsReadOnly(_marks);

        public string StageOf(string id)
        {
            var index = IndexOf(id, _marks.Length);
            return index < 0 ? null : _marks[index].Stage;
        }

        // 段階が上がったか下がったかは定義の並びを知る CodexTracker が決めるので、ここは書き換えるだけにする。
        public CodexRecord WithStage(string id, string stage)
        {
            var mark = new CodexMark(id, stage);
            var index = IndexOf(mark.Id, _marks.Length);
            if (index >= 0 && _marks[index].Equals(mark))
            {
                return this;
            }

            CodexMark[] next;
            if (index < 0)
            {
                next = new CodexMark[_marks.Length + 1];
                Array.Copy(_marks, next, _marks.Length);
                next[_marks.Length] = mark;
            }
            else
            {
                next = (CodexMark[])_marks.Clone();
                next[index] = mark;
            }

            return new CodexRecord(next);
        }

        public string ToJson()
        {
            var builder = new StringBuilder();
            builder.Append('{');
            SaveJson.AppendString(builder, _versionKey);
            builder.Append(':').Append(CurrentVersion.ToString(CultureInfo.InvariantCulture)).Append(',');
            SaveJson.AppendString(builder, _entriesKey);
            builder.Append(":[");
            for (var i = 0; i < _marks.Length; i++)
            {
                var mark = _marks[i];
                if (i > 0)
                {
                    builder.Append(',');
                }

                builder.Append('{');
                SaveJson.AppendString(builder, _idKey);
                builder.Append(':');
                SaveJson.AppendString(builder, mark.Id);
                builder.Append(',');
                SaveJson.AppendString(builder, _stageKey);
                builder.Append(':');
                SaveJson.AppendString(builder, mark.Stage);
                builder.Append('}');
            }

            builder.Append("]}");
            return builder.ToString();
        }

        public static CodexRecord FromJson(string json)
        {
            if (json == null)
            {
                throw new ArgumentNullException(nameof(json));
            }

            if (!(SaveJson.Parse(json) is Dictionary<string, object> root))
            {
                throw new FormatException("invalid codex data: the root must be an object");
            }

            var version = ReadInt(root, _versionKey, _versionKey);
            if (version < OldestReadableVersion || version > CurrentVersion)
            {
                throw new FormatException(
                    $"unsupported codex data version {version.ToString(CultureInfo.InvariantCulture)} "
                    + $"(expected {OldestReadableVersion.ToString(CultureInfo.InvariantCulture)} to {CurrentVersion.ToString(CultureInfo.InvariantCulture)})");
            }

            RejectUnknown(root, _keys, string.Empty);
            if (!root.TryGetValue(_entriesKey, out var value))
            {
                throw new FormatException($"invalid codex data: missing '{_entriesKey}'");
            }

            if (!(value is List<object> items))
            {
                throw new FormatException($"invalid codex data: '{_entriesKey}' must be an array");
            }

            var marks = new List<CodexMark>(items.Count);
            for (var i = 0; i < items.Count; i++)
            {
                var path = _entriesKey + "[" + i.ToString(CultureInfo.InvariantCulture) + "]";
                if (!(items[i] is Dictionary<string, object> fields))
                {
                    throw new FormatException($"invalid codex data: '{path}' must be an object");
                }

                RejectUnknown(fields, _markKeys, path + ".");
                var id = ReadText(fields, _idKey, path + "." + _idKey);
                var stage = ReadText(fields, _stageKey, path + "." + _stageKey);
                try
                {
                    marks.Add(new CodexMark(id, stage));
                }
                catch (ArgumentException e)
                {
                    throw new FormatException($"invalid codex data: '{path}': {e.Message}", e);
                }
            }

            try
            {
                return new CodexRecord(marks);
            }
            catch (ArgumentException e)
            {
                // 値が組み立てられないのも、壊れたデータとして扱う。
                throw new FormatException("invalid codex data: " + e.Message, e);
            }
        }

        public bool Equals(CodexRecord other)
        {
            if (other == null || other._marks.Length != _marks.Length)
            {
                return false;
            }

            for (var i = 0; i < _marks.Length; i++)
            {
                if (!_marks[i].Equals(other._marks[i]))
                {
                    return false;
                }
            }

            return true;
        }

        public override bool Equals(object obj)
        {
            return obj is CodexRecord other && Equals(other);
        }

        public override int GetHashCode()
        {
            var hash = new HashCode();
            foreach (var mark in _marks)
            {
                hash.Add(mark);
            }

            return hash.ToHashCode();
        }

        public override string ToString()
        {
            return "codex=[" + string.Join(", ", (object[])_marks) + "]";
        }

        private int IndexOf(string id, int count)
        {
            if (id == null)
            {
                return -1;
            }

            for (var i = 0; i < count; i++)
            {
                if (string.Equals(_marks[i].Id, id, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return -1;
        }

        private static void RejectUnknown(Dictionary<string, object> fields, string[] known, string prefix)
        {
            foreach (var key in fields.Keys)
            {
                if (Array.IndexOf(known, key) < 0)
                {
                    throw new FormatException($"invalid codex data: unknown key '{prefix}{key}'");
                }
            }
        }

        private static int ReadInt(Dictionary<string, object> fields, string key, string path)
        {
            if (!fields.TryGetValue(key, out var value))
            {
                throw new FormatException($"invalid codex data: missing '{path}'");
            }

            if (!(value is long number) || number < int.MinValue || number > int.MaxValue)
            {
                throw new FormatException($"invalid codex data: '{path}' must be a 32-bit integer");
            }

            return (int)number;
        }

        private static string ReadText(Dictionary<string, object> fields, string key, string path)
        {
            if (!fields.TryGetValue(key, out var value))
            {
                throw new FormatException($"invalid codex data: missing '{path}'");
            }

            if (!(value is string text))
            {
                throw new FormatException($"invalid codex data: '{path}' must be a string");
            }

            return text;
        }
    }
}
