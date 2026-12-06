namespace Rts.Core
{
    // 決めた相手を、倒すまで追いかけて撃つ。見えない相手は命令できず、見失えば最後に見た場所まで行き、そこでも見えなければ諦める。
    internal sealed class AttackKind : IOrderKind
    {
        private readonly Battle _battle;

        public AttackKind(Battle battle)
        {
            _battle = battle;
        }

        public string Id => BattleOrders.AttackId;

        public bool Accepts(Game game, Unit unit, Order order)
        {
            _battle.Sync(game);
            return order.Target.Kind == OrderTargetKind.Entity
                && _battle.WeaponOf(unit) != null
                && _battle.TryFindBody(order.Target.EntityId, out var target)
                && target.FactionId != unit.FactionId
                && _battle.CanSeeFrom(unit.FactionId, target);
        }

        public OrderStatus Advance(Game game, Unit unit, Order order)
        {
            _battle.Sync(game);
            if (!_battle.TryFindBody(order.Target.EntityId, out var target))
            {
                return OrderStatus.Done;
            }

            var weapon = _battle.WeaponOf(unit);
            if (weapon == null)
            {
                return OrderStatus.Failed;
            }

            var sortie = unit.OrderState as Sortie;
            if (sortie == null)
            {
                sortie = new Sortie(null) { LastSeen = target.Center };
                unit.OrderState = sortie;
            }

            if (_battle.CanSeeFrom(unit.FactionId, target))
            {
                sortie.LastSeen = target.Center;
                sortie.Trip = null;
                if (!_battle.Engage(unit, weapon, target))
                {
                    return OrderStatus.Failed;
                }

                return target.Alive ? OrderStatus.Running : OrderStatus.Done;
            }

            if (sortie.Trip == null)
            {
                sortie.Trip = _battle.TripTo(sortie.LastSeen);
            }

            // 最後に見た場所に着いても見えなければ、どこへ行ったか分からないので諦める。
            return _battle.Travel(unit, sortie.Trip) == OrderStatus.Running ? OrderStatus.Running : OrderStatus.Failed;
        }
    }
}
