using GameKit.Runtime;
using UnityEngine;

namespace Shooter.Runtime
{
    // 操作の成否が決まった後に呼ぶ。手を伸ばせなくても操作の結果は変えない。
    public static class InteractReach
    {
        // 当たり判定の子から渡されても体の部品を見つけられるよう、親を先に、無ければ子を探す。
        public static CharacterReach ReachOf(GameObject actor)
        {
            if (actor == null)
            {
                return null;
            }

            var reach = actor.GetComponentInParent<CharacterReach>();
            return reach != null ? reach : actor.GetComponentInChildren<CharacterReach>();
        }

        public static HandGripPoint PointOf(Component target)
        {
            return target != null ? target.GetComponentInChildren<HandGripPoint>() : null;
        }

        public static bool Touch(GameObject actor, Component target)
        {
            var point = PointOf(target);
            var reach = point != null ? ReachOf(actor) : null;
            return reach != null && reach.Touch(point);
        }

        // 取られて消える物は点の Transform が残らないので、消える前に写した世界の握りへ伸ばす。
        public static bool TouchTaken(GameObject actor, in Grip taken)
        {
            if (!taken.Exists)
            {
                return false;
            }

            var reach = ReachOf(actor);
            return reach != null && reach.Touch(taken.World, taken.Side);
        }

        public static Grip Capture(Component target)
        {
            var point = PointOf(target);
            return point != null ? new Grip(point.Grip, point.Side) : default;
        }

        public readonly struct Grip
        {
            public Grip(HandGrip world, HandGripSide side)
            {
                Exists = true;
                World = world;
                Side = side;
            }

            public bool Exists { get; }

            public HandGrip World { get; }

            public HandGripSide Side { get; }
        }
    }
}
