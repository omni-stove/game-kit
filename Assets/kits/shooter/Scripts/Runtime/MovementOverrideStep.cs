using System;
using GameKit.Core;
using GameKit.Runtime;
using GameKit.World;
using UnityEngine;

namespace Shooter.Runtime
{
    public readonly struct MovementOverrideStep
    {
        public MovementOverrideStep(
            Vector3 displacement,
            Vector3 velocity,
            Vector3? position = null,
            float? yawDegrees = null,
            bool? crouched = null)
        {
            SpecGuard.Finite(displacement.ToNumerics(), nameof(displacement));
            SpecGuard.Finite(velocity.ToNumerics(), nameof(velocity));
            if (position.HasValue)
            {
                SpecGuard.Finite(position.Value.ToNumerics(), nameof(position));
            }

            if (yawDegrees.HasValue && !WorldGeometry.IsFinite(yawDegrees.Value))
            {
                throw new ArgumentException("yawDegrees must be finite", nameof(yawDegrees));
            }

            Displacement = displacement;
            Velocity = velocity;
            Position = position;
            YawDegrees = yawDegrees;
            Crouched = crouched;
        }

        public Vector3 Displacement { get; }

        public Vector3 Velocity { get; }

        public Vector3? Position { get; }

        public float? YawDegrees { get; }

        public bool? Crouched { get; }

        public static MovementOverrideStep Move(Vector3 displacement, Vector3 velocity)
        {
            return new MovementOverrideStep(displacement, velocity);
        }
    }
}
