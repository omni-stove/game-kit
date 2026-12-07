using System.Collections.Generic;
using GameKit.Navigation;

namespace Rts.Core
{
    // 建設。地点を指したときは typeId の建物をそのマスを左上として、作業員が隣に着いたときに払って置き、建て終えるまで建てる。
    // 陣営の建てかけの建物を指したときは、その続きを建てる。何人で建てても、1 人の 1 刻みが 1 刻み分だけ進める。
    internal sealed class BuildKind : IOrderKind
    {
        private readonly RtsEconomy _economy;

        public BuildKind(RtsEconomy economy)
        {
            _economy = economy;
        }

        public string Id => RtsEconomy.BuildKindId;

        public bool Accepts(Game game, Unit unit, Order order)
        {
            _economy.Bind(game);
            if (!_economy.Spec.TryFindWorker(unit.TypeId, out _))
            {
                return false;
            }

            if (order.Target.Kind == OrderTargetKind.Entity)
            {
                return game.TryFindBuilding(order.Target.EntityId, out var building)
                    && building.Alive
                    && building.FactionId == unit.FactionId
                    && _economy.IsUnderConstruction(building.Id);
            }

            return order.Target.Kind == OrderTargetKind.Point
                && order.TypeId.Length > 0
                && _economy.CanBuild(game, unit.FactionId, order.TypeId, Cell.Containing(order.Target.Point), unit.Id) == EconomyRefusal.None;
        }

        public OrderStatus Advance(Game game, Unit unit, Order order)
        {
            if (!(unit.OrderState is State state))
            {
                state = new State { BuildingId = order.Target.Kind == OrderTargetKind.Entity ? order.Target.EntityId : 0 };
                unit.OrderState = state;
            }

            if (state.BuildingId == 0)
            {
                var origin = Cell.Containing(order.Target.Point);
                var spec = game.Content.Buildings.Find(order.TypeId);
                var walk = GroundPath.Approach(game, unit, ref state.Path, GroundPath.Beside(game, origin, spec.Width, spec.Height));
                if (walk == WalkResult.Blocked)
                {
                    return OrderStatus.Failed;
                }

                if (walk == WalkResult.Moving)
                {
                    return OrderStatus.Running;
                }

                // 歩いている間に場所がふさがったり資源が減ったりしていれば、払わずにやめる。
                if (_economy.StartBuilding(game, unit, order.TypeId, origin, out var placed) != EconomyRefusal.None)
                {
                    return OrderStatus.Failed;
                }

                state.BuildingId = placed.Id;
                state.Path = null;
                return OrderStatus.Running;
            }

            if (!game.TryFindBuilding(state.BuildingId, out var building) || !building.Alive)
            {
                return OrderStatus.Failed;
            }

            if (!_economy.IsUnderConstruction(building.Id))
            {
                return OrderStatus.Done;
            }

            var reach = GroundPath.Approach(
                game, unit, ref state.Path, GroundPath.Beside(game, building.Cell, building.Spec.Width, building.Spec.Height));
            if (reach == WalkResult.Blocked)
            {
                return OrderStatus.Failed;
            }

            if (reach == WalkResult.Moving)
            {
                return OrderStatus.Running;
            }

            return _economy.Work(game, building) ? OrderStatus.Done : OrderStatus.Running;
        }

        private sealed class State
        {
            public List<Cell> Path;

            public int BuildingId { get; set; }
        }
    }
}
