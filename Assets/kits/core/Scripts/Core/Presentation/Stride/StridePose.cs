using System;

namespace GameKit.Core
{
    public readonly struct StridePose
    {
        public const float IdleBlend = 0f;
        public const float WalkBlend = 1f;
        public const float RunBlend = 2f;
        public const float FastRunBlend = 3f;

        private StridePose(float blend, float rate, float legDegrees, bool backward)
        {
            Blend = blend;
            Rate = rate;
            LegDegrees = legDegrees;
            Backward = backward;
        }

        public float Blend { get; }

        public float Rate { get; }

        public float LegDegrees { get; }

        public bool Backward { get; }

        public static StridePose For(StrideSpec spec, float right, float forward, bool wasBackward)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            if (float.IsNaN(right) || float.IsNaN(forward))
            {
                return new StridePose(IdleBlend, 1f, 0f, wasBackward);
            }

            var speed = (float)Math.Sqrt((right * right) + (forward * forward));
            var degrees = speed > 0f ? (float)(Math.Atan2(right, forward) * 180.0 / Math.PI) : 0f;
            var backward = Math.Abs(degrees) > (wasBackward ? spec.ForwardDegrees : spec.BackwardDegrees);
            if (backward)
            {
                degrees -= Math.Sign(degrees) * 180f;
            }

            var blend = BlendFor(spec, speed);
            var rate = speed > 0f ? Math.Max(spec.MinRate, Math.Min(spec.MaxRate, speed / ClipSpeed(spec, blend))) : 1f;
            return new StridePose(blend, backward ? -rate : rate, degrees, backward);
        }

        private static float BlendFor(StrideSpec spec, float speed)
        {
            if (speed <= spec.WalkClipSpeed)
            {
                return Math.Min(WalkBlend, speed / spec.WalkStartSpeed);
            }

            return speed <= spec.RunClipSpeed
                ? WalkBlend + ((speed - spec.WalkClipSpeed) / (spec.RunClipSpeed - spec.WalkClipSpeed))
                : RunBlend + Math.Min(1f, (speed - spec.RunClipSpeed) / (spec.FastRunStartSpeed - spec.RunClipSpeed));
        }

        private static float ClipSpeed(StrideSpec spec, float blend)
        {
            if (blend <= WalkBlend)
            {
                return spec.WalkClipSpeed;
            }

            return blend <= RunBlend
                ? spec.WalkClipSpeed + ((blend - WalkBlend) * (spec.RunClipSpeed - spec.WalkClipSpeed))
                : spec.RunClipSpeed + ((blend - RunBlend) * (spec.FastRunClipSpeed - spec.RunClipSpeed));
        }
    }
}
