namespace GameKit.Core
{
    // TickHistory が、最新の記録と同じか古い tick を受けたときの扱い。
    public enum SameTickRule
    {
        // 自分で進めた tick を順に残すとき。同じ tick は上書きし、古い tick は呼ぶ側の誤りとして例外にする。
        Overwrite,

        // 届いた順に残すとき。同じ tick・古い tick は順が入れ替わって届いたものとして捨てる。
        Drop,
    }
}
