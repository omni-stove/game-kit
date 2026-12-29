using GameKit.Core;

namespace GameKit.Runtime
{
    // 一覧の 1 行。文は TextLookup で引いた後のもの。Value は消費・持っている数・値段のような添える文で、空なら出さない。
    public readonly struct ListMenuRow
    {
        public ListMenuRow(string label, string value = null, bool enabled = true)
        {
            // 話者名と同じキーの名前も来るので、ルビを出さないここで記法を除く。
            Label = RubyText.BodyOf(label);
            Value = RubyText.BodyOf(value);
            Enabled = enabled;
        }

        public string Label { get; }

        public string Value { get; }

        // false なら選べない項目として薄く見せる。
        public bool Enabled { get; }
    }
}
