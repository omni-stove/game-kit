using System;

namespace Shooter.Core
{
    public static class WeaponRunHold
    {
        // 武器を使うときと、腕や体が別の動きをするときは振らない。
        public static bool Swings(PlayerActionState state)
        {
            return !state.IsAiming && !state.IsFiring && !state.IsReloading && !state.IsMeleeing
                && !state.IsDowned && !state.IsStaggered && !state.IsSliding && !state.IsProne && !state.IsCrouching && !state.IsDodging
                && !state.IsVaulting && !state.IsMantling && !state.IsOnLadder && !state.IsZiplining && !state.IsParachuting
                && !state.IsInVehicle && !state.IsInCover && !state.IsLedgeHanging && !state.IsAbilityMoving && state.SwitchLowering <= 0f;
        }

        public static bool Holds(PlayerActionState state)
        {
            return state.IsSprinting && Swings(state);
        }

        public static float Strength(WeaponRunHoldSpec spec, float horizontalSpeed)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            return float.IsNaN(horizontalSpeed) ? 0f : Math.Max(0f, Math.Min(1f, horizontalSpeed / spec.FullSwingSpeed));
        }

        public static float Swing(WeaponRunHoldSpec spec, float leftFootAheadMeters)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            return float.IsNaN(leftFootAheadMeters) ? 0f : Math.Max(-1f, Math.Min(1f, -leftFootAheadMeters / spec.FullStrideMeters));
        }
    }
}
