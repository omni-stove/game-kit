using System;

namespace Shooter.Core
{
    // めり込みは、まず握りごと武器の軸に沿って引いて消し、引ける上限を超えた分は握りを軸に先端を上げて消す。
    // 引くだけでは長い武器がカメラの近くで切れ、上げるだけでは短い武器が壁際で真上を向く。
    public static class WeaponWallClearance
    {
        public static Clearance Resolve(float penetrationMeters, float weaponLengthMeters, float maxPullMeters, float maxTiltDegrees)
        {
            if (!(penetrationMeters > 0f))
            {
                return default;
            }

            var pull = Math.Min(penetrationMeters, Math.Max(0f, maxPullMeters));
            var rest = penetrationMeters - pull;
            if (!(rest > 0f) || !(weaponLengthMeters > 0f))
            {
                return new Clearance(pull, 0f);
            }

            // 握りを軸に θ 上げると、先端の前への届きは L から L·cosθ に縮む。縮みを残りのめり込みに合わせる。
            var cos = Math.Max(-1f, Math.Min(1f, 1f - (rest / weaponLengthMeters)));
            var tilt = (float)(Math.Acos(cos) * 180.0 / Math.PI);
            return new Clearance(pull, Math.Min(tilt, Math.Max(0f, maxTiltDegrees)));
        }

        public static float Approach(float current, float target, float sharpness, float deltaSeconds)
        {
            if (!(deltaSeconds > 0f) || !(sharpness > 0f))
            {
                return current;
            }

            var t = 1f - (float)Math.Exp(-sharpness * deltaSeconds);
            return current + ((target - current) * t);
        }

        public readonly struct Clearance
        {
            public Clearance(float pullMeters, float tiltDegrees)
            {
                PullMeters = pullMeters;
                TiltDegrees = tiltDegrees;
            }

            public float PullMeters { get; }

            public float TiltDegrees { get; }
        }
    }
}
