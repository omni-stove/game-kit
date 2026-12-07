using System;

namespace GameKit.Core
{
    // 射程を JSON に別の値で持たせないのは、速さや寿命を変えたときに射程だけ古いまま残らないようにするため。
    public static class ShotReach
    {
        // muzzleHeight を受け取るのは、放物線が銃口から床へ落ちるまでの間だけ進み、この高さで届く距離が変わるため。
        public static float Of(ShotPatternSpec spec, float muzzleHeight)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            SpecGuard.NonNegativeFinite(muzzleHeight, nameof(muzzleHeight));
            switch (spec.Kind)
            {
                case ShotKind.Straight:
                case ShotKind.Homing:
                    return (spec.Speed * spec.Lifetime) + spec.Radius;
                case ShotKind.Arc:
                    // 狙う向きは相手の中心なので、同じ高さの相手へはほぼ水平に出て、銃口の高さを落ちきる所で床に着く。
                    var fall = (float)Math.Sqrt(2.0 * muzzleHeight / spec.Gravity);
                    return (spec.Speed * Math.Min(fall, spec.Lifetime)) + spec.Radius;
                case ShotKind.Pod:
                    return (spec.Speed * spec.Lifetime) + spec.BurstRadius;
                case ShotKind.Placed:
                    return spec.Radius;
                default:
                    throw new ArgumentOutOfRangeException(nameof(spec), spec.Kind, "unknown shot kind");
            }
        }
    }
}
