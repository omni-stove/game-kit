using System.Numerics;
using GameKit.Navigation;

namespace Rts.Core
{
    public enum OrderTargetKind
    {
        None,
        Point,
        Entity,
    }

    // 命令が指す先。地点はマスの幅を 1 とする座標、相手はユニット・建物・資源の置き場の Id。
    // 目印は声やマウスの層が地点に直してから渡す。命令の種類が目印の有無を知らずに済むようにするため。
    public readonly struct OrderTarget
    {
        private OrderTarget(OrderTargetKind kind, Vector2 point, int entityId)
        {
            Kind = kind;
            Point = point;
            EntityId = entityId;
        }

        public static OrderTarget None => default;

        public OrderTargetKind Kind { get; }

        public Vector2 Point { get; }

        public int EntityId { get; }

        public static OrderTarget At(Vector2 point)
        {
            return new OrderTarget(OrderTargetKind.Point, point, 0);
        }

        public static OrderTarget AtCell(Cell cell)
        {
            return new OrderTarget(OrderTargetKind.Point, cell.Center, 0);
        }

        public static OrderTarget Entity(int entityId)
        {
            return new OrderTarget(OrderTargetKind.Entity, default, entityId);
        }
    }
}
