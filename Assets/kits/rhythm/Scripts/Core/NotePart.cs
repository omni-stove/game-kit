namespace Rhythm.Core
{
    // 長押しは叩きと離しを別々に判定する。叩くだけのノーツは Head だけ。
    public enum NotePart
    {
        Head,
        Tail,
    }
}
