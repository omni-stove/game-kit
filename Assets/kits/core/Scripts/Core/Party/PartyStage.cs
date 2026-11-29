namespace GameKit.Core
{
    // 値は保存も送りもしないが、既存の値の番号を変えないよう新しい段階は後ろに足す。
    public enum PartyStage
    {
        None,

        InParty,

        Searching,

        Joining,

        Leaving,

        InMatch,
    }
}
