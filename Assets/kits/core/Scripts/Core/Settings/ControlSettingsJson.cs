using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GameKit.Core
{
    // ゲームの IGameControlSettingsFormat が、壊れた値の知らせ方を ControlSettings と揃えられるよう公開する。
    public static class ControlSettingsJson
    {
        public const string HoldName = "hold";

        public const string ToggleName = "toggle";

        public const string NoColorVisionName = "none";

        public const string ProtanName = "protan";

        public const string DeutanName = "deutan";

        public const string TritanName = "tritan";

        public static bool ReadFlag(
            IReadOnlyDictionary<string, object> fields,
            string key,
            string path,
            bool fallback,
            ICollection<string> problems)
        {
            CheckArguments(fields, key, problems);
            if (!fields.TryGetValue(key, out var raw))
            {
                problems.Add($"missing '{path}{key}'");
                return fallback;
            }

            if (!(raw is bool flag))
            {
                problems.Add($"'{path}{key}' must be true or false but was {Describe(raw)}");
                return fallback;
            }

            return flag;
        }

        public static int ReadAmount(
            IReadOnlyDictionary<string, object> fields,
            string key,
            string path,
            ControlValueRange range,
            int fallback,
            ICollection<string> problems)
        {
            CheckArguments(fields, key, problems);
            if (!fields.TryGetValue(key, out var raw))
            {
                problems.Add($"missing '{path}{key}'");
                return fallback;
            }

            if (!(raw is long number))
            {
                problems.Add($"'{path}{key}' must be an integer but was {Describe(raw)}");
                return fallback;
            }

            if (!range.Contains(number))
            {
                // 範囲を狭めた後の古い値でも、初期値に戻すより近い値の方が遊んでいた感覚に近い。
                var clamped = range.Clamp(number);
                problems.Add(
                    $"'{path}{key}' {Format(number)} is outside {Format(range.Min)} to {Format(range.Max)}; using {Format(clamped)}");
                return clamped;
            }

            return (int)number;
        }

        public static HoldMode ReadHoldMode(
            IReadOnlyDictionary<string, object> fields,
            string key,
            string path,
            HoldMode fallback,
            ICollection<string> problems)
        {
            CheckArguments(fields, key, problems);
            if (!fields.TryGetValue(key, out var raw))
            {
                problems.Add($"missing '{path}{key}'");
                return fallback;
            }

            if (!(raw is string name) || !TryParseHoldMode(name, out var mode))
            {
                problems.Add($"'{path}{key}' must be \"{HoldName}\" or \"{ToggleName}\" but was {Describe(raw)}");
                return fallback;
            }

            return mode;
        }

        // 保存した文字列での名前。enum の名前を変えても形式が変わらないよう、ここで固定する。
        public static string HoldModeName(HoldMode mode)
        {
            switch (mode)
            {
                case HoldMode.Hold:
                    return HoldName;
                case HoldMode.Toggle:
                    return ToggleName;
                default:
                    throw new ArgumentOutOfRangeException(nameof(mode), mode, "unknown hold mode");
            }
        }

        public static bool TryParseHoldMode(string name, out HoldMode mode)
        {
            switch (name)
            {
                case HoldName:
                    mode = HoldMode.Hold;
                    return true;
                case ToggleName:
                    mode = HoldMode.Toggle;
                    return true;
                default:
                    mode = default;
                    return false;
            }
        }

        public static ColorVisionMode ReadColorVisionMode(
            IReadOnlyDictionary<string, object> fields,
            string key,
            string path,
            ColorVisionMode fallback,
            ICollection<string> problems)
        {
            CheckArguments(fields, key, problems);
            if (!fields.TryGetValue(key, out var raw))
            {
                problems.Add($"missing '{path}{key}'");
                return fallback;
            }

            if (!(raw is string name) || !TryParseColorVisionMode(name, out var mode))
            {
                problems.Add($"'{path}{key}' must be {ColorVisionModeChoices()} but was {Describe(raw)}");
                return fallback;
            }

            return mode;
        }

        // HoldModeName と同じく、enum の名前を変えても保存と palettes JSON の形式が変わらないよう、ここで固定する。
        public static string ColorVisionModeName(ColorVisionMode mode)
        {
            switch (mode)
            {
                case ColorVisionMode.None:
                    return NoColorVisionName;
                case ColorVisionMode.Protan:
                    return ProtanName;
                case ColorVisionMode.Deutan:
                    return DeutanName;
                case ColorVisionMode.Tritan:
                    return TritanName;
                default:
                    throw new ArgumentOutOfRangeException(nameof(mode), mode, "unknown color vision mode");
            }
        }

        public static bool TryParseColorVisionMode(string name, out ColorVisionMode mode)
        {
            switch (name)
            {
                case NoColorVisionName:
                    mode = ColorVisionMode.None;
                    return true;
                case ProtanName:
                    mode = ColorVisionMode.Protan;
                    return true;
                case DeutanName:
                    mode = ColorVisionMode.Deutan;
                    return true;
                case TritanName:
                    mode = ColorVisionMode.Tritan;
                    return true;
                default:
                    mode = default;
                    return false;
            }
        }

        public static void ReportUnknownKeys(
            IReadOnlyDictionary<string, object> fields,
            Func<string, bool> isKnown,
            string path,
            ICollection<string> problems)
        {
            if (fields == null)
            {
                throw new ArgumentNullException(nameof(fields));
            }

            if (isKnown == null)
            {
                throw new ArgumentNullException(nameof(isKnown));
            }

            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }

            foreach (var key in fields.Keys)
            {
                if (!isKnown(key))
                {
                    problems.Add($"ignored unknown key '{path}{key}'");
                }
            }
        }

        public static StringBuilder AppendKey(StringBuilder builder, string key)
        {
            SaveJson.AppendString(builder, key);
            return builder.Append(':');
        }

        public static StringBuilder AppendFlag(StringBuilder builder, string key, bool value)
        {
            return AppendKey(builder, key).Append(value ? "true" : "false");
        }

        public static StringBuilder AppendAmount(StringBuilder builder, string key, long value)
        {
            return AppendKey(builder, key).Append(Format(value));
        }

        public static StringBuilder AppendText(StringBuilder builder, string key, string value)
        {
            AppendKey(builder, key);
            SaveJson.AppendString(builder, value);
            return builder;
        }

        public static string Describe(object value)
        {
            switch (value)
            {
                case null:
                    return "null";
                case string text:
                    var builder = new StringBuilder();
                    SaveJson.AppendString(builder, text);
                    return builder.ToString();
                case long number:
                    return Format(number);
                case bool flag:
                    return flag ? "true" : "false";
                case List<object> _:
                    return "an array";
                default:
                    return "an object";
            }
        }

        public static string Format(long number)
        {
            return number.ToString(CultureInfo.InvariantCulture);
        }

        private static string ColorVisionModeChoices()
        {
            return $"\"{NoColorVisionName}\", \"{ProtanName}\", \"{DeutanName}\" or \"{TritanName}\"";
        }

        private static void CheckArguments(IReadOnlyDictionary<string, object> fields, string key, ICollection<string> problems)
        {
            if (fields == null)
            {
                throw new ArgumentNullException(nameof(fields));
            }

            if (key == null)
            {
                throw new ArgumentNullException(nameof(key));
            }

            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }
        }
    }
}
