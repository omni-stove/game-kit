using System.Numerics;

namespace GameKit.World
{
    // WorldMapBuilder で置いた傾かない箱。見た目を当たりと同じ値から置けるよう、当たりの Id と形を返す。
    public readonly struct PlacedBox
    {
        public PlacedBox(int colliderId, Vector3 center, Vector3 halfExtents)
        {
            ColliderId = colliderId;
            Center = center;
            HalfExtents = halfExtents;
        }

        public int ColliderId { get; }

        public Vector3 Center { get; }

        public Vector3 HalfExtents { get; }

        public Vector3 Size => HalfExtents * 2f;

        public Vector3 Min => Center - HalfExtents;

        public Vector3 Max => Center + HalfExtents;
    }
}
