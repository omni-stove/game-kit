namespace Tactics.Core
{
    // 敵の動きを Game の外に出すのは、ゲームが AI を差し替えても進行の規則 (範囲・射程・反撃) は同じに保てるようにするため。
    // 返した手は Game が確かめ、止まれないマスへは動かさず、射程の外の相手は攻めない。
    public interface IPlanner
    {
        Plan Plan(Game game, Unit unit);
    }
}
