using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public static class ButtonGlyphJson
    {
        public const string ResourcePath = "Tuning/button-glyphs";

        public const string ActionsItem = "actions";
        public const string PathsItem = "paths";
        public const string FallbackOrderItem = "fallbackOrder";

        public const string ActionItem = "action";
        public const string DeviceItem = "device";
        public const string KeyItem = "key";
        public const string PathItem = "path";

        public const string KeyboardMouseName = "keyboardMouse";
        public const string GamepadName = "gamepad";
        public const string TouchName = "touch";

        private const string _kind = "button glyphs JSON";

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[] { ActionsItem, PathsItem, FallbackOrderItem };

        public static IReadOnlyList<string> ActionItemNames { get; } = new[] { ActionItem, DeviceItem, KeyItem };

        public static IReadOnlyList<string> PathItemNames { get; } = new[] { PathItem, KeyItem };

        public static ButtonGlyphSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var actions = SpecJsonReader.ReadList(fields, ActionsItem, ActionItemNames, ReadAction);
                var paths = SpecJsonReader.ReadList(fields, PathsItem, PathItemNames, ReadPath);
                var order = SpecJsonReader.ReadStrings(fields, FallbackOrderItem);
                return SpecJsonReader.Build(fields, ItemNames, () => new ButtonGlyphSpec(
                    (IReadOnlyList<ButtonGlyphEntry>)actions ?? ButtonGlyphSpec.Default.Actions,
                    (IReadOnlyList<ButtonGlyphPath>)paths ?? ButtonGlyphSpec.Default.Paths,
                    order == null ? ButtonGlyphSpec.DefaultFallbackOrder : ParseDevices(order)));
            });
        }

        public static string DeviceName(InputDeviceKind device)
        {
            switch (device)
            {
                case InputDeviceKind.KeyboardMouse:
                    return KeyboardMouseName;
                case InputDeviceKind.Gamepad:
                    return GamepadName;
                case InputDeviceKind.Touch:
                    return TouchName;
                default:
                    throw new ArgumentOutOfRangeException(nameof(device), device, "not an input device kind");
            }
        }

        // 綴りの違いを読み込みで止めたいので、enum の名前ではなく決めた名前だけを大文字小文字まで合わせて受ける。
        public static bool TryParseDevice(string name, out InputDeviceKind device)
        {
            switch (name?.Trim())
            {
                case KeyboardMouseName:
                    device = InputDeviceKind.KeyboardMouse;
                    return true;
                case GamepadName:
                    device = InputDeviceKind.Gamepad;
                    return true;
                case TouchName:
                    device = InputDeviceKind.Touch;
                    return true;
                default:
                    device = default;
                    return false;
            }
        }

        private static ButtonGlyphEntry ReadAction(ServerDataJson.Fields entry)
        {
            var device = SpecJsonReader.RequireText(entry, DeviceItem);
            return new ButtonGlyphEntry(
                SpecJsonReader.RequireText(entry, ActionItem),
                ParseDevice(device, DeviceItem),
                SpecJsonReader.RequireText(entry, KeyItem));
        }

        private static ButtonGlyphPath ReadPath(ServerDataJson.Fields entry)
        {
            return new ButtonGlyphPath(SpecJsonReader.RequireText(entry, PathItem), SpecJsonReader.RequireText(entry, KeyItem));
        }

        private static InputDeviceKind[] ParseDevices(List<string> names)
        {
            var devices = new InputDeviceKind[names.Count];
            for (var i = 0; i < devices.Length; i++)
            {
                devices[i] = ParseDevice(names[i], FallbackOrderItem);
            }

            return devices;
        }

        private static InputDeviceKind ParseDevice(string name, string item)
        {
            if (TryParseDevice(name, out var device))
            {
                return device;
            }

            throw new ArgumentException($"'{name}' is not a device; use '{KeyboardMouseName}', '{GamepadName}' or '{TouchName}'", item);
        }
    }
}
