using System;
using System.Numerics;
using GameKit.World;

namespace TopDown.Core
{
    // 上から見るゲームなので、向きと距離はどれも水平面 (X と Z) で測る。Y は床からの高さにだけ使う。
    public static class TopDownGeometry
    {
        private const float _minLengthSquared = 1e-8f;

        public static Vector3 Flat(Vector3 value)
        {
            return new Vector3(value.X, 0f, value.Z);
        }

        public static float PlanarDistance(Vector3 a, Vector3 b)
        {
            return Flat(a - b).Length();
        }

        // 長さが無い (重なっている・入力が無い) なら false を返し、向きを決めない。
        public static bool TryDirection(Vector3 value, out Vector3 direction)
        {
            var flat = Flat(value);
            var lengthSquared = flat.LengthSquared();
            if (!(lengthSquared >= _minLengthSquared) || float.IsInfinity(lengthSquared))
            {
                direction = Vector3.Zero;
                return false;
            }

            direction = flat / (float)Math.Sqrt(lengthSquared);
            return true;
        }

        public static Vector3 OnFloor(Vector2 point, float height)
        {
            return new Vector3(point.X, height, point.Y);
        }

        public static Vector3 Finite(Vector3 value, string paramName)
        {
            if (!WorldGeometry.IsFinite(value))
            {
                throw new ArgumentOutOfRangeException(paramName, value, paramName + " must be finite");
            }

            return value;
        }

        public static Vector2 Finite(Vector2 value, string paramName)
        {
            if (float.IsNaN(value.X) || float.IsInfinity(value.X) || float.IsNaN(value.Y) || float.IsInfinity(value.Y))
            {
                throw new ArgumentOutOfRangeException(paramName, value, paramName + " must be finite");
            }

            return value;
        }
    }
}
