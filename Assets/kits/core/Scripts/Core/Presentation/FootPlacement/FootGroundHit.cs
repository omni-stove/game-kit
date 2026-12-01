using System;
using System.Numerics;

namespace GameKit.Core
{
    public readonly struct FootGroundHit
    {
        public static FootGroundHit None => default;

        public FootGroundHit(Vector3 point, Vector3 normal)
        {
            if (!IsFinite(point))
            {
                throw new ArgumentOutOfRangeException(nameof(point), point, nameof(point) + " must be finite");
            }

            var length = normal.Length();
            if (!IsFinite(normal) || !(length > 1e-6f))
            {
                throw new ArgumentOutOfRangeException(nameof(normal), normal, nameof(normal) + " must be a finite non-zero direction");
            }

            Point = point;
            Normal = normal / length;
            HasHit = true;
        }

        public bool HasHit { get; }

        public Vector3 Point { get; }

        public Vector3 Normal { get; }

        private static bool IsFinite(Vector3 value)
        {
            return !float.IsNaN(value.X) && !float.IsInfinity(value.X)
                && !float.IsNaN(value.Y) && !float.IsInfinity(value.Y)
                && !float.IsNaN(value.Z) && !float.IsInfinity(value.Z);
        }
    }
}
