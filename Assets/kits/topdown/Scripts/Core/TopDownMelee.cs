using System;
using System.Numerics;

namespace TopDown.Core
{
    // 振りの当たりを当たりの形 (GameKit.World) で取らず扇と距離で決めるのは、敵が世界の当たりを持たず位置と半径だけで並ぶため。
    public static class TopDownMelee
    {
        // 扇の縁ちょうどにいる相手を、浮動小数の丸めで取りこぼさないための幅。
        private const double _cosEpsilon = 1e-6;

        public static bool Reaches(Vector3 origin, Vector3 facing, TopDownAttackSpec attack, Vector3 target, float targetRadius)
        {
            if (attack == null)
            {
                throw new ArgumentNullException(nameof(attack));
            }

            if (!(targetRadius >= 0f) || float.IsInfinity(targetRadius))
            {
                throw new ArgumentOutOfRangeException(nameof(targetRadius), targetRadius, "targetRadius must be finite and not negative");
            }

            var offset = TopDownGeometry.Flat(target - origin);
            var distance = offset.Length();
            if (float.IsNaN(distance) || distance > attack.Range + targetRadius)
            {
                return false;
            }

            // 重なるほど近い相手は向きが決まらない。触れているので扇の中とみなす。
            if (!TopDownGeometry.TryDirection(offset, out var toTarget))
            {
                return true;
            }

            if (attack.ArcDegrees >= TopDownAttackSpec.MaxArcDegrees)
            {
                return true;
            }

            if (!TopDownGeometry.TryDirection(facing, out var forward))
            {
                return false;
            }

            var halfArc = attack.ArcDegrees * 0.5 * Math.PI / 180.0;
            return Vector3.Dot(forward, toTarget) >= Math.Cos(halfArc) - _cosEpsilon;
        }
    }
}
