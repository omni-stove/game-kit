using GameKit.Core;

namespace GameKit.Runtime
{
    // ポーズと設定の画面の 1 行。文は表で引いた後のもの。
    public readonly struct SettingsMenuViewRow
    {
        // 値の幅のどこにいるかを持たない行の Fill。
        public const float NoFill = -1f;

        public SettingsMenuViewRow(string id, string label, string value, SettingsMenuItemKind kind, float fill = NoFill, bool awaiting = false)
        {
            Id = id ?? string.Empty;
            Label = RubyText.BodyOf(label);
            Value = RubyText.BodyOf(value);
            Kind = kind;
            Fill = fill;
            Awaiting = awaiting;
        }

        public string Id { get; }

        public string Label { get; }

        // 今の値 (数・オンとオフ・割り当てたキー)。値を持たない行は空。
        public string Value { get; }

        public SettingsMenuItemKind Kind { get; }

        // 増減の項目が幅のどこにいるか (0〜1)。増減しない行は NoFill
        public float Fill { get; }

        // この行の割り当ての入力を待っている。
        public bool Awaiting { get; }

        // 左右 (Adjust) で値を変えられる行か。
        public bool CanStep => Kind == SettingsMenuItemKind.Volume
            || Kind == SettingsMenuItemKind.Control
            || Kind == SettingsMenuItemKind.Accessibility
            || Kind == SettingsMenuItemKind.Mute
            || Kind == SettingsMenuItemKind.Toggle;
    }
}
