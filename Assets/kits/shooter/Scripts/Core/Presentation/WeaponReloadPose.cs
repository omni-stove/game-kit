using System;

namespace Shooter.Core
{
    public static class WeaponReloadPose
    {
        // 弾倉ごと替える武器は、終わるときに構え直しているよう終盤で戻す。
        public static float Depth(WeaponReloadPoseSpec spec, bool reloading, bool perRound, float progress)
        {
            if (!reloading || float.IsNaN(progress))
            {
                return 0f;
            }

            return !perRound && progress > 1f - Spec(spec).EaseFraction ? 0f : 1f;
        }

        public static float Bump(WeaponReloadPoseSpec spec, bool reloading, bool perRound, float progress)
        {
            if (!reloading || float.IsNaN(progress))
            {
                return 0f;
            }

            var s = Spec(spec);
            return perRound
                ? Pulse(progress, 0.5f, s.BumpHalfWidth)
                : Math.Max(Pulse(progress, s.MagazineOutProgress, s.BumpHalfWidth), Pulse(progress, s.MagazineInProgress, s.BumpHalfWidth));
        }

        public static float MagazineHand(WeaponReloadPoseSpec spec, bool reloading, bool perRound, float progress)
        {
            if (!reloading || float.IsNaN(progress))
            {
                return 0f;
            }

            var s = Spec(spec);
            return perRound
                ? 1f
                : Math.Min(
                    Ramp(progress / s.MagazineOutProgress),
                    Ramp((s.RegripProgress - progress) / (s.RegripProgress - s.MagazineInProgress)));
        }

        public static float HandAway(WeaponReloadPoseSpec spec, bool reloading, bool perRound, float progress)
        {
            if (!reloading || float.IsNaN(progress))
            {
                return 0f;
            }

            if (perRound)
            {
                return 1f - Ramp(1f - (Math.Abs(progress - 0.5f) * 2f));
            }

            var s = Spec(spec);
            return Math.Min(
                Ramp((progress - s.MagazineOutProgress) / s.YankFraction),
                Ramp((s.MagazineInProgress - progress) / s.YankFraction));
        }

        private static WeaponReloadPoseSpec Spec(WeaponReloadPoseSpec spec)
        {
            return spec ?? throw new ArgumentNullException(nameof(spec));
        }

        private static float Ramp(float t)
        {
            var clamped = Math.Max(0f, Math.Min(1f, t));
            return clamped * clamped * (3f - (2f * clamped));
        }

        private static float Pulse(float progress, float center, float halfWidth)
        {
            var distance = Math.Abs(progress - center) / halfWidth;
            return distance >= 1f ? 0f : (float)(0.5 + (0.5 * Math.Cos(Math.PI * distance)));
        }
    }
}
