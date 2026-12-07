namespace GameKit.Runtime
{
    // 一覧の 1 行。文は TextLookup で引いた後のもの。Value は消費・持っている数・値段のような添える文で、空なら出さない。
    public readonly struct ListMenuRow
    {
        public ListMenuRow(string label, string value = null, bool enabled = true)
        {
            Label = label ?? string.Empty;
            Value = value ?? string.Empty;
            Enabled = enabled;
        }

        public string Label { get; }

        public string Value { get; }

        // false なら選べない項目として薄く見せる。
        public bool Enabled { get; }
    }
}
