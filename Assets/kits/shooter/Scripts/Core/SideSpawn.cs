using System;
using System.Numerics;
using GameKit.Core;

namespace Shooter.Core
{
    public readonly struct SideSpawn
    {
        public Side Side { get; }

        public Vector3 Position { get; }

        public SideSpawn(Side side, Vector3 position)
        {
            if (!IsFinite(position))
            {
                throw new ArgumentOutOfRangeException(nameof(position), position, "position must be finite");
            }

            Side = side;
            Position = position;
        }

        private static bool IsFinite(Vector3 v)
        {
            return !float.IsNaN(v.X) && !float.IsInfinity(v.X)
                && !float.IsNaN(v.Y) && !float.IsInfinity(v.Y)
                && !float.IsNaN(v.Z) && !float.IsInfinity(v.Z);
        }
    }
}
