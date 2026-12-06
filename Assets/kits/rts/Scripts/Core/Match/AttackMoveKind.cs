namespace Rts.Core
{
    // 地点へ動き、途中で見えた敵を倒してから、また地点へ向かう。
    internal sealed class AttackMoveKind : IOrderKind
    {
        private readonly Battle _battle;

        public AttackMoveKind(Battle battle)
        {
            _battle = battle;
        }

        public string Id => BattleOrders.AttackMoveId;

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
            var sortie = unit.OrderState as Sortie;
            if (sortie == null)
            {
                sortie = new Sortie(_battle.TripFor(unit, order));
                unit.OrderState = sortie;
            }

            var weapon = _battle.WeaponOf(unit);
            if (weapon != null && _battle.Skirmish(unit, sortie, unit.Position, _battle.ReachOf(unit, weapon), true))
            {
                sortie.Trip.Restart();
                return OrderStatus.Running;
            }

            return _battle.Travel(unit, sortie.Trip);
        }
    }
}
