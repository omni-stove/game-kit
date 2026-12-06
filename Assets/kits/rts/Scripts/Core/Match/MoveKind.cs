namespace Rts.Core
{
    // 地点へ、組の隊形の場所に着くまで動く。途中の敵は撃たない。
    internal sealed class MoveKind : IOrderKind
    {
        private readonly Battle _battle;

        public MoveKind(Battle battle)
        {
            _battle = battle;
        }

        public string Id => BattleOrders.MoveId;

        public bool Accepts(Game game, Unit unit, Order order)
        {
            _battle.Sync(game);
            if (!_battle.AcceptsPoint(game, order))
            {
                return false;
            }

            _battle.Join(unit, order);
            return true;
        }

        public OrderStatus Advance(Game game, Unit unit, Order order)
        {
            _battle.Sync(game);
            var trip = unit.OrderState as Trip;
            if (trip == null)
            {
                trip = _battle.TripFor(unit, order);
                unit.OrderState = trip;
            }

            return _battle.Travel(unit, trip);
        }
    }
}
