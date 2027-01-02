using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GameKit.Core
{
    // 古い版のセーブを、版を 1 つずつ上げる手順に順に通して今の版の中身にする。読んだだけでは書き戻さず、次に保存したときに今の形になる。
    // 新しすぎる版は断るだけにして、古いゲームが新しいセーブを上書きしたり消したりしないようにする。
    public sealed class SaveMigration
    {
        public const string DefaultVersionKey = "version";

        private readonly SaveMigrationStep[] _steps;

        public SaveMigration(int currentVersion)
            : this(DefaultVersionKey, currentVersion, Array.Empty<SaveMigrationStep>())
        {
        }

        public SaveMigration(int currentVersion, IEnumerable<SaveMigrationStep> steps)
            : this(DefaultVersionKey, currentVersion, steps)
        {
        }

        // 手順の抜けは読むときまで待たず、作るときに断る。抜けたまま出すと、その版のセーブだけが遊ぶ人の手元で初めて読めなくなるため。
        public SaveMigration(string versionKey, int currentVersion, IEnumerable<SaveMigrationStep> steps)
        {
            if (string.IsNullOrWhiteSpace(versionKey))
            {
                throw new ArgumentException("the version key must not be blank", nameof(versionKey));
            }

            if (currentVersion < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(currentVersion), currentVersion, "the current version must not be negative");
            }

            if (steps == null)
            {
                throw new ArgumentNullException(nameof(steps));
            }

            var sorted = new List<SaveMigrationStep>();
            foreach (var step in steps)
            {
                sorted.Add(step ?? throw new ArgumentException("steps must not contain null", nameof(steps)));
            }

            sorted.Sort((a, b) => a.FromVersion.CompareTo(b.FromVersion));
            for (var i = 0; i < sorted.Count; i++)
            {
                var from = sorted[i].FromVersion;
                if (from >= currentVersion)
                {
                    throw new ArgumentException(
                        "the step from version " + Text(from) + " goes beyond the current version " + Text(currentVersion), nameof(steps));
                }

                if (i > 0 && from == sorted[i - 1].FromVersion)
                {
                    throw new ArgumentException("there are two steps from version " + Text(from), nameof(steps));
                }

                if (i > 0 && from != sorted[i - 1].ToVersion)
                {
                    throw new ArgumentException(
                        "there is no step from version " + Text(sorted[i - 1].ToVersion) + " to " + Text(sorted[i - 1].ToVersion + 1), nameof(steps));
                }
            }

            if (sorted.Count > 0 && sorted[sorted.Count - 1].ToVersion != currentVersion)
            {
                var last = sorted[sorted.Count - 1].ToVersion;
                throw new ArgumentException("there is no step from version " + Text(last) + " to " + Text(last + 1), nameof(steps));
            }

            VersionKey = versionKey;
            CurrentVersion = currentVersion;
            OldestVersion = sorted.Count > 0 ? sorted[0].FromVersion : currentVersion;
            _steps = sorted.ToArray();
        }

        public string VersionKey { get; }

        public int CurrentVersion { get; }

        public int OldestVersion { get; }

        public Dictionary<string, object> Upgrade(Dictionary<string, object> save, out string problem)
        {
            return Upgrade(save, out _, out problem);
        }

        // save は SaveJson.Parse で読んだ中身。save は書き換えず、今の版の中身を写しで返す。断るときは null を返し、どの版で何が起きたかを problem に入れる。
        public Dictionary<string, object> Upgrade(Dictionary<string, object> save, out SaveUpgradeRefusal refusal, out string problem)
        {
            if (save == null)
            {
                throw new ArgumentNullException(nameof(save));
            }

            if (!save.TryGetValue(VersionKey, out var versionValue) || !(versionValue is long version))
            {
                return Refuse(SaveUpgradeRefusal.NoVersion, "the save has no integer '" + VersionKey + "'", out refusal, out problem);
            }

            if (version > CurrentVersion)
            {
                return Refuse(
                    SaveUpgradeRefusal.TooNew,
                    "version " + Text(version) + " is newer than the current version " + Text(CurrentVersion),
                    out refusal,
                    out problem);
            }

            if (version < OldestVersion)
            {
                return Refuse(
                    SaveUpgradeRefusal.TooOld,
                    "version " + Text(version) + " is older than the oldest readable version " + Text(OldestVersion),
                    out refusal,
                    out problem);
            }

            var current = (Dictionary<string, object>)Copy(save, null);
            foreach (var step in _steps)
            {
                if (step.FromVersion < version)
                {
                    continue;
                }

                // 手順は壊れた古いセーブに出会うと型の取り違えや項目の抜けで落ちやすいので、FormatException のほかにそれも断る理由として返す。
                string failure = null;
                try
                {
                    step.Upgrade(current);
                }
                catch (FormatException e)
                {
                    failure = e.Message;
                }
                catch (InvalidCastException e)
                {
                    failure = e.Message;
                }
                catch (KeyNotFoundException e)
                {
                    failure = e.Message;
                }

                if (failure != null)
                {
                    return Refuse(
                        SaveUpgradeRefusal.StepFailed,
                        "upgrading from version " + Text(step.FromVersion) + " to " + Text(step.ToVersion) + " failed: " + failure,
                        out refusal,
                        out problem);
                }

                current = (Dictionary<string, object>)Copy(current, step);
                current[VersionKey] = (long)step.ToVersion;
            }

            refusal = SaveUpgradeRefusal.None;
            problem = null;
            return current;
        }

        // 例外で断る形のために、版で読めないものは「unsupported <what> version」、手順の失敗は「invalid save data」で始まる FormatException にする。
        public Dictionary<string, object> Upgrade(Dictionary<string, object> save, string what)
        {
            if (string.IsNullOrWhiteSpace(what))
            {
                throw new ArgumentException("what must not be blank", nameof(what));
            }

            var upgraded = Upgrade(save, out var refusal, out var problem);
            if (upgraded != null)
            {
                return upgraded;
            }

            throw new FormatException(
                refusal == SaveUpgradeRefusal.StepFailed ? "invalid save data: " + problem : "unsupported " + what + " version: " + problem);
        }

        // ServerDataJson で読む形のための口。今の版ならそのまま返し、項目の場所を付けたエラーの行と桁を変えない。古い版は SaveJson で読み直して手順に通し、
        // 書き直した JSON を読んだものを返す。断るときは ServerDataJsonException にする。
        public JsonNode Upgrade(JsonNode document, string text, string source, string kind)
        {
            if (document == null)
            {
                throw new ArgumentNullException(nameof(document));
            }

            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            var names = new List<string>();
            if (document.Kind == JsonNodeKind.Object)
            {
                foreach (var member in document.Members)
                {
                    names.Add(member.Key);
                }
            }

            // 版の違うセーブは項目の名前も違いうるので、知らない項目として断る前に版だけを確かめる。
            var fields = new ServerDataJson.Fields(source, kind, document, string.Empty, names);
            var version = fields.ToInt(VersionKey, fields.Require(VersionKey));
            if (version == CurrentVersion)
            {
                return document;
            }

            Dictionary<string, object> save;
            try
            {
                save = SaveJson.Parse(text) as Dictionary<string, object>;
            }
            catch (FormatException e)
            {
                throw fields.Rejected(null, "version " + Text(version) + " cannot be read to upgrade it: " + e.Message, e);
            }

            var upgraded = Upgrade(save, out var refusal, out var problem);
            if (upgraded == null)
            {
                throw fields.Rejected(refusal == SaveUpgradeRefusal.StepFailed ? null : VersionKey, problem);
            }

            return ServerDataJson.ParseDocument(Write(upgraded), source, kind);
        }

        private static Dictionary<string, object> Refuse(SaveUpgradeRefusal why, string message, out SaveUpgradeRefusal refusal, out string problem)
        {
            refusal = why;
            problem = message;
            return null;
        }

        // 手順が int などを置いても、読み手が SaveJson.Parse と同じ long で受け取れるようにそろえる。
        private static object Copy(object value, SaveMigrationStep step)
        {
            switch (value)
            {
                case null:
                case string _:
                case long _:
                case bool _:
                    return value;
                case int number:
                    return (long)number;
                case Dictionary<string, object> map:
                    var copy = new Dictionary<string, object>(map.Count, StringComparer.Ordinal);
                    foreach (var pair in map)
                    {
                        copy.Add(pair.Key, Copy(pair.Value, step));
                    }

                    return copy;
                case List<object> list:
                    var items = new List<object>(list.Count);
                    foreach (var item in list)
                    {
                        items.Add(Copy(item, step));
                    }

                    return items;
                default:
                    var at = step == null ? "the save" : "the step from version " + Text(step.FromVersion);
                    throw new InvalidOperationException(
                        at + " holds a " + value.GetType().Name + "; use Dictionary<string, object>, List<object>, string, long, bool or null as SaveJson.Parse does");
            }
        }

        private static string Write(Dictionary<string, object> save)
        {
            var builder = new StringBuilder();
            Append(builder, save);
            return builder.ToString();
        }

        private static void Append(StringBuilder builder, object value)
        {
            switch (value)
            {
                case null:
                    builder.Append("null");
                    break;
                case string text:
                    SaveJson.AppendString(builder, text);
                    break;
                case long number:
                    builder.Append(number.ToString(CultureInfo.InvariantCulture));
                    break;
                case bool flag:
                    builder.Append(flag ? "true" : "false");
                    break;
                case Dictionary<string, object> map:
                    builder.Append('{');
                    var first = true;
                    foreach (var pair in map)
                    {
                        if (!first)
                        {
                            builder.Append(',');
                        }

                        first = false;
                        SaveJson.AppendString(builder, pair.Key);
                        builder.Append(':');
                        Append(builder, pair.Value);
                    }

                    builder.Append('}');
                    break;
                case List<object> list:
                    builder.Append('[');
                    for (var i = 0; i < list.Count; i++)
                    {
                        if (i > 0)
                        {
                            builder.Append(',');
                        }

                        Append(builder, list[i]);
                    }

                    builder.Append(']');
                    break;
                default:
                    throw new InvalidOperationException("the upgraded save holds a " + value.GetType().Name);
            }
        }

        private static string Text(long value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
