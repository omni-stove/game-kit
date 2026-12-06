using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GameKit.Core
{
    // 既読は台詞の文でなくスクリプトの Id と命令の位置で覚える。同じ文言を別の場面で使っても、場面ごとに既読を分けるため。
    public sealed class StoryReadLog
    {
        public const int CurrentVersion = 1;

        public const int MaxReadPerScript = 1000000;

        public const string VersionKey = "version";
        public const string ScriptsKey = "scripts";
        public const string IdKey = "id";
        public const string RangesKey = "ranges";
        public const string FromKey = "from";
        public const string ToKey = "to";

        private static readonly string[] _keys = { VersionKey, ScriptsKey };
        private static readonly string[] _scriptKeys = { IdKey, RangesKey };
        private static readonly string[] _rangeKeys = { FromKey, ToKey };

        private readonly Dictionary<string, HashSet<int>> _read = new Dictionary<string, HashSet<int>>(StringComparer.Ordinal);

        public event Action Changed;

        public int Count
        {
            get
            {
                var count = 0;
                foreach (var indices in _read.Values)
                {
                    count += indices.Count;
                }

                return count;
            }
        }

        // 保存の文字列が毎回同じになるよう、Id の順に並べて返す。
        public IReadOnlyList<string> ScriptIds
        {
            get
            {
                var ids = new List<string>(_read.Keys);
                ids.Sort(StringComparer.Ordinal);
                return ids.AsReadOnly();
            }
        }

        public bool IsRead(string scriptId, int index)
        {
            return _read.TryGetValue(SpecLists.Id(scriptId, nameof(scriptId)), out var indices) && indices.Contains(index);
        }

        // 初めて読んだときだけ true を返す。
        public bool MarkRead(string scriptId, int index)
        {
            var id = SpecLists.Id(scriptId, nameof(scriptId));
            SpecGuard.NonNegative(index, nameof(index));
            if (!_read.TryGetValue(id, out var indices))
            {
                indices = new HashSet<int>();
                _read.Add(id, indices);
            }

            if (!indices.Add(index))
            {
                return false;
            }

            Changed?.Invoke();
            return true;
        }

        public void Clear()
        {
            if (_read.Count == 0)
            {
                return;
            }

            _read.Clear();
            Changed?.Invoke();
        }

        // 続けて読んだ位置を 1 つの範囲にまとめて書くのは、長いシナリオでも保存が命令の数ほど長くならないようにするため。
        public string ToJson()
        {
            var builder = new StringBuilder();
            var writer = new CampaignSaveWriter(builder);
            writer.Int(VersionKey, CurrentVersion);
            writer.BeginArray(ScriptsKey);
            foreach (var id in ScriptIds)
            {
                writer.BeginObject();
                writer.String(IdKey, id);
                writer.BeginArray(RangesKey);
                foreach (var range in Ranges(_read[id]))
                {
                    writer.BeginObject();
                    writer.Int(FromKey, range.Key);
                    writer.Int(ToKey, range.Value);
                    writer.EndObject();
                }

                writer.EndArray();
                writer.EndObject();
            }

            writer.EndArray();
            writer.Finish();
            return builder.ToString();
        }

        // 壊れたデータは FormatException で断り、今の記録を変えない。
        public static StoryReadLog FromJson(string json)
        {
            if (json == null)
            {
                throw new ArgumentNullException(nameof(json));
            }

            if (!(SaveJson.Parse(json) is Dictionary<string, object> root))
            {
                throw new FormatException("invalid save data: the root must be an object");
            }

            var version = CampaignSaveFields.ReadInt(root, VersionKey);
            if (version != CurrentVersion)
            {
                throw new FormatException(
                    $"unsupported read log version {version.ToString(CultureInfo.InvariantCulture)} (expected {CurrentVersion.ToString(CultureInfo.InvariantCulture)})");
            }

            CampaignSaveFields.RejectUnknownKeys(root, _keys);
            var log = new StoryReadLog();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var script in CampaignSaveFields.ReadObjects(root, ScriptsKey))
            {
                CampaignSaveFields.RejectUnknownKeys(script, _scriptKeys);
                var id = CampaignSaveFields.ReadString(script, IdKey);
                if (string.IsNullOrWhiteSpace(id) || !string.Equals(id, id.Trim(), StringComparison.Ordinal))
                {
                    throw new FormatException($"invalid save data: '{IdKey}' must be a trimmed, non-empty script id");
                }

                if (!seen.Add(id))
                {
                    throw new FormatException($"invalid save data: the script '{id}' is written twice");
                }

                var indices = new HashSet<int>();
                foreach (var range in CampaignSaveFields.ReadObjects(script, RangesKey))
                {
                    CampaignSaveFields.RejectUnknownKeys(range, _rangeKeys);
                    var from = CampaignSaveFields.ReadInt(range, FromKey);
                    var to = CampaignSaveFields.ReadInt(range, ToKey);
                    if (from < 0 || to < from)
                    {
                        throw new FormatException(
                            $"invalid save data: the range {from.ToString(CultureInfo.InvariantCulture)}-{to.ToString(CultureInfo.InvariantCulture)} of '{id}' must not be negative or reversed");
                    }

                    // 壊れた範囲 (0 から int の端まで など) で読み込みが記憶を使い切らないよう、数に上限を置く。
                    if ((long)to - from + 1 + indices.Count > MaxReadPerScript)
                    {
                        throw new FormatException(
                            $"invalid save data: '{id}' has more than {MaxReadPerScript.ToString(CultureInfo.InvariantCulture)} read commands");
                    }

                    for (var index = from; index <= to && index >= 0; index++)
                    {
                        indices.Add(index);
                    }
                }

                if (indices.Count > 0)
                {
                    log._read.Add(id, indices);
                }
            }

            return log;
        }

        // 保存から戻した記録で今の記録を置き換える。
        public void Restore(StoryReadLog saved)
        {
            if (saved == null)
            {
                throw new ArgumentNullException(nameof(saved));
            }

            _read.Clear();
            foreach (var pair in saved._read)
            {
                _read.Add(pair.Key, new HashSet<int>(pair.Value));
            }

            Changed?.Invoke();
        }

        private static List<KeyValuePair<int, int>> Ranges(HashSet<int> indices)
        {
            var sorted = new List<int>(indices);
            sorted.Sort();
            var ranges = new List<KeyValuePair<int, int>>();
            for (var i = 0; i < sorted.Count; i++)
            {
                var from = sorted[i];
                while (i + 1 < sorted.Count && sorted[i + 1] == sorted[i] + 1)
                {
                    i++;
                }

                ranges.Add(new KeyValuePair<int, int>(from, sorted[i]));
            }

            return ranges;
        }
    }
}
