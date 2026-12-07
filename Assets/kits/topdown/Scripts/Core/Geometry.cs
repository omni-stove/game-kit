using System;
using System.Numerics;
using GameKit.World;

namespace TopDown.Core
{
    // 上から見るゲームなので、床の上の点は X を x、Y を z とした Vector2 で持つ。水平面の向きと距離は WorldGeometry で測る。
    public static class Geometry
    {
        public static Vector3 OnFloor(Vector2 point, float height)
        {
            return new Vector3(point.X, height, point.Y);
        }

        // core の SpecGuard に Vector2 の検査が無いので、床の上の点の検査はここで持つ。
        public static Vector2 Finite(Vector2 value, string paramName)
        {
            if (!WorldGeometry.IsFinite(value.X) || !WorldGeometry.IsFinite(value.Y))
            {
                throw new ArgumentOutOfRangeException(paramName, value, paramName + " must be finite");
            }

            return value;
        }
    }
}
