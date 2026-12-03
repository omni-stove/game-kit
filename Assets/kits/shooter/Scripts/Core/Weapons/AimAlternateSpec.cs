using System;
using GameKit.Core;

namespace Shooter.Core
{
    public sealed class AimAlternateSpec
    {
        public const AimMode DefaultMode = AimMode.Sights;

        public const bool DefaultZoom = true;

        public const float DefaultMoveSpeedMultiplier = 1f;

        public const float DefaultRecoilMultiplier = 1f;

        public const bool DefaultPreSpin = false;

        public static readonly AimAlternateSpec Default = new AimAlternateSpec();

        public AimAlternateSpec(
            AimMode mode = DefaultMode,
            bool zoom = DefaultZoom,
            float moveSpeedMultiplier = DefaultMoveSpeedMultiplier,
            float recoilMultiplier = DefaultRecoilMultiplier,
            bool preSpin = DefaultPreSpin)
        {
            Mode = SpecGuard.Defined(mode, nameof(mode));
            Zoom = zoom;
            MoveSpeedMultiplier = SpecGuard.NonNegativeFinite(moveSpeedMultiplier, nameof(moveSpeedMultiplier));
            RecoilMultiplier = SpecGuard.NonNegativeFinite(recoilMultiplier, nameof(recoilMultiplier));
            PreSpin = preSpin;
        }

        public AimMode Mode { get; }

        public bool Zoom { get; }

        public float MoveSpeedMultiplier { get; }

        public float RecoilMultiplier { get; }

        public bool PreSpin { get; }

        public bool AllowsAiming => Mode != AimMode.None;

        public bool UsesSights => Mode == AimMode.Sights;

        public bool IsDefault =>
            Mode == DefaultMode && Zoom == DefaultZoom && MoveSpeedMultiplier == DefaultMoveSpeedMultiplier
            && RecoilMultiplier == DefaultRecoilMultiplier && PreSpin == DefaultPreSpin;

        // 構えない武器は構えるまで撃たせないルールを満たせず、ずっと撃てなくなるので、縛らない。
        public bool AllowsFire(AimToFire rule, bool aiming)
        {
            return rule != AimToFire.On || aiming || !AllowsAiming;
        }

        public float MoveSpeedMultiplierFor(bool aiming)
        {
            return aiming && AllowsAiming ? MoveSpeedMultiplier : 1f;
        }

        public float RecoilMultiplierAt(float progress)
        {
            if (!AllowsAiming || !(progress > 0f))
            {
                return 1f;
            }

            return 1f + ((RecoilMultiplier - 1f) * Math.Min(1f, progress));
        }

        public bool PreSpinsFor(bool aiming)
        {
            return aiming && AllowsAiming && PreSpin;
        }
    }
}
