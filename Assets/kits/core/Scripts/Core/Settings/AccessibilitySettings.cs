using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;

namespace GameKit.Core
{
    // 操作は列挙でなくキーの文字列で持つ。どの操作があるかはジャンルごとに違い、キーの定数はゲームが持つため。
    public sealed class AccessibilitySettings : IEquatable<AccessibilitySettings>
    {
        public const HoldMode DefaultHoldMode = HoldMode.Hold;

        public const int MaxActionLength = 64;

        // 壊れた保存や手で書いた保存で、操作の表がいくらでも膨らまないようにする。
        public const int MaxHoldActions = 64;

        private const string _subtitleSizeKey = "subtitleSize";
        private const string _subtitleBackgroundKey = "subtitleBackground";
        private const string _textScaleKey = "textScale";
        private const string _reduceMotionKey = "reduceMotion";
        private const string _reducedMotionScaleKey = "reducedMotionScale";
        private const string _holdModesKey = "holdModes";
        private const string _colorVisionKey = "colorVision";

        // Default より前に置くのは、静的な初期化が書いた順に走り、後ろに置くと Default が空の表で作られるため。
        private static readonly AccessibilityValue[] _values =
        {
            AccessibilityValue.SubtitleSize,
            AccessibilityValue.SubtitleBackgroundOpacity,
            AccessibilityValue.TextScale,
            AccessibilityValue.ReducedMotionScale,
        };

        private static readonly ControlValueRange[] _ranges =
        {
            // 75 未満では字幕の小さな文字が読めず、200 を超えると長い 1 行が参照解像度の画面の幅に収まらない。
            new ControlValueRange(75, 200, 100),
            // 60 は Demo の字幕の行の背景 (rgba(0, 0, 0, 0.6)) の濃さで、今までの見え方を初期値にする。
            new ControlValueRange(0, 100, 60),
            // 100 未満にしないのは、画面全体を縮めるのは ControlValue.UiScale が受け持ち、こちらは文字だけを大きくするためにあるから。
            new ControlValueRange(100, 200, 100),
            // 0 を初期値にしないのは、揺れを消し切ると、当たった・揺れたという手がかりまで無くなるため。
            new ControlValueRange(0, 100, 25),
        };

        private static readonly string[] _keys =
        {
            _subtitleSizeKey,
            _subtitleBackgroundKey,
            _textScaleKey,
            _reducedMotionScaleKey,
        };

        private static readonly string[] _fieldKeys =
        {
            _subtitleSizeKey,
            _subtitleBackgroundKey,
            _textScaleKey,
            _reduceMotionKey,
            _reducedMotionScaleKey,
            _holdModesKey,
            _colorVisionKey,
        };

        public static AccessibilitySettings Default { get; } =
            new AccessibilitySettings(
                DefaultValues(), false, new SortedDictionary<string, HoldMode>(StringComparer.Ordinal), ColorVisionMode.None);

        private readonly int[] _amounts;

        private readonly bool _reduceMotion;

        // 書き出す順を決めるため、キーの順に並ぶ表で持つ。
        private readonly SortedDictionary<string, HoldMode> _holdModes;

        private readonly ColorVisionMode _colorVision;

        private AccessibilitySettings(
            int[] amounts,
            bool reduceMotion,
            SortedDictionary<string, HoldMode> holdModes,
            ColorVisionMode colorVision)
        {
            _amounts = amounts;
            _reduceMotion = reduceMotion;
            _holdModes = holdModes;
            _colorVision = colorVision;
            HoldModes = new ReadOnlyDictionary<string, HoldMode>(holdModes);
        }

        public static IReadOnlyList<AccessibilityValue> Values { get; } = new ReadOnlyCollection<AccessibilityValue>(_values);

        public float SubtitleScale => Percent(AccessibilityValue.SubtitleSize);

        public float SubtitleBackgroundOpacity => Percent(AccessibilityValue.SubtitleBackgroundOpacity);

        public float TextScale => Percent(AccessibilityValue.TextScale);

        public bool ReduceMotion => _reduceMotion;

        public float ReducedMotionScale => Percent(AccessibilityValue.ReducedMotionScale);

        public float MotionScale => _reduceMotion ? ReducedMotionScale : 1f;

        public IReadOnlyDictionary<string, HoldMode> HoldModes { get; }

        // 色をここで持たないのは、どの色に替えるかは色を持つゲームのデータ (TeamPalette.ForVision) が決めるため。
        public ColorVisionMode ColorVision => _colorVision;

        public static ControlValueRange RangeOf(AccessibilityValue value)
        {
            return _ranges[ValueIndex(value)];
        }

        public static bool IsValidAction(string action)
        {
            if (string.IsNullOrEmpty(action) || action.Length > MaxActionLength)
            {
                return false;
            }

            foreach (var c in action)
            {
                if (char.IsControl(c) || char.IsWhiteSpace(c))
                {
                    return false;
                }
            }

            return true;
        }

        public int Get(AccessibilityValue value)
        {
            return _amounts[ValueIndex(value)];
        }

        public float ApplyMotion(float amount)
        {
            return amount * MotionScale;
        }

        public HoldMode HoldModeOf(string action)
        {
            return HoldModeOf(action, DefaultHoldMode);
        }

        // 保存の無い操作の動き方をここで決めないのは、操作ごとの初期値は操作を持つゲームのデータが決めるため。
        public HoldMode HoldModeOf(string action, HoldMode fallback)
        {
            CheckAction(action);
            CheckMode(fallback, nameof(fallback));
            return _holdModes.TryGetValue(action, out var mode) ? mode : fallback;
        }

        public HoldToggleState CreateHoldToggleState(string action, HoldMode fallback)
        {
            return new HoldToggleState(HoldModeOf(action, fallback));
        }

        // 作り直さずに Mode を入れ替えるのは、HoldToggleState を持つ側が参照を握ったまま設定の変更を受けられるようにするため。
        public void ApplyHoldMode(HoldToggleState state, string action, HoldMode fallback)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            state.Mode = HoldModeOf(action, fallback);
        }

        public AccessibilitySettings With(AccessibilityValue value, int amount)
        {
            var index = ValueIndex(value);
            var range = _ranges[index];
            if (!range.Contains(amount))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(amount),
                    amount,
                    $"{_keys[index]} must be between {Format(range.Min)} and {Format(range.Max)}");
            }

            if (_amounts[index] == amount)
            {
                return this;
            }

            var amounts = (int[])_amounts.Clone();
            amounts[index] = amount;
            return new AccessibilitySettings(amounts, _reduceMotion, _holdModes, _colorVision);
        }

        public AccessibilitySettings WithReduceMotion(bool reduce)
        {
            return reduce == _reduceMotion ? this : new AccessibilitySettings(_amounts, reduce, _holdModes, _colorVision);
        }

        public AccessibilitySettings WithHoldMode(string action, HoldMode mode)
        {
            CheckAction(action);
            CheckMode(mode, nameof(mode));
            var known = _holdModes.TryGetValue(action, out var current);
            if (known && current == mode)
            {
                return this;
            }

            if (!known && _holdModes.Count >= MaxHoldActions)
            {
                throw new InvalidOperationException($"at most {Format(MaxHoldActions)} actions can have their own hold mode");
            }

            var modes = new SortedDictionary<string, HoldMode>(_holdModes, StringComparer.Ordinal)
            {
                [action] = mode,
            };
            return new AccessibilitySettings(_amounts, _reduceMotion, modes, _colorVision);
        }

        public AccessibilitySettings WithoutHoldMode(string action)
        {
            CheckAction(action);
            if (!_holdModes.ContainsKey(action))
            {
                return this;
            }

            var modes = new SortedDictionary<string, HoldMode>(_holdModes, StringComparer.Ordinal);
            modes.Remove(action);
            return new AccessibilitySettings(_amounts, _reduceMotion, modes, _colorVision);
        }

        public AccessibilitySettings WithColorVision(ColorVisionMode mode)
        {
            CheckColorVision(mode, nameof(mode));
            return mode == _colorVision ? this : new AccessibilitySettings(_amounts, _reduceMotion, _holdModes, mode);
        }

        public void WriteJson(StringBuilder builder)
        {
            if (builder == null)
            {
                throw new ArgumentNullException(nameof(builder));
            }

            builder.Append('{');
            for (var i = 0; i < _values.Length; i++)
            {
                ControlSettingsJson.AppendAmount(builder, _keys[i], _amounts[i]);
                builder.Append(',');
            }

            ControlSettingsJson.AppendFlag(builder, _reduceMotionKey, _reduceMotion);
            builder.Append(',');
            ControlSettingsJson.AppendKey(builder, _holdModesKey);
            builder.Append('{');
            var first = true;
            foreach (var entry in _holdModes)
            {
                if (!first)
                {
                    builder.Append(',');
                }

                first = false;
                ControlSettingsJson.AppendText(builder, entry.Key, ControlSettingsJson.HoldModeName(entry.Value));
            }

            builder.Append("},");
            ControlSettingsJson.AppendText(builder, _colorVisionKey, ControlSettingsJson.ColorVisionModeName(_colorVision));
            builder.Append('}');
        }

        public string ToJson()
        {
            var builder = new StringBuilder();
            WriteJson(builder);
            return builder.ToString();
        }

        public static AccessibilitySettings Read(IReadOnlyDictionary<string, object> fields, string path, ICollection<string> problems)
        {
            return Read(fields, ControlSettings.CurrentVersion, path, problems);
        }

        // 版を受け取るのは、色覚を書く前の版 (16) の欄に色覚が無いのを欠けた値として知らせず、あれば知らないキーとして知らせるため。
        public static AccessibilitySettings Read(
            IReadOnlyDictionary<string, object> fields,
            int version,
            string path,
            ICollection<string> problems)
        {
            if (fields == null)
            {
                throw new ArgumentNullException(nameof(fields));
            }

            if (path == null)
            {
                throw new ArgumentNullException(nameof(path));
            }

            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }

            if (version < ControlSettings.AccessibilityVersion || version > ControlSettings.CurrentVersion)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(version),
                    version,
                    $"the accessibility section is written in versions {Format(ControlSettings.AccessibilityVersion)} to {Format(ControlSettings.CurrentVersion)}");
            }

            var hasColorVision = version >= ControlSettings.ColorVisionVersion;
            ControlSettingsJson.ReportUnknownKeys(
                fields,
                key => Array.IndexOf(_fieldKeys, key) >= 0 && (hasColorVision || key != _colorVisionKey),
                path,
                problems);

            var amounts = DefaultValues();
            for (var i = 0; i < _values.Length; i++)
            {
                amounts[i] = ControlSettingsJson.ReadAmount(fields, _keys[i], path, _ranges[i], amounts[i], problems);
            }

            var reduceMotion = ControlSettingsJson.ReadFlag(fields, _reduceMotionKey, path, Default._reduceMotion, problems);
            var holdModes = ReadHoldModes(fields, path, problems);
            var colorVision = hasColorVision
                ? ControlSettingsJson.ReadColorVisionMode(fields, _colorVisionKey, path, Default._colorVision, problems)
                : Default._colorVision;
            return new AccessibilitySettings(amounts, reduceMotion, holdModes, colorVision);
        }

        public bool Equals(AccessibilitySettings other)
        {
            if (other is null)
            {
                return false;
            }

            for (var i = 0; i < _amounts.Length; i++)
            {
                if (_amounts[i] != other._amounts[i])
                {
                    return false;
                }
            }

            if (_reduceMotion != other._reduceMotion
                || _colorVision != other._colorVision
                || _holdModes.Count != other._holdModes.Count)
            {
                return false;
            }

            foreach (var entry in _holdModes)
            {
                if (!other._holdModes.TryGetValue(entry.Key, out var mode) || mode != entry.Value)
                {
                    return false;
                }
            }

            return true;
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as AccessibilitySettings);
        }

        public override int GetHashCode()
        {
            var hash = 0;
            foreach (var amount in _amounts)
            {
                hash = unchecked((hash * 31) + amount);
            }

            hash = unchecked((hash * 31) + (_reduceMotion ? 1 : 0));
            hash = unchecked((hash * 31) + (int)_colorVision);
            foreach (var entry in _holdModes)
            {
                hash = unchecked((hash * 31) + StringComparer.Ordinal.GetHashCode(entry.Key));
                hash = unchecked((hash * 31) + (int)entry.Value);
            }

            return hash;
        }

        public override string ToString()
        {
            return ToJson();
        }

        private static SortedDictionary<string, HoldMode> ReadHoldModes(
            IReadOnlyDictionary<string, object> fields,
            string path,
            ICollection<string> problems)
        {
            var modes = new SortedDictionary<string, HoldMode>(StringComparer.Ordinal);
            if (!fields.TryGetValue(_holdModesKey, out var raw))
            {
                problems.Add($"missing '{path}{_holdModesKey}'");
                return modes;
            }

            if (!(raw is Dictionary<string, object> entries))
            {
                problems.Add($"'{path}{_holdModesKey}' must be an object but was {ControlSettingsJson.Describe(raw)}");
                return modes;
            }

            var entryPath = path + _holdModesKey + ".";
            foreach (var entry in entries)
            {
                if (!IsValidAction(entry.Key))
                {
                    problems.Add(
                        $"ignored '{entryPath}{entry.Key}': an action must be 1 to {Format(MaxActionLength)} characters without spaces or control characters");
                    continue;
                }

                if (!(entry.Value is string name) || !ControlSettingsJson.TryParseHoldMode(name, out var mode))
                {
                    problems.Add(
                        $"'{entryPath}{entry.Key}' must be \"{ControlSettingsJson.HoldName}\" or \"{ControlSettingsJson.ToggleName}\" but was {ControlSettingsJson.Describe(entry.Value)}");
                    continue;
                }

                if (modes.Count >= MaxHoldActions)
                {
                    problems.Add($"ignored '{entryPath}{entry.Key}': at most {Format(MaxHoldActions)} actions can have their own hold mode");
                    continue;
                }

                modes[entry.Key] = mode;
            }

            return modes;
        }

        private static void CheckAction(string action)
        {
            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            if (!IsValidAction(action))
            {
                throw new ArgumentException(
                    $"'{action}' is not an action key (1 to {Format(MaxActionLength)} characters without spaces or control characters)",
                    nameof(action));
            }
        }

        private static void CheckMode(HoldMode mode, string name)
        {
            if (mode != HoldMode.Hold && mode != HoldMode.Toggle)
            {
                throw new ArgumentOutOfRangeException(name, mode, "unknown hold mode");
            }
        }

        private static void CheckColorVision(ColorVisionMode mode, string name)
        {
            if (!Enum.IsDefined(typeof(ColorVisionMode), mode))
            {
                throw new ArgumentOutOfRangeException(name, mode, "unknown color vision mode");
            }
        }

        private float Percent(AccessibilityValue value)
        {
            return Get(value) / 100f;
        }

        private static int[] DefaultValues()
        {
            var amounts = new int[_ranges.Length];
            for (var i = 0; i < _ranges.Length; i++)
            {
                amounts[i] = _ranges[i].Default;
            }

            return amounts;
        }

        private static int ValueIndex(AccessibilityValue value)
        {
            var index = Array.IndexOf(_values, value);
            if (index < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "unknown accessibility value");
            }

            return index;
        }

        private static string Format(long number)
        {
            return ControlSettingsJson.Format(number);
        }
    }
}
