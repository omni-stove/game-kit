namespace Rts.Runtime
{
    // 左クリックが何をするか。キーで選び、右クリックか取り消しで Select に戻る。
    public enum PointerMode
    {
        Select,
        AttackMove,
        Patrol,
        Place,
    }
}
