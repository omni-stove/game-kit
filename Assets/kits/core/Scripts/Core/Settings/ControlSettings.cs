using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;

namespace GameKit.Core
{
    // 画面の言語は持たない。何をどの言語で出すかは game 側の UI が決め、自分で保存する。
    // ゲームに固有の値はこの型に足さず、ゲームの IGameControlSettings として Game に持たせ、保存では "game" の下に書く。
    public sealed class ControlSettings : IEquatable<ControlSettings>
    {
        public const int CurrentVersion = 17;

        // 14 まではシューターのキットが自分の値も根に並べて保存していた。15 からはゲームの値を "game" の下に分ける。
        public const int GameSectionVersion = 15;

        // 字幕・文字・動き・押し続け・色覚の値は、根に並べず "accessibility" の下にまとめる。設定画面で一緒に扱い、ほかの値と名前がぶつからないようにするため。
        public const int AccessibilityVersion = 16;

        // 版を上げるのは、16 の "accessibility" に色覚が無いのを、欠けた値として警告しないため。
        public const int ColorVisionVersion = 17;

        // 6・7 は画面の言語 (language) も持つが、言語は game 側が自分で保存するので読み飛ばす。
        // 音量 (masterVolume・effectsVolume・musicVolume) も読み飛ばす。音量は VolumeSettings だけが持ち、二つの設定が同じ出力を上書きし合わないようにするため。
        public const int OldestReadableVersion = 1;

        public const string GameKey = "game";

        public const string AccessibilityKey = "accessibility";

        public const string AutoRegion = ServerRegion.Auto;

        public const int MaxRegionLength = ServerRegion.MaxLength;

        private const string _versionKey = "version";
        private const string _mouseSensitivityKey = "mouseSensitivity";
        private const string _gamepadSensitivityKey = "gamepadSensitivity";
        private const string _fieldOfViewKey = "fieldOfView";
        private const string _masterVolumeKey = "masterVolume";
        private const string _effectsVolumeKey = "effectsVolume";
        private const string _showNetStatsKey = "showNetStats";
        private const string _paletteKey = "colorPalette";
        private const string _showSubtitlesKey = "showSubtitles";
        private const string _languageKey = "language";
        private const string _cameraShakeKey = "cameraShake";
        private const string _invertLookYKey = "invertLookY";
        private const string _stickDeadzoneKey = "stickDeadzone";
        private const string _rumbleKey = "rumble";
        private const string _rumbleStrengthKey = "rumbleStrength";
        private const string _quickMatchRegionKey = "quickMatchRegion";
        private const string _telemetryConsentKey = "telemetryConsent";
        private const string _gyroKey = "gyro";
        private const string _gyroSensitivityKey = "gyroSensitivity";
        private const string _invertGyroYKey = "invertGyroY";
        private const string _uiScaleKey = "uiScale";
        private const string _musicVolumeKey = "musicVolume";
        private const string _standardPaletteName = "standard";
        private const string _redGreenPaletteName = "redGreen";
        private const string _blueYellowPaletteName = "blueYellow";
        private const string _rangeMinKey = "min";
        private const string _rangeMaxKey = "max";
        private const string _rangeDefaultKey = "default";

        private static readonly ControlValue[] _values =
        {
            ControlValue.MouseSensitivity,
            ControlValue.GamepadSensitivity,
            ControlValue.FieldOfView,
            ControlValue.CameraShakeIntensity,
            ControlValue.StickDeadzone,
            ControlValue.RumbleStrength,
            ControlValue.UiScale,
        };

        private static readonly ControlValueRange[] _ranges =
        {
            new ControlValueRange(10, 500, 100),
            new ControlValueRange(10, 500, 100),
            // 縦の視野角。60 は Unity のカメラの既定値で、今までの見え方を初期値にする。90 を超えると周りが大きく歪む。
            new ControlValueRange(60, 90, 60),
            new ControlValueRange(0, 100, 100),
            // 0.125 を整数で持てるよう ‰ にする。0.125 は Input System のスティックの既定のデッドゾーンで、今までの効き方を初期値にする。
            new ControlValueRange(0, 500, 125),
            new ControlValueRange(0, 100, 100),
            // 80 未満では HUD の小さな文字が読めず、150 を超えると参照解像度の画面に枠が収まらない。
            new ControlValueRange(80, 150, 100),
        };

        // ControlValue に入れないのは、ジャイロの感度は On/Off などと GyroFields にまとめて持ち、設定画面でもジャイロの無い機器では一緒に触れなくするため。
        // Default が組み込みの範囲の表から読むので、Default より前に置く。
        public static ControlValueRange GyroSensitivityRange { get; } = new ControlValueRange(10, 500, 100);

        // 古い形式に無い値を、欠けた値として警告しないために、その値を書き始めた形式のバージョンを持つ。
        private static readonly int[] _valueSinceVersions = { 2, 2, 2, 7, 10, 10, 13 };

        // 根のキーと、そのキーを書いていた版の範囲。古い版の根に、その版に無いキーがあれば知らないキーとして知らせる。
        private static readonly RootKey[] _rootKeys =
        {
            new RootKey(_versionKey, 1),
            new RootKey(_mouseSensitivityKey, 2),
            new RootKey(_gamepadSensitivityKey, 2),
            new RootKey(_fieldOfViewKey, 2),
            new RootKey(_masterVolumeKey, 2),
            new RootKey(_effectsVolumeKey, 2),
            new RootKey(_showNetStatsKey, 3),
            new RootKey(_paletteKey, 4),
            new RootKey(_showSubtitlesKey, 5),
            new RootKey(_languageKey, 6, 7),
            new RootKey(_cameraShakeKey, 7),
            new RootKey(_invertLookYKey, 10),
            new RootKey(_stickDeadzoneKey, 10),
            new RootKey(_rumbleKey, 10),
            new RootKey(_rumbleStrengthKey, 10),
            new RootKey(_quickMatchRegionKey, 11),
            new RootKey(_telemetryConsentKey, 11),
            new RootKey(_gyroKey, 12),
            new RootKey(_gyroSensitivityKey, 12),
            new RootKey(_invertGyroYKey, 12),
            new RootKey(_uiScaleKey, 13),
            new RootKey(_musicVolumeKey, 14),
            new RootKey(GameKey, GameSectionVersion),
            new RootKey(AccessibilityKey, AccessibilityVersion),
        };

        private static readonly RangeTable _builtInRanges = new RangeTable(_ranges, GyroSensitivityRange);

        public static ControlSettings Default { get; } = DefaultsWith(_builtInRanges);

        private readonly RangeTable _limits;

        private readonly int[] _amounts;

        private readonly bool _showNetStats;

        private readonly ColorPalette _palette;

        private readonly bool _showSubtitles;

        private readonly bool _invertLookY;

        private readonly bool _rumbleEnabled;

        private readonly string _quickMatchRegion;

        private readonly bool _telemetryConsent;

        private readonly GyroFields _gyro;

        private readonly AccessibilitySettings _accessibility;

        private readonly IGameControlSettings _game;

        private ControlSettings(
            RangeTable limits,
            int[] amounts,
            bool showNetStats,
            ColorPalette palette,
            bool showSubtitles,
            bool invertLookY,
            bool rumbleEnabled,
            string quickMatchRegion,
            bool telemetryConsent,
            GyroFields gyro,
            AccessibilitySettings accessibility,
            IGameControlSettings game)
        {
            _limits = limits;
            _accessibility = accessibility;
            _amounts = amounts;
            _showNetStats = showNetStats;
            _palette = palette;
            _showSubtitles = showSubtitles;
            _invertLookY = invertLookY;
            _rumbleEnabled = rumbleEnabled;
            _quickMatchRegion = quickMatchRegion;
            _telemetryConsent = telemetryConsent;
            _gyro = gyro;
            _game = game;
        }

        public static IReadOnlyList<ControlValue> Values { get; } = new ReadOnlyCollection<ControlValue>(_values);

        public static ControlValueRange RangeOf(ControlValue value)
        {
            return _ranges[ValueIndex(value)];
        }

        public static bool IsValidRegion(string region) => ServerRegion.IsValid(region);

        // データの範囲を静的な RangeOf に入れず設定ごとに持つのは、範囲を変えたデータが、同じプロセスで別のキーやデータから読む設定に移らないようにするため。
        public ControlValueRange Range(ControlValue value)
        {
            return _limits.Values[ValueIndex(value)];
        }

        public ControlValueRange GyroRange => _limits.Gyro;

        public int Get(ControlValue value)
        {
            return _amounts[ValueIndex(value)];
        }

        public float LookSensitivity(InputDeviceKind device)
        {
            switch (device)
            {
                case InputDeviceKind.KeyboardMouse:
                    return Percent(ControlValue.MouseSensitivity);
                case InputDeviceKind.Gamepad:
                    return Percent(ControlValue.GamepadSensitivity);
                // 自分の感度を持たないのは、仮想スティックがパッドのスティックと同じ -1〜1 の値を送るので、同じ感度で同じ速さに回るため。
                case InputDeviceKind.Touch:
                    return Percent(ControlValue.GamepadSensitivity);
                default:
                    throw new ArgumentOutOfRangeException(nameof(device), device, "unknown input device kind");
            }
        }

        public float FieldOfView => Get(ControlValue.FieldOfView);

        public bool ShowNetStats => _showNetStats;

        public ColorPalette Palette => _palette;

        public bool ShowSubtitles => _showSubtitles;

        public float CameraShakeIntensity => Percent(ControlValue.CameraShakeIntensity);

        public bool InvertLookY => _invertLookY;

        public float StickDeadzone => Get(ControlValue.StickDeadzone) / 1000f;

        public bool RumbleEnabled => _rumbleEnabled;

        public float RumbleStrength => Percent(ControlValue.RumbleStrength);

        public float UiScale => Percent(ControlValue.UiScale);

        public string QuickMatchRegion => _quickMatchRegion;

        public bool PrefersAnyRegion => _quickMatchRegion == AutoRegion;

        public bool TelemetryConsent => _telemetryConsent;

        public bool GyroEnabled => _gyro.Enabled;

        public int GyroSensitivityPercent => _gyro.SensitivityPercent;

        public float GyroSensitivity => _gyro.SensitivityPercent / 100f;

        public bool InvertGyroY => _gyro.InvertY;

        public IGameControlSettings Game => _game;

        public AccessibilitySettings Accessibility => _accessibility;

        // CameraShakeIntensity を書き換えないのは、動きを減らすを切ったときにプレイヤーが選んだ揺れの強さへ戻せるようにするため。
        public float EffectiveCameraShakeIntensity => _accessibility.ApplyMotion(CameraShakeIntensity);

        public float ApplyInvertLookY(float lookUp)
        {
            return _invertLookY ? -lookUp : lookUp;
        }

        // 視点の上下反転 (InvertLookY) と別に持つのは、スティックは反転して遊ぶ人でも、パッドを傾ける向きはそのままの方が自然なことが多いため。
        public float ApplyInvertGyroY(float lookUp)
        {
            return _gyro.InvertY ? -lookUp : lookUp;
        }

        public ControlSettings With(ControlValue value, int amount)
        {
            var index = ValueIndex(value);
            var range = _limits.Values[index];
            if (!range.Contains(amount))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(amount),
                    amount,
                    $"{KeyOf(value)} must be between {Format(range.Min)} and {Format(range.Max)}");
            }

            if (_amounts[index] == amount)
            {
                return this;
            }

            var amounts = (int[])_amounts.Clone();
            amounts[index] = amount;
            return new ControlSettings(
                _limits, amounts, _showNetStats, _palette, _showSubtitles, _invertLookY, _rumbleEnabled,
                _quickMatchRegion, _telemetryConsent, _gyro, _accessibility, _game);
        }

        public ControlSettings WithShowNetStats(bool show)
        {
            return show == _showNetStats
                ? this
                : new ControlSettings(
                    _limits, _amounts, show, _palette, _showSubtitles, _invertLookY, _rumbleEnabled,
                    _quickMatchRegion, _telemetryConsent, _gyro, _accessibility, _game);
        }

        public ControlSettings WithPalette(ColorPalette palette)
        {
            PaletteName(palette);
            return palette == _palette
                ? this
                : new ControlSettings(
                    _limits, _amounts, _showNetStats, palette, _showSubtitles, _invertLookY, _rumbleEnabled,
                    _quickMatchRegion, _telemetryConsent, _gyro, _accessibility, _game);
        }

        public ControlSettings WithShowSubtitles(bool show)
        {
            return show == _showSubtitles
                ? this
                : new ControlSettings(
                    _limits, _amounts, _showNetStats, _palette, show, _invertLookY, _rumbleEnabled,
                    _quickMatchRegion, _telemetryConsent, _gyro, _accessibility, _game);
        }

        public ControlSettings WithInvertLookY(bool invert)
        {
            return invert == _invertLookY
                ? this
                : new ControlSettings(
                    _limits, _amounts, _showNetStats, _palette, _showSubtitles, invert, _rumbleEnabled,
                    _quickMatchRegion, _telemetryConsent, _gyro, _accessibility, _game);
        }

        public ControlSettings WithStickDeadzone(int permille)
        {
            return With(ControlValue.StickDeadzone, permille);
        }

        public ControlSettings WithRumbleEnabled(bool enabled)
        {
            return enabled == _rumbleEnabled
                ? this
                : new ControlSettings(
                    _limits, _amounts, _showNetStats, _palette, _showSubtitles, _invertLookY, enabled,
                    _quickMatchRegion, _telemetryConsent, _gyro, _accessibility, _game);
        }

        public ControlSettings WithRumbleStrength(int percent)
        {
            return With(ControlValue.RumbleStrength, percent);
        }

        public ControlSettings WithUiScale(int percent)
        {
            return With(ControlValue.UiScale, percent);
        }

        public ControlSettings WithQuickMatchRegion(string region)
        {
            if (region == null)
            {
                throw new ArgumentNullException(nameof(region));
            }

            if (!IsValidRegion(region))
            {
                throw new ArgumentException(
                    $"'{region}' is not a region name ({RegionRule()})",
                    nameof(region));
            }

            return region == _quickMatchRegion
                ? this
                : new ControlSettings(
                    _limits, _amounts, _showNetStats, _palette, _showSubtitles, _invertLookY, _rumbleEnabled,
                    region, _telemetryConsent, _gyro, _accessibility, _game);
        }

        public ControlSettings WithTelemetryConsent(bool consent)
        {
            return consent == _telemetryConsent
                ? this
                : new ControlSettings(
                    _limits, _amounts, _showNetStats, _palette, _showSubtitles, _invertLookY, _rumbleEnabled,
                    _quickMatchRegion, consent, _gyro, _accessibility, _game);
        }

        public ControlSettings WithGyroEnabled(bool enabled)
        {
            return WithGyro(new GyroFields(enabled, _gyro.SensitivityPercent, _gyro.InvertY));
        }

        public ControlSettings WithGyroSensitivity(int percent)
        {
            var range = _limits.Gyro;
            if (!range.Contains(percent))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(percent),
                    percent,
                    $"{_gyroSensitivityKey} must be between {Format(range.Min)} and {Format(range.Max)}");
            }

            return WithGyro(new GyroFields(_gyro.Enabled, percent, _gyro.InvertY));
        }

        public ControlSettings WithInvertGyroY(bool invert)
        {
            return WithGyro(new GyroFields(_gyro.Enabled, _gyro.SensitivityPercent, invert));
        }

        public ControlSettings WithGame(IGameControlSettings game)
        {
            return Equals(game, _game)
                ? this
                : new ControlSettings(
                    _limits, _amounts, _showNetStats, _palette, _showSubtitles, _invertLookY, _rumbleEnabled,
                    _quickMatchRegion, _telemetryConsent, _gyro, _accessibility, game);
        }

        public ControlSettings WithAccessibility(AccessibilitySettings accessibility)
        {
            if (accessibility == null)
            {
                throw new ArgumentNullException(nameof(accessibility));
            }

            return accessibility.Equals(_accessibility)
                ? this
                : new ControlSettings(
                    _limits, _amounts, _showNetStats, _palette, _showSubtitles, _invertLookY, _rumbleEnabled,
                    _quickMatchRegion, _telemetryConsent, _gyro, accessibility, _game);
        }

        private ControlSettings WithGyro(GyroFields gyro)
        {
            return gyro.Equals(_gyro)
                ? this
                : new ControlSettings(
                    _limits, _amounts, _showNetStats, _palette, _showSubtitles, _invertLookY, _rumbleEnabled,
                    _quickMatchRegion, _telemetryConsent, gyro, _accessibility, _game);
        }

        public string ToJson()
        {
            var builder = new StringBuilder();
            builder.Append('{');
            ControlSettingsJson.AppendAmount(builder, _versionKey, CurrentVersion);
            foreach (var value in _values)
            {
                builder.Append(',');
                ControlSettingsJson.AppendAmount(builder, KeyOf(value), Get(value));
            }

            builder.Append(',');
            ControlSettingsJson.AppendFlag(builder, _invertLookYKey, _invertLookY);
            builder.Append(',');
            ControlSettingsJson.AppendFlag(builder, _rumbleKey, _rumbleEnabled);
            builder.Append(',');
            ControlSettingsJson.AppendFlag(builder, _gyroKey, _gyro.Enabled);
            builder.Append(',');
            ControlSettingsJson.AppendAmount(builder, _gyroSensitivityKey, _gyro.SensitivityPercent);
            builder.Append(',');
            ControlSettingsJson.AppendFlag(builder, _invertGyroYKey, _gyro.InvertY);
            builder.Append(',');
            ControlSettingsJson.AppendFlag(builder, _showNetStatsKey, _showNetStats);
            builder.Append(',');
            ControlSettingsJson.AppendText(builder, _paletteKey, PaletteName(_palette));
            builder.Append(',');
            ControlSettingsJson.AppendFlag(builder, _showSubtitlesKey, _showSubtitles);
            builder.Append(',');
            ControlSettingsJson.AppendText(builder, _quickMatchRegionKey, _quickMatchRegion);
            builder.Append(',');
            ControlSettingsJson.AppendFlag(builder, _telemetryConsentKey, _telemetryConsent);
            builder.Append(',');
            ControlSettingsJson.AppendKey(builder, AccessibilityKey);
            _accessibility.WriteJson(builder);
            if (_game != null)
            {
                builder.Append(',');
                ControlSettingsJson.AppendKey(builder, GameKey);
                _game.WriteJson(builder);
            }

            builder.Append('}');
            return builder.ToString();
        }

        // ゲームの形式を渡さずに読むと、"game" も古い版の根に並ぶゲームの値も読まず、Game は null になる。
        public static ControlSettings FromJson(string json, out IReadOnlyList<string> problems)
        {
            return FromJson(json, null, out problems);
        }

        public static ControlSettings FromJson(string json, IGameControlSettingsFormat game, out IReadOnlyList<string> problems)
        {
            return FromJson(json, Default, game, out problems);
        }

        // 欠けた値や読めない値は、保存した後でゲームが変えた既定値で埋めるよう、呼ぶ側の既定値 (DefaultsFromJson でデータから読んだもの) で埋め、その範囲で確かめる。
        public static ControlSettings FromJson(
            string json,
            ControlSettings defaults,
            IGameControlSettingsFormat game,
            out IReadOnlyList<string> problems)
        {
            if (json == null)
            {
                throw new ArgumentNullException(nameof(json));
            }

            if (defaults == null)
            {
                throw new ArgumentNullException(nameof(defaults));
            }

            var found = new List<string>();
            problems = new ReadOnlyCollection<string>(found);
            var fallback = DefaultFor(defaults, game);

            object parsed;
            try
            {
                parsed = SaveJson.Parse(json);
            }
            catch (FormatException e)
            {
                found.Add("not valid JSON: " + e.Message);
                return fallback;
            }

            if (!(parsed is Dictionary<string, object> root))
            {
                found.Add("the root must be an object");
                return fallback;
            }

            // 形式が変わったときに古い解釈で読み違えないよう、読めるバージョンでなければ中身は見ない。
            if (!root.TryGetValue(_versionKey, out var versionValue))
            {
                found.Add($"missing '{_versionKey}'");
                return fallback;
            }

            if (!(versionValue is long longVersion) || longVersion < OldestReadableVersion || longVersion > CurrentVersion)
            {
                found.Add(
                    $"unsupported version {ControlSettingsJson.Describe(versionValue)} (expected {Format(OldestReadableVersion)} to {Format(CurrentVersion)})");
                return fallback;
            }

            var version = (int)longVersion;
            var hasGameSection = version >= GameSectionVersion;
            ControlSettingsJson.ReportUnknownKeys(
                root,
                key => IsRootKey(key, version) || (!hasGameSection && game != null && game.IsLegacyRootKey(key, version)),
                string.Empty,
                found);

            var amounts = (int[])fallback._amounts.Clone();
            ReadValues(root, version, fallback._limits, amounts, found);

            var showNetStats = version >= 3
                ? ControlSettingsJson.ReadFlag(root, _showNetStatsKey, string.Empty, fallback._showNetStats, found)
                : fallback._showNetStats;
            var palette = version >= 4 ? ReadPalette(root, fallback._palette, found) : fallback._palette;
            var showSubtitles = version >= 5
                ? ControlSettingsJson.ReadFlag(root, _showSubtitlesKey, string.Empty, fallback._showSubtitles, found)
                : fallback._showSubtitles;
            var hasGamepadFeel = version >= 10;
            var invertLookY = hasGamepadFeel
                ? ControlSettingsJson.ReadFlag(root, _invertLookYKey, string.Empty, fallback._invertLookY, found)
                : fallback._invertLookY;
            var rumbleEnabled = hasGamepadFeel
                ? ControlSettingsJson.ReadFlag(root, _rumbleKey, string.Empty, fallback._rumbleEnabled, found)
                : fallback._rumbleEnabled;
            var hasOnline = version >= 11;
            var region = hasOnline ? ReadRegion(root, fallback._quickMatchRegion, found) : fallback._quickMatchRegion;
            var telemetryConsent = hasOnline
                ? ControlSettingsJson.ReadFlag(root, _telemetryConsentKey, string.Empty, fallback._telemetryConsent, found)
                : fallback._telemetryConsent;
            var gyro = version >= 12 ? ReadGyro(root, fallback._limits.Gyro, fallback._gyro, found) : fallback._gyro;
            var accessibility = version >= AccessibilityVersion
                ? ReadAccessibility(root, version, fallback._accessibility, found)
                : fallback._accessibility;
            var gameSettings = game != null ? ReadGame(root, version, game, fallback._game, found) : null;
            return new ControlSettings(
                fallback._limits, amounts, showNetStats, palette, showSubtitles, invertLookY, rumbleEnabled,
                region, telemetryConsent, gyro, accessibility, gameSettings);
        }

        // ゲームのデータ (チューニングの JSON など) から、範囲と既定値を変えた既定の設定を作る。
        // 形は {"fieldOfView":{"min":60,"max":90,"default":75}, ...} で、鍵は保存と同じ名前、ジャイロの感度は "gyroSensitivity"。
        // 書かなかった値や読めない値は組み込みの範囲のままにする。
        public static ControlSettings DefaultsFromJson(string json, out IReadOnlyList<string> problems)
        {
            if (json == null)
            {
                throw new ArgumentNullException(nameof(json));
            }

            var found = new List<string>();
            problems = new ReadOnlyCollection<string>(found);

            object parsed;
            try
            {
                parsed = SaveJson.Parse(json);
            }
            catch (FormatException e)
            {
                found.Add("not valid JSON: " + e.Message);
                return Default;
            }

            if (!(parsed is Dictionary<string, object> root))
            {
                found.Add("the root must be an object");
                return Default;
            }

            ControlSettingsJson.ReportUnknownKeys(
                root,
                key => key == _gyroSensitivityKey || Array.Exists(_values, value => KeyOf(value) == key),
                string.Empty,
                found);

            var ranges = new ControlValueRange[_ranges.Length];
            foreach (var value in _values)
            {
                var index = ValueIndex(value);
                ranges[index] = ReadRange(root, KeyOf(value), _ranges[index], found);
            }

            var gyro = ReadRange(root, _gyroSensitivityKey, GyroSensitivityRange, found);
            return DefaultsWith(new RangeTable(ranges, gyro));
        }

        // 範囲は比べない。範囲はプレイヤーが選ぶ値でなくデータの決まりで、同じ値なら同じ設定として変更を知らせないため。
        public bool Equals(ControlSettings other)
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

            return _showNetStats == other._showNetStats
                && _palette == other._palette
                && _showSubtitles == other._showSubtitles
                && _invertLookY == other._invertLookY
                && _rumbleEnabled == other._rumbleEnabled
                && string.Equals(_quickMatchRegion, other._quickMatchRegion, StringComparison.Ordinal)
                && _telemetryConsent == other._telemetryConsent
                && _gyro.Equals(other._gyro)
                && _accessibility.Equals(other._accessibility)
                && Equals(_game, other._game);
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as ControlSettings);
        }

        public override int GetHashCode()
        {
            var hash = 0;
            foreach (var amount in _amounts)
            {
                hash = unchecked((hash * 31) + amount);
            }

            hash = unchecked((hash * 31) + (_showNetStats ? 1 : 0));
            hash = unchecked((hash * 31) + (int)_palette);
            hash = unchecked((hash * 31) + (_showSubtitles ? 1 : 0));
            hash = unchecked((hash * 31) + (_invertLookY ? 1 : 0));
            hash = unchecked((hash * 31) + (_rumbleEnabled ? 1 : 0));
            hash = unchecked((hash * 31) + StringComparer.Ordinal.GetHashCode(_quickMatchRegion));
            hash = unchecked((hash * 31) + (_telemetryConsent ? 1 : 0));
            hash = unchecked((hash * 31) + _gyro.GetHashCode());
            hash = unchecked((hash * 31) + _accessibility.GetHashCode());
            return unchecked((hash * 31) + (_game?.GetHashCode() ?? 0));
        }

        public override string ToString()
        {
            return ToJson();
        }

        // ゲームの形式を渡さないときは Game を読まないので、既定値が Game を持っていても null にそろえる。
        private static ControlSettings DefaultFor(ControlSettings defaults, IGameControlSettingsFormat game)
        {
            if (game == null)
            {
                return defaults.WithGame(null);
            }

            return defaults._game == null ? defaults.WithGame(game.Defaults) : defaults;
        }

        private static ControlSettings DefaultsWith(RangeTable limits)
        {
            return new ControlSettings(
                limits,
                DefaultValues(limits),
                false,
                ColorPalette.Standard,
                false,
                false,
                true,
                AutoRegion,
                false,
                // 傾けただけで視点が動くと驚くので、初期は切っておく。
                new GyroFields(false, limits.Gyro.Default, false),
                AccessibilitySettings.Default,
                null);
        }

        private static ControlValueRange ReadRange(
            Dictionary<string, object> root,
            string key,
            ControlValueRange builtIn,
            List<string> problems)
        {
            if (!root.TryGetValue(key, out var raw))
            {
                return builtIn;
            }

            if (!(raw is Dictionary<string, object> fields))
            {
                problems.Add($"'{key}' must be an object but was {ControlSettingsJson.Describe(raw)}");
                return builtIn;
            }

            ControlSettingsJson.ReportUnknownKeys(
                fields,
                name => name == _rangeMinKey || name == _rangeMaxKey || name == _rangeDefaultKey,
                key + ".",
                problems);
            if (!TryReadBound(fields, key, _rangeMinKey, builtIn.Min, problems, out var min)
                || !TryReadBound(fields, key, _rangeMaxKey, builtIn.Max, problems, out var max)
                || !TryReadBound(fields, key, _rangeDefaultKey, builtIn.Default, problems, out var defaultValue))
            {
                return builtIn;
            }

            if (min > max || defaultValue < min || defaultValue > max)
            {
                problems.Add(
                    $"'{key}' needs {_rangeMinKey} <= {_rangeDefaultKey} <= {_rangeMaxKey} but was {Format(min)}, {Format(defaultValue)}, {Format(max)}; using {Format(builtIn.Min)}, {Format(builtIn.Default)}, {Format(builtIn.Max)}");
                return builtIn;
            }

            return new ControlValueRange(min, max, defaultValue);
        }

        // 欠けた端は組み込みの値のままにし、既定値だけを変えるデータを短く書けるようにする。
        private static bool TryReadBound(
            Dictionary<string, object> fields,
            string key,
            string bound,
            int builtIn,
            List<string> problems,
            out int value)
        {
            value = builtIn;
            if (!fields.TryGetValue(bound, out var raw))
            {
                return true;
            }

            if (!(raw is long number) || number < int.MinValue || number > int.MaxValue)
            {
                problems.Add($"'{key}.{bound}' must be an integer but was {ControlSettingsJson.Describe(raw)}; using the built-in range");
                return false;
            }

            value = (int)number;
            return true;
        }

        private static bool IsRootKey(string key, int version)
        {
            foreach (var rootKey in _rootKeys)
            {
                if (rootKey.Name == key)
                {
                    return version >= rootKey.Since && version <= rootKey.Until;
                }
            }

            return false;
        }

        private static IGameControlSettings ReadGame(
            Dictionary<string, object> root,
            int version,
            IGameControlSettingsFormat game,
            IGameControlSettings fallback,
            List<string> problems)
        {
            if (version < GameSectionVersion)
            {
                return game.Read(root, version, string.Empty, problems) ?? fallback;
            }

            if (!root.TryGetValue(GameKey, out var raw))
            {
                problems.Add($"missing '{GameKey}'");
                return fallback;
            }

            if (!(raw is Dictionary<string, object> fields))
            {
                problems.Add($"'{GameKey}' must be an object but was {ControlSettingsJson.Describe(raw)}");
                return fallback;
            }

            return game.Read(fields, version, GameKey + ".", problems) ?? fallback;
        }

        private static AccessibilitySettings ReadAccessibility(
            Dictionary<string, object> root,
            int version,
            AccessibilitySettings fallback,
            List<string> problems)
        {
            if (!root.TryGetValue(AccessibilityKey, out var raw))
            {
                problems.Add($"missing '{AccessibilityKey}'");
                return fallback;
            }

            if (!(raw is Dictionary<string, object> fields))
            {
                problems.Add($"'{AccessibilityKey}' must be an object but was {ControlSettingsJson.Describe(raw)}");
                return fallback;
            }

            return AccessibilitySettings.Read(fields, version, AccessibilityKey + ".", problems);
        }

        private static void ReadValues(Dictionary<string, object> root, int version, RangeTable limits, int[] amounts, List<string> problems)
        {
            foreach (var value in _values)
            {
                var index = ValueIndex(value);
                if (version < _valueSinceVersions[index])
                {
                    continue;
                }

                amounts[index] = ControlSettingsJson.ReadAmount(root, KeyOf(value), string.Empty, limits.Values[index], amounts[index], problems);
            }
        }

        private static ColorPalette ReadPalette(Dictionary<string, object> root, ColorPalette fallback, List<string> problems)
        {
            if (!root.TryGetValue(_paletteKey, out var raw))
            {
                problems.Add($"missing '{_paletteKey}'");
                return fallback;
            }

            if (!(raw is string name) || !TryParsePalette(name, out var palette))
            {
                problems.Add(
                    $"'{_paletteKey}' must be \"{_standardPaletteName}\", \"{_redGreenPaletteName}\" or \"{_blueYellowPaletteName}\" but was {ControlSettingsJson.Describe(raw)}");
                return fallback;
            }

            return palette;
        }

        private static string ReadRegion(Dictionary<string, object> root, string fallback, List<string> problems)
        {
            if (!root.TryGetValue(_quickMatchRegionKey, out var raw))
            {
                problems.Add($"missing '{_quickMatchRegionKey}'");
                return fallback;
            }

            if (!(raw is string region) || !IsValidRegion(region))
            {
                problems.Add(
                    $"'{_quickMatchRegionKey}' must be a region name ({RegionRule()}) but was {ControlSettingsJson.Describe(raw)}");
                return fallback;
            }

            return region;
        }

        private static GyroFields ReadGyro(Dictionary<string, object> root, ControlValueRange range, GyroFields fallback, List<string> problems)
        {
            var enabled = ControlSettingsJson.ReadFlag(root, _gyroKey, string.Empty, fallback.Enabled, problems);
            var sensitivity = ControlSettingsJson.ReadAmount(
                root, _gyroSensitivityKey, string.Empty, range, fallback.SensitivityPercent, problems);
            var invertY = ControlSettingsJson.ReadFlag(root, _invertGyroYKey, string.Empty, fallback.InvertY, problems);
            return new GyroFields(enabled, sensitivity, invertY);
        }

        private static string RegionRule()
        {
            return $"1 to {Format(MaxRegionLength)} of a-z, 0-9 and '-', not starting or ending with '-'";
        }

        private float Percent(ControlValue value)
        {
            return Get(value) / 100f;
        }

        private static int[] DefaultValues(RangeTable limits)
        {
            var amounts = new int[limits.Values.Length];
            for (var i = 0; i < amounts.Length; i++)
            {
                amounts[i] = limits.Values[i].Default;
            }

            return amounts;
        }

        private static int ValueIndex(ControlValue value)
        {
            var index = Array.IndexOf(_values, value);
            if (index < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "unknown control value");
            }

            return index;
        }

        // 保存した文字列での名前。enum の名前を変えても形式が変わらないよう、ここで固定する。
        private static string KeyOf(ControlValue value)
        {
            switch (value)
            {
                case ControlValue.MouseSensitivity:
                    return _mouseSensitivityKey;
                case ControlValue.GamepadSensitivity:
                    return _gamepadSensitivityKey;
                case ControlValue.FieldOfView:
                    return _fieldOfViewKey;
                case ControlValue.CameraShakeIntensity:
                    return _cameraShakeKey;
                case ControlValue.StickDeadzone:
                    return _stickDeadzoneKey;
                case ControlValue.RumbleStrength:
                    return _rumbleStrengthKey;
                case ControlValue.UiScale:
                    return _uiScaleKey;
                default:
                    throw new ArgumentOutOfRangeException(nameof(value), value, "unknown control value");
            }
        }

        // 保存した文字列での名前。enum の名前を変えても形式が変わらないよう、ここで固定する。
        private static string PaletteName(ColorPalette palette)
        {
            switch (palette)
            {
                case ColorPalette.Standard:
                    return _standardPaletteName;
                case ColorPalette.RedGreen:
                    return _redGreenPaletteName;
                case ColorPalette.BlueYellow:
                    return _blueYellowPaletteName;
                default:
                    throw new ArgumentOutOfRangeException(nameof(palette), palette, "unknown color palette");
            }
        }

        private static bool TryParsePalette(string name, out ColorPalette palette)
        {
            switch (name)
            {
                case _standardPaletteName:
                    palette = ColorPalette.Standard;
                    return true;
                case _redGreenPaletteName:
                    palette = ColorPalette.RedGreen;
                    return true;
                case _blueYellowPaletteName:
                    palette = ColorPalette.BlueYellow;
                    return true;
                default:
                    palette = default;
                    return false;
            }
        }

        private static string Format(long number)
        {
            return ControlSettingsJson.Format(number);
        }

        // 構築子の引数を範囲の数だけ増やさないよう、まとめて持つ。
        private sealed class RangeTable
        {
            public RangeTable(ControlValueRange[] values, ControlValueRange gyro)
            {
                Values = values;
                Gyro = gyro;
            }

            public ControlValueRange[] Values { get; }

            public ControlValueRange Gyro { get; }
        }

        private readonly struct RootKey
        {
            public RootKey(string name, int since, int until = int.MaxValue)
            {
                Name = name;
                Since = since;
                Until = until;
            }

            public string Name { get; }

            public int Since { get; }

            public int Until { get; }
        }

        // 構築子の引数をジャイロの欄の数だけ増やさないよう、まとめて持つ。
        private readonly struct GyroFields : IEquatable<GyroFields>
        {
            public GyroFields(bool enabled, int sensitivityPercent, bool invertY)
            {
                Enabled = enabled;
                SensitivityPercent = sensitivityPercent;
                InvertY = invertY;
            }

            public bool Enabled { get; }

            public int SensitivityPercent { get; }

            public bool InvertY { get; }

            public bool Equals(GyroFields other)
            {
                return Enabled == other.Enabled
                    && SensitivityPercent == other.SensitivityPercent
                    && InvertY == other.InvertY;
            }

            public override bool Equals(object obj)
            {
                return obj is GyroFields other && Equals(other);
            }

            public override int GetHashCode()
            {
                var hash = Enabled ? 1 : 0;
                hash = unchecked((hash * 31) + SensitivityPercent);
                return unchecked((hash * 31) + (InvertY ? 1 : 0));
            }
        }
    }
}
