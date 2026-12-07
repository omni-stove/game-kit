namespace GameKit.Runtime
{
    // 座標系の変換はせず成分をそのまま写す。Y が上・左手系の解釈は呼び出し側の約束。
    public static class VectorConversions
    {
        public static UnityEngine.Vector3 ToUnity(this System.Numerics.Vector3 value)
        {
            return new UnityEngine.Vector3(value.X, value.Y, value.Z);
        }

        public static System.Numerics.Vector3 ToNumerics(this UnityEngine.Vector3 value)
        {
            return new System.Numerics.Vector3(value.x, value.y, value.z);
        }

        public static UnityEngine.Quaternion ToUnity(this System.Numerics.Quaternion value)
        {
            return new UnityEngine.Quaternion(value.X, value.Y, value.Z, value.W);
        }

        public static System.Numerics.Quaternion ToNumerics(this UnityEngine.Quaternion value)
        {
            return new System.Numerics.Quaternion(value.x, value.y, value.z, value.w);
        }

        public static UnityEngine.Vector2 ToUnity(this System.Numerics.Vector2 value)
        {
            return new UnityEngine.Vector2(value.X, value.Y);
        }

        public static System.Numerics.Vector2 ToNumerics(this UnityEngine.Vector2 value)
        {
            return new System.Numerics.Vector2(value.x, value.y);
        }

        public static UnityEngine.Color ToUnity(this GameKit.Core.PaletteColor value)
        {
            return new UnityEngine.Color(value.R, value.G, value.B, 1f);
        }

        // yaw はラジアンで、Y 軸まわりの向き。GameKit.Core は Unity の度を使わずラジアンで持つので、ここで度に直す。
        public static UnityEngine.Quaternion YawRotation(float yaw)
        {
            return UnityEngine.Quaternion.Euler(0f, yaw * UnityEngine.Mathf.Rad2Deg, 0f);
        }
    }
}
