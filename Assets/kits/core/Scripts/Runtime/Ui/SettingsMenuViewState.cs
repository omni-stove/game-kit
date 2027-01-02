using System;
using System.Collections.Generic;
using System.Globalization;
using GameKit.Core;

namespace GameKit.Runtime
{
    // ポーズと設定の画面に今見せる物。文は表で引いた後のもの。
    public sealed class SettingsMenuViewState
    {
        public const string PageKeyPrefix = SettingsMenuSpec.LabelKeyPrefix + "page.";
        public const string OnKey = SettingsMenuSpec.LabelKeyPrefix + "value.on";
        public const string OffKey = SettingsMenuSpec.LabelKeyPrefix + "value.off";
        public const string DeviceKeyPrefix = SettingsMenuSpec.LabelKeyPrefix + "device.";
        public const string WaitingKey = SettingsMenuSpec.LabelKeyPrefix + "rebind.waiting";
        public const string UnboundKey = SettingsMenuSpec.LabelKeyPrefix + "rebind.unbound";
        public const string ConflictKey = SettingsMenuSpec.LabelKeyPrefix + "rebind.conflict";

        public SettingsMenuViewState(
            SettingsMenuPage page,
            string title,
            IReadOnlyList<SettingsMenuViewRow> rows,
            int selected,
            bool awaitingBinding = false,
            string waiting = null,
            float textScale = 1f,
            bool reduceMotion = false,
            bool acceptsInput = true)
        {
            Page = page;
            Title = RubyText.BodyOf(title);
            Rows = Copy(rows);
            Selected = selected;
            AwaitingBinding = awaitingBinding;
            Waiting = RubyText.BodyOf(waiting);

            // 1 未満にしないのは、文字を小さくするのは UiScale の受け持ちで、文字の大きさの設定は大きくするだけだから。NaN も 1 にそろえる。
            TextScale = textScale >= 1f ? textScale : 1f;
            ReduceMotion = reduceMotion;
            AcceptsInput = acceptsInput && !awaitingBinding;
        }

        public SettingsMenuPage Page { get; }

        public string Title { get; }

        public IReadOnlyList<SettingsMenuViewRow> Rows { get; }

        // Rows の中の今選んでいる番号。どれも選んでいなければ範囲の外。
        public int Selected { get; }

        // 割り当てるキーの入力を待っている。待っている間、画面はほかの操作を受けない。
        public bool AwaitingBinding { get; }

        // 入力を待っていることを伝える文。待っていなければ空。
        public string Waiting { get; }

        // 文字の大きさ (AccessibilitySettings.TextScale)。1 が元の大きさ。
        public float TextScale { get; }

        // true なら開く・移るときの動きを見せない。
        public bool ReduceMotion { get; }

        // false なら入力を待っているか、確認ダイアログが上にあって、行を指しても押しても進みに渡さない。
        public bool AcceptsInput { get; }

        public static string PageKeyOf(SettingsMenuPage page)
        {
            return PageKeyPrefix + LowerFirst(SpecGuard.Defined(page, nameof(page)).ToString());
        }

        public static string DeviceKeyOf(InputDeviceKind device)
        {
            return DeviceKeyPrefix + LowerFirst(SpecGuard.Defined(device, nameof(device)).ToString());
        }

        // 開いている menu の今のページを text で引く。bindingDisplay は割り当てたキーの名前を返し、null なら割り当ての行に名前を出さない。
        public static SettingsMenuViewState Look(
            SettingsMenu menu,
            TextLookup text,
            Func<RebindSlot, string> bindingDisplay = null,
            bool acceptsInput = true)
        {
            if (menu == null)
            {
                throw new ArgumentNullException(nameof(menu));
            }

            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            if (!menu.IsOpen)
            {
                throw new InvalidOperationException("the settings menu is closed, so there is no page to show");
            }

            var page = menu.Page.GetValueOrDefault();
            var waiting = menu.IsAwaitingBinding ? text.Get(WaitingKey) : string.Empty;
            var items = menu.Items;
            var rows = new SettingsMenuViewRow[items.Count];
            for (var i = 0; i < rows.Length; i++)
            {
                rows[i] = RowOf(menu, items[i], text, bindingDisplay, waiting);
            }

            var accessibility = menu.Controls.Accessibility;
            return new SettingsMenuViewState(
                page,
                text.Get(PageKeyOf(page)),
                rows,
                menu.Focus,
                menu.IsAwaitingBinding,
                waiting,
                accessibility.TextScale,
                accessibility.ReduceMotion,
                acceptsInput);
        }

        private static SettingsMenuViewRow RowOf(
            SettingsMenu menu,
            SettingsMenuItem item,
            TextLookup text,
            Func<RebindSlot, string> bindingDisplay,
            string waiting)
        {
            var label = text.Get(item.LabelKey);
            switch (item.Kind)
            {
                case SettingsMenuItemKind.Volume:
                case SettingsMenuItemKind.Control:
                case SettingsMenuItemKind.Accessibility:
                    var amount = menu.ValueOf(item);
                    var range = menu.RangeOf(item);
                    var fill = range.Max > range.Min ? (amount - range.Min) / (float)(range.Max - range.Min) : 1f;
                    return new SettingsMenuViewRow(item.Id, label, amount.ToString(CultureInfo.InvariantCulture), item.Kind, fill);
                case SettingsMenuItemKind.Mute:
                case SettingsMenuItemKind.Toggle:
                    return new SettingsMenuViewRow(item.Id, label, text.Get(menu.IsOn(item) ? OnKey : OffKey), item.Kind);
                case SettingsMenuItemKind.Binding:
                    var awaiting = menu.IsAwaitingBinding && menu.AwaitingSlot == item.Slot;
                    var value = awaiting ? waiting : BindingValue(menu, item.Slot, text, bindingDisplay);
                    return new SettingsMenuViewRow(item.Id, label, value, item.Kind, awaiting: awaiting);
                default:
                    return new SettingsMenuViewRow(item.Id, label, string.Empty, item.Kind);
            }
        }

        // 同じ操作のキーボードとパッドの行は同じ名前で並ぶので、どちらの機器の割り当てかを値の前に添える。
        private static string BindingValue(SettingsMenu menu, RebindSlot slot, TextLookup text, Func<RebindSlot, string> bindingDisplay)
        {
            var key = bindingDisplay?.Invoke(slot);
            if (bindingDisplay != null && string.IsNullOrEmpty(key))
            {
                key = text.Get(UnboundKey);
            }

            var value = text.Get(DeviceKeyOf(slot.Device));
            if (!string.IsNullOrEmpty(key))
            {
                value += "  " + key;
            }

            if (menu.ConflictsOf(slot).Count > 0)
            {
                value += "  (" + text.Get(ConflictKey) + ")";
            }

            return value;
        }

        private static string LowerFirst(string name)
        {
            return char.ToLowerInvariant(name[0]) + name.Substring(1);
        }

        // 呼び出し側が後で並びを書き換えても、渡した後の見た目を変えないよう写す。
        private static IReadOnlyList<SettingsMenuViewRow> Copy(IReadOnlyList<SettingsMenuViewRow> rows)
        {
            if (rows == null || rows.Count == 0)
            {
                return Array.Empty<SettingsMenuViewRow>();
            }

            var copy = new SettingsMenuViewRow[rows.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                copy[i] = rows[i];
            }

            return Array.AsReadOnly(copy);
        }
    }
}
