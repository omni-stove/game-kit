using System;
using GameKit.Core;

namespace Shooter.Core
{
    // 壁までの距離は、引く前の握りから測った値を渡す。引いた後の握りから測ると、引いた分だけ壁が遠のいて戻り、震える。
    public sealed class WeaponRetract
    {
        // 指数で近づけるだけだと目標に届かず「壁が無いと 0」にならないので、これより小さい差は詰め切る。
        public const float RestMeters = 0.0005f;
        public const float RestDegrees = 0.05f;

        private WeaponRetractSpec _spec;
        private float _retract;
        private float _lower;

        public WeaponRetract(WeaponRetractSpec spec = null)
        {
            _spec = spec ?? WeaponRetractSpec.Default;
        }

        public WeaponRetractSpec Spec
        {
            get => _spec;
            set => _spec = value ?? throw new ArgumentNullException(nameof(value));
        }

        public float RetractMeters => _retract;

        public float LowerDegrees => _lower;

        public bool IsAtRest => _retract == 0f && _lower == 0f;

        public static void Solve(WeaponRetractSpec spec, float barrelLength, float wallDistance, out float retractMeters, out float lowerDegrees)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            SpecGuard.NonNegativeFinite(barrelLength, nameof(barrelLength));
            if (!(wallDistance >= 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(wallDistance), wallDistance, "wallDistance must not be negative or NaN");
            }

            retractMeters = 0f;
            lowerDegrees = 0f;
            var room = wallDistance - spec.WallMarginMeters;
            var overlap = barrelLength - room;
            if (!(overlap > 0f))
            {
                return;
            }

            retractMeters = Math.Min(overlap, spec.MaxRetractMeters);
            if (overlap <= spec.MaxRetractMeters || !(barrelLength > 0f))
            {
                return;
            }

            // 銃口を下げても握りは動かないので、引き切った握りを軸に回して前への張り出しを room に収める。
            var cos = (room + retractMeters) / barrelLength;
            var degrees = cos <= -1f ? 180f : (float)(Math.Acos(cos) * (180.0 / Math.PI));
            lowerDegrees = Math.Min(degrees, spec.MaxLowerDegrees);
        }

        public void Tick(float deltaSeconds, float barrelLength, float wallDistance)
        {
            SpecGuard.NonNegativeFinite(deltaSeconds, nameof(deltaSeconds));
            Solve(_spec, barrelLength, wallDistance, out var retractTarget, out var lowerTarget);
            if (!(_spec.BlendSeconds > 0f))
            {
                _retract = retractTarget;
                _lower = lowerTarget;
                return;
            }

            if (deltaSeconds == 0f)
            {
                return;
            }

            var keep = (float)Math.Exp(-deltaSeconds / _spec.BlendSeconds);
            _retract = Approach(_retract, retractTarget, keep, RestMeters);
            _lower = Approach(_lower, lowerTarget, keep, RestDegrees);
        }

        public void Reset()
        {
            _retract = 0f;
            _lower = 0f;
        }

        private static float Approach(float current, float target, float keep, float rest)
        {
            var next = target + ((current - target) * keep);
            return Math.Abs(next - target) < rest ? target : next;
        }
    }
}
