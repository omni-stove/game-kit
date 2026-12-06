namespace Rts.Core
{
    // 列の命令を止める。shift で足さずに出すと列を入れ替えるので、その刻みに命令の無いユニットに戻り、射程の内の敵だけを撃つ。
    internal sealed class StopKind : IOrderKind
    {
        public string Id => BattleOrders.StopId;

        public bool Accepts(Game game, Unit unit, Order order)
        {
            return true;
        }

        public OrderStatus Advance(Game game, Unit unit, Order order)
        {
            return OrderStatus.Done;
        }
    }
}
