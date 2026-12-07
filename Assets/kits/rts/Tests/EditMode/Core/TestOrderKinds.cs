using System;
using System.Globalization;
using System.Numerics;
using GameKit.Navigation;

namespace Rts.Core.Tests
{
    // 命令の口を確かめるための種類。移動などの本物の種類は後の issue が足す。
    internal sealed class WanderKind : IOrderKind
    {
        public const string KindId = "wander";

        public string Id => KindId;

        public bool Accepts(Game game, Unit unit, Order order)
        {
            return true;
        }

        // 種から回す乱数で 1 刻みに 1 歩ずつ動き、通れないマスには入らない。Target の点の X を歩く刻みの数に使う。
        public OrderStatus Advance(Game game, Unit unit, Order order)
        {
            var dx = (game.Random.NextFloat() - 0.5f) * unit.Spec.Speed * game.TickSeconds;
            var dy = (game.Random.NextFloat() - 0.5f) * unit.Spec.Speed * game.TickSeconds;
            var next = unit.Position + new Vector2(dx, dy);
            if (game.IsOpen(Cell.Containing(next)))
            {
                unit.Position = next;
            }

            return unit.OrderTicks + 1 >= (int)order.Target.Point.X ? OrderStatus.Done : OrderStatus.Running;
        }
    }

    // 相手を刻みごとに typeId の数だけ削る。乱数で 0〜2 を足して、種が結果を変えることも確かめる。
    internal sealed class HitKind : IOrderKind
    {
        public const string KindId = "hit";

        public string Id => KindId;

        public bool Accepts(Game game, Unit unit, Order order)
        {
            return order.Target.Kind == OrderTargetKind.Entity;
        }

        public OrderStatus Advance(Game game, Unit unit, Order order)
        {
            var amount = int.Parse(order.TypeId, CultureInfo.InvariantCulture) + game.Random.NextInt(3);
            if (!game.Damage(order.Target.EntityId, amount))
            {
                return OrderStatus.Failed;
            }

            if (game.TryFindUnit(order.Target.EntityId, out var target) && !target.Alive)
            {
                return OrderStatus.Done;
            }

            return game.TryFindBuilding(order.Target.EntityId, out var building) && !building.Alive ? OrderStatus.Done : OrderStatus.Running;
        }
    }

    // 刻みを数えるだけの種類。Target の点の X だけ待って終わる。
    internal sealed class WaitKind : IOrderKind
    {
        public const string KindId = "wait";

        public string Id => KindId;

        public bool Accepts(Game game, Unit unit, Order order)
        {
            return true;
        }

        public OrderStatus Advance(Game game, Unit unit, Order order)
        {
            return unit.OrderTicks + 1 >= (int)order.Target.Point.X ? OrderStatus.Done : OrderStatus.Running;
        }
    }

    // 決まった種類のユニットにだけ従わせる。
    internal sealed class OnlyKind : IOrderKind
    {
        public const string KindId = "only";

        private readonly string _unitTypeId;

        public OnlyKind(string unitTypeId)
        {
            _unitTypeId = unitTypeId ?? throw new ArgumentNullException(nameof(unitTypeId));
        }

        public string Id => KindId;

        public bool Accepts(Game game, Unit unit, Order order)
        {
            return unit.TypeId == _unitTypeId;
        }

        public OrderStatus Advance(Game game, Unit unit, Order order)
        {
            return OrderStatus.Done;
        }
    }
}
