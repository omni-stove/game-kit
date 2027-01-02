using System;
using System.Globalization;

namespace GameKit.Core
{
    // 表示の文を持たないのは、言語ごとの文はゲームの文の表が持ち、ここはその表を引くキーだけを渡すため。
    public sealed class SettingsMenuItem
    {
        public const int MaxIdLength = 128;

        private SettingsMenuItem(
            string id,
            string labelKey,
            SettingsMenuItemKind kind,
            int step,
            SettingsMenuPage page = SettingsMenuPage.Pause,
            VolumeChannel channel = VolumeChannel.Master,
            ControlValue control = ControlValue.MouseSensitivity,
            AccessibilityValue accessibilityValue = AccessibilityValue.SubtitleSize,
            SettingsMenuToggle toggle = SettingsMenuToggle.InvertLookY,
            RebindSlot slot = default,
            bool irreversible = false)
        {
            Id = CheckKey(id, nameof(id));
            LabelKey = CheckKey(labelKey, nameof(labelKey));
            Kind = kind;
            Step = step;
            Page = page;
            Channel = channel;
            Control = control;
            AccessibilityValue = accessibilityValue;
            ToggleValue = toggle;
            Slot = slot;
            Irreversible = irreversible;
        }

        public string Id { get; }

        public string LabelKey { get; }

        public SettingsMenuItemKind Kind { get; }

        public int Step { get; }

        public SettingsMenuPage Page { get; }

        public VolumeChannel Channel { get; }

        public ControlValue Control { get; }

        public AccessibilityValue AccessibilityValue { get; }

        public SettingsMenuToggle ToggleValue { get; }

        public RebindSlot Slot { get; }

        // 命令 (Command) の項目だけが true になりうる。タイトルへ戻る・終了のように取り返しがつかない命令で、画面は確かめてから決定する。
        public bool Irreversible { get; }

        public bool IsValue => Kind == SettingsMenuItemKind.Volume || Kind == SettingsMenuItemKind.Control || Kind == SettingsMenuItemKind.Accessibility;

        public bool IsSwitch => Kind == SettingsMenuItemKind.Mute || Kind == SettingsMenuItemKind.Toggle;

        public static SettingsMenuItem Resume(string id, string labelKey)
        {
            return new SettingsMenuItem(id, labelKey, SettingsMenuItemKind.Resume, 0);
        }

        public static SettingsMenuItem Open(string id, string labelKey, SettingsMenuPage page)
        {
            return new SettingsMenuItem(id, labelKey, SettingsMenuItemKind.Open, 0, page: SpecGuard.Defined(page, nameof(page)));
        }

        public static SettingsMenuItem Volume(string id, string labelKey, VolumeChannel channel, int step)
        {
            return new SettingsMenuItem(id, labelKey, SettingsMenuItemKind.Volume, CheckStep(step), channel: SpecGuard.Defined(channel, nameof(channel)));
        }

        public static SettingsMenuItem Mute(string id, string labelKey, VolumeChannel channel)
        {
            return new SettingsMenuItem(id, labelKey, SettingsMenuItemKind.Mute, 0, channel: SpecGuard.Defined(channel, nameof(channel)));
        }

        public static SettingsMenuItem ControlItem(string id, string labelKey, ControlValue value, int step)
        {
            return new SettingsMenuItem(id, labelKey, SettingsMenuItemKind.Control, CheckStep(step), control: SpecGuard.Defined(value, nameof(value)));
        }

        public static SettingsMenuItem AccessibilityItem(string id, string labelKey, AccessibilityValue value, int step)
        {
            return new SettingsMenuItem(
                id, labelKey, SettingsMenuItemKind.Accessibility, CheckStep(step), accessibilityValue: SpecGuard.Defined(value, nameof(value)));
        }

        public static SettingsMenuItem Toggle(string id, string labelKey, SettingsMenuToggle toggle)
        {
            return new SettingsMenuItem(id, labelKey, SettingsMenuItemKind.Toggle, 0, toggle: SpecGuard.Defined(toggle, nameof(toggle)));
        }

        public static SettingsMenuItem Bindings(string id, string labelKey)
        {
            return new SettingsMenuItem(id, labelKey, SettingsMenuItemKind.Bindings, 0);
        }

        public static SettingsMenuItem Binding(string id, string labelKey, RebindSlot slot)
        {
            if (slot.ActionName == null)
            {
                throw new ArgumentException("slot must name an action", nameof(slot));
            }

            return new SettingsMenuItem(id, labelKey, SettingsMenuItemKind.Binding, 0, slot: slot);
        }

        public static SettingsMenuItem Reset(string id, string labelKey)
        {
            return new SettingsMenuItem(id, labelKey, SettingsMenuItemKind.Reset, 0);
        }

        public static SettingsMenuItem Back(string id, string labelKey)
        {
            return new SettingsMenuItem(id, labelKey, SettingsMenuItemKind.Back, 0);
        }

        public static SettingsMenuItem Command(string id, string labelKey)
        {
            return new SettingsMenuItem(id, labelKey, SettingsMenuItemKind.Command, 0);
        }

        public static SettingsMenuItem Command(string id, string labelKey, bool irreversible)
        {
            return new SettingsMenuItem(id, labelKey, SettingsMenuItemKind.Command, 0, irreversible: irreversible);
        }

        // 機器はキーに入れない。同じ操作のキーボードとゲームパッドの行は同じ名前で出し、機器の違いは UI が Slot.Device から示すため。
        public SettingsMenuItem BindingFor(RebindSlot slot)
        {
            if (Kind != SettingsMenuItemKind.Bindings)
            {
                throw new InvalidOperationException("only a " + nameof(SettingsMenuItemKind.Bindings) + " item expands into binding items");
            }

            var name = slot.Part == null ? slot.ActionName : slot.ActionName + "." + slot.Part;
            var device = slot.Device.ToString();
            return Binding(Id + "." + name + "." + char.ToLowerInvariant(device[0]) + device.Substring(1), LabelKey + "." + name, slot);
        }

        public override string ToString()
        {
            return Step > 0
                ? Id + " (" + Kind + ", step " + Step.ToString(CultureInfo.InvariantCulture) + ")"
                : Id + " (" + Kind + ")";
        }

        private static string CheckKey(string key, string paramName)
        {
            if (string.IsNullOrEmpty(key))
            {
                throw new ArgumentException(paramName + " must not be empty", paramName);
            }

            if (key.Length > MaxIdLength)
            {
                throw new ArgumentException(paramName + " must be at most " + MaxIdLength.ToString(CultureInfo.InvariantCulture) + " characters", paramName);
            }

            foreach (var c in key)
            {
                if (char.IsControl(c) || char.IsWhiteSpace(c))
                {
                    throw new ArgumentException(paramName + " must not contain spaces or control characters: '" + key + "'", paramName);
                }
            }

            return key;
        }

        private static int CheckStep(int step)
        {
            return SpecGuard.AtLeast(step, 1, nameof(step));
        }
    }
}
