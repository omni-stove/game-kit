using System;
using GameKit.Core;

namespace Shooter.Core
{
    public sealed class WeaponReloadPoseSpec
    {
        public const float DefaultEaseFraction = 0.28f;
        public const float DefaultMagazineOutProgress = 0.16f;
        public const float DefaultMagazineInProgress = 0.5f;
        public const float DefaultBumpHalfWidth = 0.06f;

        // 短いほど、弾倉を引き抜く手が素早く見える。
        public const float DefaultYankFraction = 0.08f;
        public const float DefaultRegripProgress = 0.68f;

        public static WeaponReloadPoseSpec Default { get; } = new WeaponReloadPoseSpec();

        public WeaponReloadPoseSpec(
            float easeFraction = DefaultEaseFraction,
            float magazineOutProgress = DefaultMagazineOutProgress,
            float magazineInProgress = DefaultMagazineInProgress,
            float bumpHalfWidth = DefaultBumpHalfWidth,
            float yankFraction = DefaultYankFraction,
            float regripProgress = DefaultRegripProgress)
        {
            EaseFraction = SpecGuard.Fraction(easeFraction, nameof(easeFraction));
            MagazineOutProgress = SpecGuard.Fraction(magazineOutProgress, nameof(magazineOutProgress));
            MagazineInProgress = SpecGuard.Fraction(magazineInProgress, nameof(magazineInProgress));
            RegripProgress = SpecGuard.Fraction(regripProgress, nameof(regripProgress));
            if (!(MagazineOutProgress > 0f && MagazineOutProgress < MagazineInProgress))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(magazineOutProgress), magazineOutProgress, "magazineOutProgress must be above 0 and below magazineInProgress");
            }

            if (!(RegripProgress > MagazineInProgress))
            {
                throw new ArgumentOutOfRangeException(nameof(regripProgress), regripProgress, "regripProgress must be after magazineInProgress");
            }

            BumpHalfWidth = SpecGuard.PositiveFinite(bumpHalfWidth, nameof(bumpHalfWidth));
            YankFraction = SpecGuard.PositiveFinite(yankFraction, nameof(yankFraction));
        }

        public float EaseFraction { get; }

        public float MagazineOutProgress { get; }

        public float MagazineInProgress { get; }

        public float BumpHalfWidth { get; }

        public float YankFraction { get; }

        public float RegripProgress { get; }
    }
}
