namespace GameKit.Core
{
    public enum MessageSkipMode
    {
        Off,

        // 既読の台詞だけを飛ばし、未読に着いたら止まる。
        ReadOnly,

        All,
    }
}
