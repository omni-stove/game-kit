using System;
using System.Numerics;

namespace GameKit.Core
{
    // 座標は Y が上。扇の向きは水平面 (X と Z) で測り、高さの差は問わない (段の上の相手を外すかは呼ぶ側が距離で決める)。
    public static class FanArc
    {
        public const float FullCircleDegrees = 360f;

        private const float _minLengthSquared = 1e-8f;

        // 扇の縁ちょうどにいる相手を、浮動小数の丸めで取りこぼさないための幅。
        private const double _cosEpsilon = 1e-6;

        // 向きを決められない場合の扱いは次の順に決める。
        // 体に重なった (真上・真下を含む) 相手は向きが決まらないが、触れているほど近いので扇の中とみなす。
        // 一周の扇は前方を問わないので中とみなす。それ以外で前方が水平に決まらなければ外とみなす。
        public static bool Contains(Vector3 origin, Vector3 forward, float arcDegrees, Vector3 point)
        {
            if (!IsFinite(origin) || !IsFinite(forward) || !IsFinite(point) || !(arcDegrees > 0f))
            {
                return false;
            }

            if (!TryFlatten(point - origin, out var toPoint))
            {
                return true;
            }

            if (arcDegrees >= FullCircleDegrees)
            {
                return true;
            }

            if (!TryFlatten(forward, out var flatForward))
            {
                return false;
            }

            var halfArc = arcDegrees / 2.0;
            return Vector3.Dot(flatForward, toPoint) >= Math.Cos(halfArc * Math.PI / 180.0) - _cosEpsilon;
        }

        // 距離も水平面で測り、相手の半径の分だけ遠くまで届く。上から見るゲームのように、相手を位置と半径だけで持つときに使う。
        public static bool ReachesFlat(Vector3 origin, Vector3 forward, float arcDegrees, float range, Vector3 point, float targetRadius)
        {
            if (!(range >= 0f) || float.IsInfinity(range))
            {
                throw new ArgumentOutOfRangeException(nameof(range), range, "range must be finite and not negative");
            }

            if (!(targetRadius >= 0f) || float.IsInfinity(targetRadius))
            {
                throw new ArgumentOutOfRangeException(nameof(targetRadius), targetRadius, "targetRadius must be finite and not negative");
            }

            var offset = point - origin;
            var distance = new Vector3(offset.X, 0f, offset.Z).Length();
            if (float.IsNaN(distance) || distance > range + targetRadius)
            {
                return false;
            }

            return Contains(origin, forward, arcDegrees, point);
        }

        private static bool TryFlatten(Vector3 value, out Vector3 flat)
        {
            var horizontal = new Vector3(value.X, 0f, value.Z);
            var lengthSquared = horizontal.LengthSquared();
            if (!(lengthSquared >= _minLengthSquared) || float.IsInfinity(lengthSquared))
            {
                flat = Vector3.Zero;
                return false;
            }

            flat = horizontal / (float)Math.Sqrt(lengthSquared);
            return true;
        }

        private static bool IsFinite(Vector3 value)
        {
            return IsFinite(value.X) && IsFinite(value.Y) && IsFinite(value.Z);
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
