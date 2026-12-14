using System;
using System.Globalization;
using System.Text;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // ControlSettings (PlayerPrefs) に混ぜず ISaveStorage の別のスロットに置くのは、音の遅れは機器ごとに測り直す値で、操作の設定を戻しても消えてほしくないため。
    // SaveJson は整数しか読まないので、ミリ秒の小数を落とさないよう JsonParser で読む。
    public sealed class LatencySettingsStore
    {
        public const string DefaultSlot = "latency";

        public const string LogTag = "[Rhythm]";

        public const int CurrentVersion = 1;

        public const string VersionKey = "version";
        public const string OffsetMsKey = "offsetMs";

        // 版と補正値しか持たないので、入れ子は要らない。
        private const int _maxDepth = 1;

        private readonly ISaveStorage _storage;
        private readonly Action<string> _warn;

        // 補正値の範囲と既定値を受け取るのは、どのデータ (チューニングの JSON など) から読むかはゲームが決めるため。spec が null ならキットの既定の範囲を使う。
        // 警告の出し先を渡せるのは、テストで壊れた保存の警告を拾うため。
        public LatencySettingsStore(
            ISaveStorage storage, string slot = DefaultSlot, LatencyCalibrationSpec spec = null, double defaultOffsetMs = 0.0, Action<string> warn = null)
        {
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            FileSaveStorage.ValidateSlot(slot);
            Slot = slot;
            Spec = spec ?? LatencyCalibrationSpec.Default;
            if (!InRange(defaultOffsetMs))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(defaultOffsetMs), defaultOffsetMs, "defaultOffsetMs must be between " + Text(Spec.MinOffsetMs) + " and " + Text(Spec.MaxOffsetMs));
            }

            DefaultOffsetMs = defaultOffsetMs;
            _warn = warn ?? (message => Debug.LogWarning(message));
        }

        public static LatencySettingsStore CreateDefault(LatencyCalibrationSpec spec = null, double defaultOffsetMs = 0.0)
        {
            return new LatencySettingsStore(FileSaveStorage.CreateDefault(), DefaultSlot, spec, defaultOffsetMs);
        }

        public string Slot { get; }

        public LatencyCalibrationSpec Spec { get; }

        public double DefaultOffsetMs { get; }

        // 保存が無いか読めなければ既定値を返す。読めない保存は消さずに残し、次に Save するまで元のファイルを調べられるようにする。
        // 範囲の外の値は範囲に寄せる。保存した後でゲームが範囲を狭めても、その範囲の中で遊べるようにするため。
        public double Load()
        {
            var text = SaveText.Read(_storage, Slot, problem => _warn(RhythmLog.LatencySettingsUnreadable(LogTag, Slot, problem, DefaultOffsetMs)));
            if (text == null)
            {
                return DefaultOffsetMs;
            }

            double saved;
            try
            {
                saved = FromJson(text);
            }
            catch (FormatException e)
            {
                _warn(RhythmLog.LatencySettingsUnreadable(LogTag, Slot, e.Message, DefaultOffsetMs));
                return DefaultOffsetMs;
            }

            if (InRange(saved))
            {
                return saved;
            }

            var clamped = Math.Min(Math.Max(saved, Spec.MinOffsetMs), Spec.MaxOffsetMs);
            _warn(RhythmLog.LatencySettingsOutOfRange(LogTag, Slot, saved, clamped));
            return clamped;
        }

        // 書けたら true。書けなければ警告を出して false を返し、前の保存を残す。
        public bool Save(double offsetMs)
        {
            if (!InRange(offsetMs))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(offsetMs), offsetMs, "offsetMs must be between " + Text(Spec.MinOffsetMs) + " and " + Text(Spec.MaxOffsetMs));
            }

            return SaveText.Write(_storage, Slot, ToJson(offsetMs), problem => _warn(RhythmLog.LatencySettingsNotSaved(LogTag, Slot, problem)));
        }

        // 叩きが足りなかった結果 (HasOffset が false) は書かずに false を返す。今の補正値を 0 で上書きしないため。
        public bool Save(LatencyCalibrationResult result)
        {
            return result.HasOffset && Save(result.OffsetMs);
        }

        public void Delete()
        {
            _storage.Delete(Slot);
        }

        public static string ToJson(double offsetMs)
        {
            if (!SpecGuard.IsFinite(offsetMs))
            {
                throw new ArgumentOutOfRangeException(nameof(offsetMs), offsetMs, "offsetMs must be a finite number");
            }

            var builder = new StringBuilder("{");
            SaveJson.AppendString(builder, VersionKey);
            builder.Append(':').Append(CurrentVersion.ToString(CultureInfo.InvariantCulture)).Append(',');
            SaveJson.AppendString(builder, OffsetMsKey);
            builder.Append(':').Append(Text(offsetMs));
            return builder.Append('}').ToString();
        }

        // 読めない保存は FormatException にし、呼ぶ側が既定値に戻すか決める。知らない項目は、後の版で足した項目として読み飛ばす。
        public static double FromJson(string text)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            JsonNode root;
            try
            {
                root = new JsonParser(text, _maxDepth).ParseDocument();
            }
            catch (FormatException e)
            {
                throw Error(e.Message, e);
            }

            if (root.Kind != JsonNodeKind.Object)
            {
                throw Error("the top level must be an object");
            }

            JsonNode versionNode = null;
            JsonNode offsetNode = null;
            foreach (var member in root.Members)
            {
                if (member.Key == VersionKey)
                {
                    versionNode = member.Value;
                }
                else if (member.Key == OffsetMsKey)
                {
                    offsetNode = member.Value;
                }
            }

            if (versionNode == null)
            {
                throw Error("'" + VersionKey + "' is missing");
            }

            if (versionNode.Kind != JsonNodeKind.Number
                || !long.TryParse(versionNode.Text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var version))
            {
                throw Error("'" + VersionKey + "' must be an integer");
            }

            if (version < 1)
            {
                throw Error("version " + version.ToString(CultureInfo.InvariantCulture) + " is not a version this game wrote");
            }

            if (version > CurrentVersion)
            {
                throw Error(
                    "version " + version.ToString(CultureInfo.InvariantCulture) + " was saved by a newer version of the game (this one reads up to "
                    + CurrentVersion.ToString(CultureInfo.InvariantCulture) + ")");
            }

            if (offsetNode == null)
            {
                throw Error("'" + OffsetMsKey + "' is missing");
            }

            if (offsetNode.Kind != JsonNodeKind.Number
                || !double.TryParse(offsetNode.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out var offsetMs)
                || !SpecGuard.IsFinite(offsetMs))
            {
                throw Error("'" + OffsetMsKey + "' must be a finite number");
            }

            return offsetMs;
        }

        private bool InRange(double offsetMs)
        {
            return SpecGuard.IsFinite(offsetMs) && offsetMs >= Spec.MinOffsetMs && offsetMs <= Spec.MaxOffsetMs;
        }

        private static string Text(double value)
        {
            return JsonWriter.DoubleText(value);
        }

        private static FormatException Error(string message, Exception inner = null)
        {
            return new FormatException("invalid latency settings: " + message, inner);
        }
    }
}
