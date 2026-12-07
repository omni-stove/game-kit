using System;
using System.Numerics;
using GameKit.World;

namespace Shooter.Core
{
    public readonly struct CoverPoint
    {
        private const float _minFacingLength = 1e-6f;

        public CoverPoint(Vector3 position, Vector3 facing, CoverHeight height)
        {
            if (!WorldGeometry.IsFinite(position))
            {
                throw new ArgumentOutOfRangeException(nameof(position), position, "position must be finite");
            }

            if (!WorldGeometry.IsFinite(facing))
            {
                throw new ArgumentOutOfRangeException(nameof(facing), facing, "facing must be finite");
            }

            var flat = WorldGeometry.Flat(facing);
            var length = flat.Length();
            if (!(length > _minFacingLength))
            {
                throw new ArgumentOutOfRangeException(nameof(facing), facing, "facing must have a horizontal component");
            }

            Position = position;
            Facing = flat / length;
            Height = height;
        }

        public Vector3 Position { get; }

        public Vector3 Facing { get; }

        public CoverHeight Height { get; }
    }
}
