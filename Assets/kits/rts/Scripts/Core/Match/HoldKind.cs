using System.Numerics;

namespace Rts.Core
{
    // 場所を守る。射程と combat の guardLeash の内に来た見える敵を撃ち、いなくなれば守る場所へ戻る。終わらないので、次の命令で替える。
    // 地点を指せばそこへ行って守り、指さなければ命令を始めたときに立っている場所を守る。
    internal sealed class HoldKind : IOrderKind
    {
        private readonly Battle _battle;

        public HoldKind(Battle battle)
        {
            _battle = battle;
        }

        public string Id => BattleOrders.HoldId;

        public bool Accepts(Game game, Unit unit, Order order)
        {
            _battle.Sync(game);
            return order.Target.Kind == OrderTargetKind.None || (order.Target.Kind == OrderTargetKind.Point && _battle.AcceptsPoint(game, order));
        }

        public OrderStatus Advance(Game game, Unit unit, Order order)
        {
            _battle.Sync(game);
            var sortie = unit.OrderState as Sortie;
            if (sortie == null)
            {
                var post = order.Target.Kind == OrderTargetKind.Point ? order.Target.Point : unit.Position;
                sortie = new Sortie(_battle.TripTo(post)) { Home = post };
                unit.OrderState = sortie;
            }

            var weapon = _battle.WeaponOf(unit);
            if (weapon != null)
            {
                var leash = _battle.Combat.GuardLeash;
                if (_battle.Skirmish(unit, sortie, sortie.Home, weapon.Range + leash, leash > 0f))
                {
                    sortie.Trip.Restart();
                    return OrderStatus.Running;
                }
            }

            if (Vector2.Distance(unit.Position, sortie.Trip.Goal) > _battle.Movement.ArriveDistance
                && _battle.Travel(unit, sortie.Trip) != OrderStatus.Running)
            {
                // 戻れなくても守るのはやめず、次の刻みにまた戻り始める。
                sortie.Trip.Restart();
            }

            return OrderStatus.Running;
        }
    }
}
