namespace Tactics.Runtime
{
    // 移動と攻撃で別の板の集まりにするのは、移動先を選ぶ間に「動いた先から届くマス」を重ねて見せられるようにするため。
    public enum TacticsHighlight
    {
        Move,
        Attack,
    }
}
