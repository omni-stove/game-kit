namespace Adv.Runtime
{
    // 推理の空欄の 1 つ。文は TextLookup で引いた後のもの。
    public readonly struct DeductionRow
    {
        public DeductionRow(string prompt, string answer, bool filled)
        {
            Prompt = prompt ?? string.Empty;
            Answer = answer ?? string.Empty;
            Filled = filled;
        }

        // 空なら問いを出さない。
        public string Prompt { get; }

        // 埋めた候補の名前。まだ埋めていなければ ScreenKeys.Unfilled で引いた文
        public string Answer { get; }

        public bool Filled { get; }
    }
}
