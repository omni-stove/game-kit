using System.Numerics;

namespace Rts.Core
{
    // Battle が登録する命令の種類の Id と、その命令の作り方。
    public static class BattleOrders
    {
        public const string MoveId = "move";
        public const string AttackId = "attack";
        public const string AttackMoveId = "attackMove";
        public const string HoldId = "hold";
        public const string PatrolId = "patrol";
        public const string StopId = "stop";

        // formationId は movement の隊形の Id で、null なら既定の隊形。
        public static Order Move(Vector2 point, string formationId = null)
        {
            return new Order(MoveId, OrderTarget.At(point), formationId);
        }

        public static Order Attack(int entityId)
        {
            return new Order(AttackId, OrderTarget.Entity(entityId));
        }

        public static Order AttackMove(Vector2 point, string formationId = null)
        {
            return new Order(AttackMoveId, OrderTarget.At(point), formationId);
        }

        // 命令を受けたときに立っている場所を守る。
        public static Order Hold()
        {
            return new Order(HoldId);
        }

        // point へ行き、そこを守る。
        public static Order HoldAt(Vector2 point)
        {
            return new Order(HoldId, OrderTarget.At(point));
        }

        // 命令を始めた場所と point の間を、敵を撃ちながら行き来する。
        public static Order Patrol(Vector2 point, string formationId = null)
        {
            return new Order(PatrolId, OrderTarget.At(point), formationId);
        }

        public static Order Stop()
        {
            return new Order(StopId);
        }
    }
}
