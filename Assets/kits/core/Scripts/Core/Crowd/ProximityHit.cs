using System.Numerics;

namespace GameKit.Core
{
    public readonly struct ProximityHit
    {
        public ProximityHit(int id, Vector3 position, float distanceSquared)
        {
            Id = id;
            Position = position;
            DistanceSquared = distanceSquared;
        }

        public int Id { get; }

        public Vector3 Position { get; }

        // 地面の上の距離 (X と Z) の 2 乗
        public float DistanceSquared { get; }
    }
}
