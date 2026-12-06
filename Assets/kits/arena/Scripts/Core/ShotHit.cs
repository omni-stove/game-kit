using System.Numerics;

namespace Arena.Core
{
    // 体力を減らす量とダウン値に足す量を分けて返すのは、受ける側が体力とダウンのしにくさを別々に当てるため。
    public readonly struct ShotHit
    {
        public ShotHit(int targetId, int ownerId, int damage, float downPower, Vector3 point)
        {
            TargetId = targetId;
            OwnerId = ownerId;
            Damage = damage;
            DownPower = downPower;
            Point = point;
        }

        public int TargetId { get; }

        public int OwnerId { get; }

        public int Damage { get; }

        public float DownPower { get; }

        // 弾の通り道の上で、機体にいちばん近づいた点。
        public Vector3 Point { get; }
    }
}
