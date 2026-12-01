using System.Numerics;

namespace GameKit.Core
{
    public readonly struct FootGroundTarget
    {
        public FootGroundTarget(Vector3 position, Quaternion tilt, bool grounded)
        {
            Position = position;
            Tilt = tilt;
            Grounded = grounded;
        }

        public Vector3 Position { get; }

        // 足首の骨の局所の軸はリグごとに違うので、アニメーションの足首の世界の向きへ左から掛ける差分で返す。
        public Quaternion Tilt { get; }

        public bool Grounded { get; }
    }
}
