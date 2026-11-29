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

        private static readonly ControlValue[] _values =
        {
            ControlValue.MouseSensitivity,
            ControlValue.GamepadSensitivity,
            ControlValue.FieldOfView,
            ControlValue.MasterVolume,
            ControlValue.EffectsVolume,
            ControlValue.CameraShakeIntensity,
            ControlValue.StickDeadzone,
            ControlValue.RumbleStrength,
            ControlValue.UiScale,
            ControlValue.MusicVolume,
        };

        private static readonly ControlValueRange[] _ranges =
        {
            new ControlValueRange(10, 500, 100),
            new ControlValueRange(10, 500, 100),
            // 縦の視野角。60 は Unity のカメラの既定値で、今までの見え方を初期値にする。90 を超えると周りが大きく歪む。
            new ControlValueRange(60, 90, 60),
            new ControlValueRange(0, 100, 100),
            new ControlValueRange(0, 100, 100),
            new ControlValueRange(0, 100, 100),
            // 0.125 を整数で持てるよう ‰ にする。0.125 は Input System のスティックの既定のデッドゾーンで、今までの効き方を初期値にする。
            new ControlValueRange(0, 500, 125),
            new ControlValueRange(0, 100, 100),
            // 80 未満では HUD の小さな文字が読めず、150 を超えると参照解像度の画面に枠が収まらない。
            new ControlValueRange(80, 150, 100),
            new ControlValueRange(0, 100, 100),
        };

        // ControlValue に入れないのは、ジャイロの感度は On/Off などと GyroFields にまとめて持ち、設定画面でもジャイロの無い機器では一緒に触れなくするため。
        // Default が GyroFields.Default で読むので、Default より前に置く。
        public static ControlValueRange GyroSensitivityRange { get; } = new ControlValueRange(10, 500, 100);

        // 古い形式に無い値を、欠けた値として警告しないために、その値を書き始めた形式のバージョンを持つ。
        private static readonly int[] _valueSinceVersions = { 2, 2, 2, 2, 2, 7, 10, 10, 13, 14 };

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

        public static ControlSettings Default { get; } = new ControlSettings(
            DefaultValues(),
            false,
            ColorPalette.Standard,
            false,
            false,
            true,
            AutoRegion,
            false,
            GyroFields.Default,
            AccessibilitySettings.Default,
            null);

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

        public float MasterVolume => Percent(ControlValue.MasterVolume);

        public float EffectsVolume => Percent(ControlValue.EffectsVolume);

        public float MusicVolume => Percent(ControlValue.MusicVolume);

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
            var range = _ranges[index];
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
                amounts, _showNetStats, _palette, _showSubtitles, _invertLookY, _rumbleEnabled,
                _quickMatchRegion, _telemetryConsent, _gyro, _accessibility, _game);
        }

        public ControlSettings WithShowNetStats(bool show)
        {
            return show == _showNetStats
                ? this
                : new ControlSettings(
                    _amounts, show, _palette, _showSubtitles, _invertLookY, _rumbleEnabled,
                    _quickMatchRegion, _telemetryConsent, _gyro, _accessibility, _game);
        }

        public ControlSettings WithPalette(ColorPalette palette)
        {
            PaletteName(palette);
            return palette == _palette
                ? this
                : new ControlSettings(
                    _amounts, _showNetStats, palette, _showSubtitles, _invertLookY, _rumbleEnabled,
                    _quickMatchRegion, _telemetryConsent, _gyro, _accessibility, _game);
        }

        public ControlSettings WithShowSubtitles(bool show)
        {
            return show == _showSubtitles
                ? this
                : new ControlSettings(
                    _amounts, _showNetStats, _palette, show, _invertLookY, _rumbleEnabled,
                    _quickMatchRegion, _telemetryConsent, _gyro, _accessibility, _game);
        }

        public ControlSettings WithInvertLookY(bool invert)
        {
            return invert == _invertLookY
                ? this
                : new ControlSettings(
                    _amounts, _showNetStats, _palette, _showSubtitles, invert, _rumbleEnabled,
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
                    _amounts, _showNetStats, _palette, _showSubtitles, _invertLookY, enabled,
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

        public ControlSettings WithMusicVolume(int percent)
        {
            return With(ControlValue.MusicVolume, percent);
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
                    _amounts, _showNetStats, _palette, _showSubtitles, _invertLookY, _rumbleEnabled,
                    region, _telemetryConsent, _gyro, _accessibility, _game);
        }

        public ControlSettings WithTelemetryConsent(bool consent)
        {
            return consent == _telemetryConsent
                ? this
                : new ControlSettings(
                    _amounts, _showNetStats, _palette, _showSubtitles, _invertLookY, _rumbleEnabled,
                    _quickMatchRegion, consent, _gyro, _accessibility, _game);
        }

        public ControlSettings WithGyroEnabled(bool enabled)
        {
            return WithGyro(new GyroFields(enabled, _gyro.SensitivityPercent, _gyro.InvertY));
        }

        public ControlSettings WithGyroSensitivity(int percent)
        {
            if (!GyroSensitivityRange.Contains(percent))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(percent),
                    percent,
                    $"{_gyroSensitivityKey} must be between {Format(GyroSensitivityRange.Min)} and {Format(GyroSensitivityRange.Max)}");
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
                    _amounts, _showNetStats, _palette, _showSubtitles, _invertLookY, _rumbleEnabled,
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
                    _amounts, _showNetStats, _palette, _showSubtitles, _invertLookY, _rumbleEnabled,
                    _quickMatchRegion, _telemetryConsent, _gyro, accessibility, _game);
        }

        private ControlSettings WithGyro(GyroFields gyro)
        {
            return gyro.Equals(_gyro)
                ? this
                : new ControlSettings(
                    _amounts, _showNetStats, _palette, _showSubtitles, _invertLookY, _rumbleEnabled,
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
            if (json == null)
            {
                throw new ArgumentNullException(nameof(json));
            }

            var found = new List<string>();
            problems = new ReadOnlyCollection<string>(found);
            var fallback = DefaultFor(game);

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

            var amounts = (int[])Default._amounts.Clone();
            ReadValues(root, version, amounts, found);

            var showNetStats = version >= 3
                ? ControlSettingsJson.ReadFlag(root, _showNetStatsKey, string.Empty, Default._showNetStats, found)
                : Default._showNetStats;
            var palette = version >= 4 ? ReadPalette(root, found) : Default._palette;
            var showSubtitles = version >= 5
                ? ControlSettingsJson.ReadFlag(root, _showSubtitlesKey, string.Empty, Default._showSubtitles, found)
                : Default._showSubtitles;
            var hasGamepadFeel = version >= 10;
            var invertLookY = hasGamepadFeel
                ? ControlSettingsJson.ReadFlag(root, _invertLookYKey, string.Empty, Default._invertLookY, found)
                : Default._invertLookY;
            var rumbleEnabled = hasGamepadFeel
                ? ControlSettingsJson.ReadFlag(root, _rumbleKey, string.Empty, Default._rumbleEnabled, found)
                : Default._rumbleEnabled;
            var hasOnline = version >= 11;
            var region = hasOnline ? ReadRegion(root, found) : Default._quickMatchRegion;
            var telemetryConsent = hasOnline
                ? ControlSettingsJson.ReadFlag(root, _telemetryConsentKey, string.Empty, Default._telemetryConsent, found)
                : Default._telemetryConsent;
            var gyro = version >= 12 ? ReadGyro(root, found) : Default._gyro;
            var accessibility = version >= AccessibilityVersion ? ReadAccessibility(root, version, found) : Default._accessibility;
            var gameSettings = game != null ? ReadGame(root, version, game, found) : null;
            return new ControlSettings(
                amounts, showNetStats, palette, showSubtitles, invertLookY, rumbleEnabled,
                region, telemetryConsent, gyro, accessibility, gameSettings);
        }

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

        private static ControlSettings DefaultFor(IGameControlSettingsFormat game)
        {
            return game == null ? Default : Default.WithGame(game.Defaults);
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
            List<string> problems)
        {
            if (version < GameSectionVersion)
            {
                return game.Read(root, version, string.Empty, problems) ?? game.Defaults;
            }

            if (!root.TryGetValue(GameKey, out var raw))
            {
                problems.Add($"missing '{GameKey}'");
                return game.Defaults;
            }

            if (!(raw is Dictionary<string, object> fields))
            {
                problems.Add($"'{GameKey}' must be an object but was {ControlSettingsJson.Describe(raw)}");
                return game.Defaults;
            }

            return game.Read(fields, version, GameKey + ".", problems) ?? game.Defaults;
        }

        private static AccessibilitySettings ReadAccessibility(Dictionary<string, object> root, int version, List<string> problems)
        {
            if (!root.TryGetValue(AccessibilityKey, out var raw))
            {
                problems.Add($"missing '{AccessibilityKey}'");
                return Default._accessibility;
            }

            if (!(raw is Dictionary<string, object> fields))
            {
                problems.Add($"'{AccessibilityKey}' must be an object but was {ControlSettingsJson.Describe(raw)}");
                return Default._accessibility;
            }

            return AccessibilitySettings.Read(fields, version, AccessibilityKey + ".", problems);
        }

        private static void ReadValues(Dictionary<string, object> root, int version, int[] amounts, List<string> problems)
        {
            foreach (var value in _values)
            {
                var index = ValueIndex(value);
                if (version < _valueSinceVersions[index])
                {
                    continue;
                }

                amounts[index] = ControlSettingsJson.ReadAmount(root, KeyOf(value), string.Empty, _ranges[index], amounts[index], problems);
            }
        }

        private static ColorPalette ReadPalette(Dictionary<string, object> root, List<string> problems)
        {
            if (!root.TryGetValue(_paletteKey, out var raw))
            {
                problems.Add($"missing '{_paletteKey}'");
                return Default._palette;
            }

            if (!(raw is string name) || !TryParsePalette(name, out var palette))
            {
                problems.Add(
                    $"'{_paletteKey}' must be \"{_standardPaletteName}\", \"{_redGreenPaletteName}\" or \"{_blueYellowPaletteName}\" but was {ControlSettingsJson.Describe(raw)}");
                return Default._palette;
            }

            return palette;
        }

        private static string ReadRegion(Dictionary<string, object> root, List<string> problems)
        {
            if (!root.TryGetValue(_quickMatchRegionKey, out var raw))
            {
                problems.Add($"missing '{_quickMatchRegionKey}'");
                return Default._quickMatchRegion;
            }

            if (!(raw is string region) || !IsValidRegion(region))
            {
                problems.Add(
                    $"'{_quickMatchRegionKey}' must be a region name ({RegionRule()}) but was {ControlSettingsJson.Describe(raw)}");
                return Default._quickMatchRegion;
            }

            return region;
        }

        private static GyroFields ReadGyro(Dictionary<string, object> root, List<string> problems)
        {
            var fallback = Default._gyro;
            var enabled = ControlSettingsJson.ReadFlag(root, _gyroKey, string.Empty, fallback.Enabled, problems);
            var sensitivity = ControlSettingsJson.ReadAmount(
                root, _gyroSensitivityKey, string.Empty, GyroSensitivityRange, fallback.SensitivityPercent, problems);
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

        private static int[] DefaultValues()
        {
            var amounts = new int[_ranges.Length];
            for (var i = 0; i < _ranges.Length; i++)
            {
                amounts[i] = _ranges[i].Default;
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
                case ControlValue.MasterVolume:
                    return _masterVolumeKey;
                case ControlValue.EffectsVolume:
                    return _effectsVolumeKey;
                case ControlValue.CameraShakeIntensity:
                    return _cameraShakeKey;
                case ControlValue.StickDeadzone:
                    return _stickDeadzoneKey;
                case ControlValue.RumbleStrength:
                    return _rumbleStrengthKey;
                case ControlValue.UiScale:
                    return _uiScaleKey;
                case ControlValue.MusicVolume:
                    return _musicVolumeKey;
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
            // 傾けただけで視点が動くと驚くので、初期は切っておく。
            // static readonly のフィールドにすると、Mono がこの型の静的初期化を ControlSettings の静的初期化より先に走らせ、
            // まだ入っていない GyroSensitivityRange (感度 0) で作ってしまうので、読むたびに作る。
            public static GyroFields Default => new GyroFields(false, GyroSensitivityRange.Default, false);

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
