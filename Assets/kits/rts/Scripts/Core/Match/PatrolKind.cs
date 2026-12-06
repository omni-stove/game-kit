namespace Rts.Core
{
    // 命令を始めた場所と地点の間を、見えた敵を撃ちながら行き来する。終わらないので、次の命令で替える。
    internal sealed class PatrolKind : IOrderKind
    {
        private readonly Battle _battle;

        public PatrolKind(Battle battle)
        {
            _battle = battle;
        }

        public string Id => BattleOrders.PatrolId;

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
                var away = _battle.TripFor(unit, order);
                sortie = new Sortie(away) { Away = away, Home = unit.Position };
                unit.OrderState = sortie;
            }

            var weapon = _battle.WeaponOf(unit);
            if (weapon != null && _battle.Skirmish(unit, sortie, unit.Position, _battle.ReachOf(unit, weapon), true))
            {
                sortie.Trip.Restart();
                return OrderStatus.Running;
            }

            var status = _battle.Travel(unit, sortie.Trip);
            if (status == OrderStatus.Failed)
            {
                return OrderStatus.Failed;
            }

            if (status == OrderStatus.Done)
            {
                sortie.Trip = ReferenceEquals(sortie.Trip, sortie.Away) ? _battle.TripTo(sortie.Home) : sortie.Away;
                sortie.Trip.Restart();
            }

            return OrderStatus.Running;
        }
    }
}
