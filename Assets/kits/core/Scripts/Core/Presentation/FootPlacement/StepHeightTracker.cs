using System;

namespace GameKit.Core
{
    public sealed class StepHeightTracker
    {
        private bool _tracking;
        private float _velocity;

        public StepHeightTracker(StepHeightSpec spec)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
        }

        public StepHeightSpec Spec { get; }

        public float Height { get; private set; }

        public bool IsTracking => _tracking;

        public void Reset()
        {
            _tracking = false;
            _velocity = 0f;
        }

        // ただの平滑化では、階段を上り続ける間ずっと遅れて膝が曲がりきるので、高さの変わる速さも追う。
        public float Track(float target, float deltaSeconds)
        {
            if (float.IsNaN(target) || float.IsInfinity(target))
            {
                return Height;
            }

            if (!_tracking || Math.Abs(target - Height) > Spec.SnapDistance)
            {
                _tracking = true;
                Height = target;
                _velocity = 0f;
                return Height;
            }

            if (!(deltaSeconds > 0f))
            {
                return Height;
            }

            var step = Math.Min(deltaSeconds, Spec.MaxStepSeconds);
            var frequency = Spec.Frequency;
            var error = target - Height;
            _velocity += frequency * frequency * error * step;
            Height += (_velocity + (2f * frequency * error)) * step;
            Height = Math.Max(target - Spec.MaxLag, Math.Min(target + Spec.MaxLag, Height));
            return Height;
        }
    }
}
