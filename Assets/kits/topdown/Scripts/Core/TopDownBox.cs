using System.Numerics;

namespace TopDown.Core
{
    public readonly struct TopDownBox
    {
        public TopDownBox(int colliderId, Vector3 center, Vector3 halfExtents)
        {
            ColliderId = colliderId;
            Center = center;
            HalfExtents = halfExtents;
        }

        public int ColliderId { get; }

        public Vector3 Center { get; }

        public Vector3 HalfExtents { get; }

        public Vector3 Size => HalfExtents * 2f;
    }
}
