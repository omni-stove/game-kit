namespace Adv.Core
{
    // 遊び手の操作を例外にせず断る理由。画面は押した操作をこれで受け流すか、効かない音を出す。
    public enum ConfrontationRefusal
    {
        None,

        // 始める前・止めた後・終えた後
        NotPlaying,

        // ゲージが 0 になり、やり直すのを待っている
        Over,

        // 揺さぶりなどのスクリプトを流している最中
        Busy,

        // 今の部分が証言でないのに突き付けた、推理でないのに決めた など
        WrongKind,

        // 今の証言に並んでいない文
        UnknownStatement,

        // 持っていない証拠品
        NotHeld,

        // 空欄の数と選んだ数が合わない、または選んでいない空欄がある
        Unfilled,

        // 空欄の候補に無い番号
        UnknownCandidate,

        // ゲームオーバーでないのにやり直そうとした
        NotOver,
    }
}
