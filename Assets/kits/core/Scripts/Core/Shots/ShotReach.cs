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
                    // 続く段は同じ向きへ飛び続けるものとして足す。曲がる段でも、届く距離の上限としてはこれで足りる。
                    var reach = spec.Speed * spec.Lifetime;
                    var radius = spec.Radius;
                    for (var stage = spec.Then; stage != null; stage = stage.Then)
                    {
                        reach += stage.Kind == ShotKind.Placed ? 0f : stage.Speed * stage.Lifetime;
                        // pod の段は BurstRadius の広さで弾けるので、その広さまで届く。
                        radius = Math.Max(radius, stage.Kind == ShotKind.Pod ? stage.BurstRadius : stage.Radius);
                    }

                    return reach + radius;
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
