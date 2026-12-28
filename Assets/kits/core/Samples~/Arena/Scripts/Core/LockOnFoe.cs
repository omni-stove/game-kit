using System;
using System.Numerics;
using GameKit.World;

namespace GameKit.Samples.Arena.Core
{
    public readonly struct LockOnFoe
    {
        public LockOnFoe(int id, Vector3 aimPoint)
        {
            if (!WorldGeometry.IsFinite(aimPoint))
            {
                throw new ArgumentOutOfRangeException(nameof(aimPoint), aimPoint, "aimPoint must be finite");
            }

            Id = id;
            AimPoint = aimPoint;
        }

        public int Id { get; }

        public Vector3 AimPoint { get; }
    }
}
