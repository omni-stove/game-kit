using System;

namespace GameKit.Core
{
    public sealed class HumanLookTracker
    {
        private readonly HumanLookSpec _spec;
        private bool _following;

        public HumanLookTracker(HumanLookSpec spec)
        {
            _spec = spec ?? throw new ArgumentNullException(nameof(spec));
        }

        // 右が正。
        public float YawDegrees { get; private set; }

        // 上が正。
        public float PitchDegrees { get; private set; }

        public float Weight { get; private set; }

        public void Reset()
        {
            _following = false;
            YawDegrees = 0f;
            PitchDegrees = 0f;
            Weight = 0f;
        }

        public void Follow(float yawDegrees, float pitchDegrees, float targetWeight, float deltaSeconds)
        {
            SpecGuard.Fraction(targetWeight, nameof(targetWeight));
            SpecGuard.NonNegativeFinite(deltaSeconds, nameof(deltaSeconds));

            // 境目で向いたり戻ったりを繰り返さないよう、諦めたあとは余分に近づくまで向かない。
            var limit = _following ? _spec.GiveUpYawDegrees : Math.Max(0f, _spec.GiveUpYawDegrees - _spec.RegainMarginDegrees);
            _following = Math.Abs(yawDegrees) <= limit;
            if (!_following || !(targetWeight > 0f))
            {
                Fade(0f, deltaSeconds);
                return;
            }

            var yaw = Math.Max(-_spec.MaxYawDegrees, Math.Min(_spec.MaxYawDegrees, yawDegrees));
            var pitch = Math.Max(-_spec.MaxPitchDownDegrees, Math.Min(_spec.MaxPitchUpDegrees, pitchDegrees));

            // 重みが 0 の間の向きは見えないので、前に見ていた向きから振り直さない。
            var blend = Weight > 0f ? 1f - (float)Math.Exp(-_spec.Sharpness * deltaSeconds) : 1f;
            YawDegrees += (yaw - YawDegrees) * blend;
            PitchDegrees += (pitch - PitchDegrees) * blend;
            Fade(targetWeight, deltaSeconds);
        }

        public void Release(float deltaSeconds)
        {
            SpecGuard.NonNegativeFinite(deltaSeconds, nameof(deltaSeconds));
            _following = false;
            Fade(0f, deltaSeconds);
        }

        private void Fade(float target, float deltaSeconds)
        {
            var step = _spec.BlendSeconds > 0f ? deltaSeconds / _spec.BlendSeconds : 1f;
            Weight = Weight < target ? Math.Min(target, Weight + step) : Math.Max(target, Weight - step);
        }
    }
}
