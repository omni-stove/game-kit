using System;
using System.Numerics;
using GameKit.World;

namespace Arena.Core
{
    // 弾の当たりを見る機体の形。Bottom と Top は両端の半球の中心。
    public readonly struct RobotCapsule
    {
        public RobotCapsule(int id, Vector3 bottom, Vector3 top, float radius)
        {
            if (!WorldGeometry.IsFinite(bottom))
            {
                throw new ArgumentException("bottom must be finite", nameof(bottom));
            }

            if (!WorldGeometry.IsFinite(top))
            {
                throw new ArgumentException("top must be finite", nameof(top));
            }

            if (!(radius > 0f) || float.IsInfinity(radius))
            {
                throw new ArgumentOutOfRangeException(nameof(radius), radius, "radius must be a finite value above 0");
            }

            Id = id;
            Bottom = bottom;
            Top = top;
            Radius = radius;
        }

        public int Id { get; }

        public Vector3 Bottom { get; }

        public Vector3 Top { get; }

        public float Radius { get; }

        public Vector3 Center => (Bottom + Top) * 0.5f;

        public float DistanceToSurface(Vector3 point)
        {
            return Vector3.Distance(point, WorldGeometry.ClosestPointOnSegment(point, Bottom, Top)) - Radius;
        }
    }
}
