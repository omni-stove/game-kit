using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;
using GameKit.Core;

namespace Shooter.Core
{
    // GameKit.Core の ControlSettings の Game に入れて持つ。ジャイロの On/Off などどのジャンルでも使う値は ControlSettings が持つ。
    public sealed class ShooterControlSettings : IGameControlSettings, IEquatable<ShooterControlSettings>
    {
        private const string _keyboardMouseKey = "keyboardMouse";
        private const string _gamepadKey = "gamepad";
        private const string _sprintKey = "sprint";
        private const string _crouchKey = "crouch";
        private const string _aimKey = "aim";
        private const string _adsSensitivityKey = "adsSensitivity";
        private const string _viewmodelMotionKey = "viewmodelMotion";
        private const string _showBloodKey = "showBlood";
        private const string _aimAssistKey = "aimAssist";
        private const string _gyroAimOnlyKey = "gyroAimOnly";

        private static readonly InputDeviceKind[] _devices = { InputDeviceKind.KeyboardMouse, InputDeviceKind.Gamepad };
        private static readonly HoldAction[] _actions = { HoldAction.Sprint, HoldAction.Crouch, HoldAction.Aim };
        private static readonly string[] _actionKeys = { _sprintKey, _crouchKey, _aimKey };

        private static readonly ShooterControlValue[] _values =
        {
            ShooterControlValue.AdsSensitivity,
            ShooterControlValue.ViewmodelMotionIntensity,
        };

        private static readonly ControlValueRange[] _ranges =
        {
            new ControlValueRange(10, 200, 100),
            new ControlValueRange(0, 100, 100),
        };

        // 古い形式に無い値を、欠けた値として警告しないために、その値を書き始めた形式のバージョンを持つ。
        private static readonly int[] _valueSinceVersions = { 2, 7 };

        private static readonly string[] _sectionKeys =
        {
            _keyboardMouseKey, _gamepadKey, _adsSensitivityKey, _viewmodelMotionKey, _showBloodKey, _aimAssistKey, _gyroAimOnlyKey,
        };

        // ゲームパッドはスティックを押し込み続けにくいのでダッシュとしゃがみを Toggle にし、ADS はトリガーなので Hold にする。
        public static ShooterControlSettings Default { get; } = new ShooterControlSettings(
            new[]
            {
                HoldMode.Hold, HoldMode.Hold, HoldMode.Hold,
                HoldMode.Toggle, HoldMode.Toggle, HoldMode.Hold,
            },
            DefaultValues(),
            true,
            true,
            false);

        public static IGameControlSettingsFormat Format { get; } = new SectionFormat();

        public static ControlSettings DefaultControlSettings { get; } = ControlSettings.Default.WithGame(Default);

        public static IReadOnlyList<ShooterControlValue> Values { get; } = new ReadOnlyCollection<ShooterControlValue>(_values);

        private readonly HoldMode[] _modes;

        private readonly int[] _amounts;

        private readonly bool _showBlood;

        private readonly bool _aimAssist;

        private readonly bool _gyroAimOnly;

        private ShooterControlSettings(HoldMode[] modes, int[] amounts, bool showBlood, bool aimAssist, bool gyroAimOnly)
        {
            _modes = modes;
            _amounts = amounts;
            _showBlood = showBlood;
            _aimAssist = aimAssist;
            _gyroAimOnly = gyroAimOnly;
        }

        public static ControlValueRange RangeOf(ShooterControlValue value)
        {
            return _ranges[ValueIndex(value)];
        }

        public HoldMode Get(InputDeviceKind device, HoldAction action)
        {
            return _modes[Index(device, action)];
        }

        public int Get(ShooterControlValue value)
        {
            return _amounts[ValueIndex(value)];
        }

        public float AdsSensitivity => Get(ShooterControlValue.AdsSensitivity) / 100f;

        public float ViewmodelMotionIntensity => Get(ShooterControlValue.ViewmodelMotionIntensity) / 100f;

        public bool ShowBlood => _showBlood;

        public bool AimAssist => _aimAssist;

        public bool GyroAimOnly => _gyroAimOnly;

        // ジャイロの On/Off は ControlSettings が持つので受け取る。照準中だけ効かせるかはシューターの決まり。
        public bool IsGyroActive(ControlSettings settings, bool aiming)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            return settings.GyroEnabled && (!_gyroAimOnly || aiming);
        }

        public ShooterControlSettings With(InputDeviceKind device, HoldAction action, HoldMode mode)
        {
            if (mode != HoldMode.Hold && mode != HoldMode.Toggle)
            {
                throw new ArgumentOutOfRangeException(nameof(mode), mode, "unknown hold mode");
            }

            var index = Index(device, action);
            if (_modes[index] == mode)
            {
                return this;
            }

            var modes = (HoldMode[])_modes.Clone();
            modes[index] = mode;
            return new ShooterControlSettings(modes, _amounts, _showBlood, _aimAssist, _gyroAimOnly);
        }

        public ShooterControlSettings With(ShooterControlValue value, int amount)
        {
            var index = ValueIndex(value);
            var range = _ranges[index];
            if (!range.Contains(amount))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(amount),
                    amount,
                    $"{KeyOf(value)} must be between {ControlSettingsJson.Format(range.Min)} and {ControlSettingsJson.Format(range.Max)}");
            }

            if (_amounts[index] == amount)
            {
                return this;
            }

            var amounts = (int[])_amounts.Clone();
            amounts[index] = amount;
            return new ShooterControlSettings(_modes, amounts, _showBlood, _aimAssist, _gyroAimOnly);
        }

        public ShooterControlSettings WithShowBlood(bool show)
        {
            return show == _showBlood ? this : new ShooterControlSettings(_modes, _amounts, show, _aimAssist, _gyroAimOnly);
        }

        public ShooterControlSettings WithAimAssist(bool enabled)
        {
            return enabled == _aimAssist ? this : new ShooterControlSettings(_modes, _amounts, _showBlood, enabled, _gyroAimOnly);
        }

        public ShooterControlSettings WithGyroAimOnly(bool aimOnly)
        {
            return aimOnly == _gyroAimOnly ? this : new ShooterControlSettings(_modes, _amounts, _showBlood, _aimAssist, aimOnly);
        }

        public void WriteJson(StringBuilder builder)
        {
            if (builder == null)
            {
                throw new ArgumentNullException(nameof(builder));
            }

            builder.Append('{');
            for (var d = 0; d < _devices.Length; d++)
            {
                if (d > 0)
                {
                    builder.Append(',');
                }

                ControlSettingsJson.AppendKey(builder, DeviceKey(_devices[d])).Append('{');
                for (var a = 0; a < _actions.Length; a++)
                {
                    if (a > 0)
                    {
                        builder.Append(',');
                    }

                    ControlSettingsJson.AppendText(builder, _actionKeys[a], ControlSettingsJson.HoldModeName(Get(_devices[d], _actions[a])));
                }

                builder.Append('}');
            }

            foreach (var value in _values)
            {
                builder.Append(',');
                ControlSettingsJson.AppendAmount(builder, KeyOf(value), Get(value));
            }

            builder.Append(',');
            ControlSettingsJson.AppendFlag(builder, _showBloodKey, _showBlood);
            builder.Append(',');
            ControlSettingsJson.AppendFlag(builder, _aimAssistKey, _aimAssist);
            builder.Append(',');
            ControlSettingsJson.AppendFlag(builder, _gyroAimOnlyKey, _gyroAimOnly);
            builder.Append('}');
        }

        public string ToJson()
        {
            var builder = new StringBuilder();
            WriteJson(builder);
            return builder.ToString();
        }

        public bool Equals(ShooterControlSettings other)
        {
            if (other is null)
            {
                return false;
            }

            for (var i = 0; i < _modes.Length; i++)
            {
                if (_modes[i] != other._modes[i])
                {
                    return false;
                }
            }

            for (var i = 0; i < _amounts.Length; i++)
            {
                if (_amounts[i] != other._amounts[i])
                {
                    return false;
                }
            }

            return _showBlood == other._showBlood && _aimAssist == other._aimAssist && _gyroAimOnly == other._gyroAimOnly;
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as ShooterControlSettings);
        }

        public override int GetHashCode()
        {
            var hash = 0;
            foreach (var mode in _modes)
            {
                hash = (hash << 1) | (int)mode;
            }

            foreach (var amount in _amounts)
            {
                hash = unchecked((hash * 31) + amount);
            }

            hash = unchecked((hash * 31) + (_showBlood ? 1 : 0));
            hash = unchecked((hash * 31) + (_aimAssist ? 1 : 0));
            return unchecked((hash * 31) + (_gyroAimOnly ? 1 : 0));
        }

        public override string ToString()
        {
            return ToJson();
        }

        private static ShooterControlSettings Read(
            IReadOnlyDictionary<string, object> fields,
            int version,
            string path,
            ICollection<string> problems)
        {
            if (fields == null)
            {
                throw new ArgumentNullException(nameof(fields));
            }

            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }

            path ??= string.Empty;
            if (version >= ControlSettings.GameSectionVersion)
            {
                ControlSettingsJson.ReportUnknownKeys(fields, key => Array.IndexOf(_sectionKeys, key) >= 0, path, problems);
            }

            var modes = (HoldMode[])Default._modes.Clone();
            ReadModes(fields, path, modes, problems);

            var amounts = (int[])Default._amounts.Clone();
            foreach (var value in _values)
            {
                var index = ValueIndex(value);
                if (version >= _valueSinceVersions[index])
                {
                    amounts[index] = ControlSettingsJson.ReadAmount(fields, KeyOf(value), path, _ranges[index], amounts[index], problems);
                }
            }

            var showBlood = version >= 7
                ? ControlSettingsJson.ReadFlag(fields, _showBloodKey, path, Default._showBlood, problems)
                : Default._showBlood;
            var aimAssist = version >= 9
                ? ControlSettingsJson.ReadFlag(fields, _aimAssistKey, path, Default._aimAssist, problems)
                : Default._aimAssist;
            var gyroAimOnly = version >= 12
                ? ControlSettingsJson.ReadFlag(fields, _gyroAimOnlyKey, path, Default._gyroAimOnly, problems)
                : Default._gyroAimOnly;
            return new ShooterControlSettings(modes, amounts, showBlood, aimAssist, gyroAimOnly);
        }

        // 版 14 までの根に、版ごとに書いていたシューターのキー。版 15 からは "game" の下に書く。
        private static bool IsLegacyRootKey(string key, int version)
        {
            if (version >= ControlSettings.GameSectionVersion)
            {
                return false;
            }

            switch (key)
            {
                case _keyboardMouseKey:
                case _gamepadKey:
                    return version >= 1;
                case _adsSensitivityKey:
                    return version >= 2;
                case _viewmodelMotionKey:
                case _showBloodKey:
                    return version >= 7;
                case _aimAssistKey:
                    return version >= 9;
                case _gyroAimOnlyKey:
                    return version >= 12;
                default:
                    return false;
            }
        }

        private static void ReadModes(IReadOnlyDictionary<string, object> fields, string path, HoldMode[] modes, ICollection<string> problems)
        {
            foreach (var device in _devices)
            {
                var deviceKey = DeviceKey(device);
                if (!fields.TryGetValue(deviceKey, out var deviceValue))
                {
                    problems.Add($"missing '{path}{deviceKey}'");
                    continue;
                }

                if (!(deviceValue is Dictionary<string, object> actions))
                {
                    problems.Add($"'{path}{deviceKey}' must be an object");
                    continue;
                }

                var devicePath = path + deviceKey + ".";
                ControlSettingsJson.ReportUnknownKeys(actions, key => Array.IndexOf(_actionKeys, key) >= 0, devicePath, problems);
                for (var a = 0; a < _actions.Length; a++)
                {
                    var index = Index(device, _actions[a]);
                    modes[index] = ControlSettingsJson.ReadHoldMode(actions, _actionKeys[a], devicePath, modes[index], problems);
                }
            }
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

        private static int Index(InputDeviceKind device, HoldAction action)
        {
            int deviceIndex;
            switch (device)
            {
                case InputDeviceKind.KeyboardMouse:
                    deviceIndex = 0;
                    break;
                case InputDeviceKind.Gamepad:
                    deviceIndex = 1;
                    break;
                // 自分の押し方を持たないのは、タッチの操作は画面上のパッドのボタンを押すので、パッドと同じ押し方で効くため。保存の形も変えずに済む。
                case InputDeviceKind.Touch:
                    deviceIndex = 1;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(device), device, "unknown input device kind");
            }

            int actionIndex;
            switch (action)
            {
                case HoldAction.Sprint:
                    actionIndex = 0;
                    break;
                case HoldAction.Crouch:
                    actionIndex = 1;
                    break;
                case HoldAction.Aim:
                    actionIndex = 2;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(action), action, "unknown hold action");
            }

            return (deviceIndex * _actions.Length) + actionIndex;
        }

        private static int ValueIndex(ShooterControlValue value)
        {
            var index = Array.IndexOf(_values, value);
            if (index < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "unknown shooter control value");
            }

            return index;
        }

        // 保存した文字列での名前。enum の名前を変えても形式が変わらないよう、ここで固定する。
        private static string DeviceKey(InputDeviceKind device)
        {
            return device == InputDeviceKind.Gamepad ? _gamepadKey : _keyboardMouseKey;
        }

        private static string KeyOf(ShooterControlValue value)
        {
            switch (value)
            {
                case ShooterControlValue.AdsSensitivity:
                    return _adsSensitivityKey;
                case ShooterControlValue.ViewmodelMotionIntensity:
                    return _viewmodelMotionKey;
                default:
                    throw new ArgumentOutOfRangeException(nameof(value), value, "unknown shooter control value");
            }
        }

        private sealed class SectionFormat : IGameControlSettingsFormat
        {
            public IGameControlSettings Defaults => Default;

            public IGameControlSettings Read(
                IReadOnlyDictionary<string, object> fields,
                int version,
                string path,
                ICollection<string> problems)
            {
                return ShooterControlSettings.Read(fields, version, path, problems);
            }

            public bool IsLegacyRootKey(string key, int version)
            {
                return ShooterControlSettings.IsLegacyRootKey(key, version);
            }
        }
    }
}
