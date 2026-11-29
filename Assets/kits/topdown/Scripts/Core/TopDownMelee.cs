using System;
using System.Numerics;
using GameKit.Core;

namespace TopDown.Core
{
    // 振りの当たりを当たりの形 (GameKit.World) で取らず扇と距離で決めるのは、敵が世界の当たりを持たず位置と半径だけで並ぶため。
    public static class TopDownMelee
    {
        public static bool Reaches(Vector3 origin, Vector3 facing, TopDownAttackSpec attack, Vector3 target, float targetRadius)
        {
            if (attack == null)
            {
                throw new ArgumentNullException(nameof(attack));
            }

            return FanArc.ReachesFlat(origin, facing, attack.ArcDegrees, attack.Range, target, targetRadius);
        }
    }
}
