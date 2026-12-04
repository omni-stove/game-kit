using System;

namespace Shooter.Core
{
    public sealed class ReloadHandPath
    {
        // 寄せ始めるかを決める重みの差。進みが細かく揺れるだけで寄せをやり直し、手が遅れ続けないようにする。
        private const float _jumpTolerance = 1e-3f;

        private ReloadHandSpec _spec;
        private ReloadHandWeights _weights = ReloadHandWeights.Support;
        private ReloadHandWeights _returnFrom = ReloadHandWeights.Support;
        private float _returnElapsed;
        private bool _returning;
        private bool _wasReloading;
        private float _lastProgress;
        private ReloadStyle _lastStyle;
        private int _lastRounds;

        public ReloadHandPath(ReloadHandSpec spec = null)
        {
            _spec = spec ?? ReloadHandSpec.Default;
        }

        public ReloadHandSpec Spec
        {
            get => _spec;
            set => _spec = value ?? throw new ArgumentNullException(nameof(value));
        }

        public ReloadHandSegment Segment { get; private set; } = ReloadHandSegment.Rest;

        public ReloadHandWeights Weights => _weights;

        public bool IsReturning => _returning;

        public void Tick(float deltaSeconds, bool isReloading, float progress, ReloadStyle style, int rounds = 1)
        {
            if (!(deltaSeconds >= 0f) || float.IsInfinity(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "deltaSeconds must be a non-negative finite number");
            }

            var segment = isReloading ? Evaluate(progress, style, rounds, _spec) : ReloadHandSegment.Rest;
            var target = segment.Weights;
            var jumped = isReloading != _wasReloading
                || (isReloading && (progress < _lastProgress || style != _lastStyle || (style == ReloadStyle.PerRound && rounds != _lastRounds)));
            if (jumped && ReloadHandWeights.Distance(_weights, target) > _jumpTolerance && _spec.ReturnSeconds > 0f)
            {
                _returnFrom = _weights;
                _returnElapsed = 0f;
                _returning = true;
            }

            Segment = segment;
            _wasReloading = isReloading;
            _lastProgress = isReloading ? progress : 0f;
            _lastStyle = style;
            _lastRounds = rounds;

            if (_returning)
            {
                _returnElapsed += deltaSeconds;
                if (_returnElapsed >= _spec.ReturnSeconds)
                {
                    _returning = false;
                }
                else
                {
                    _weights = ReloadHandWeights.Lerp(_returnFrom, target, Smooth(_returnElapsed / _spec.ReturnSeconds));
                    return;
                }
            }

            _weights = target;
        }

        public void Reset()
        {
            _weights = ReloadHandWeights.Support;
            _returnFrom = ReloadHandWeights.Support;
            _returnElapsed = 0f;
            _returning = false;
            _wasReloading = false;
            _lastProgress = 0f;
            Segment = ReloadHandSegment.Rest;
        }

        public static ReloadHandSegment Evaluate(float progress, ReloadStyle style, int rounds = 1, ReloadHandSpec spec = null)
        {
            if (float.IsNaN(progress) || float.IsInfinity(progress))
            {
                throw new ArgumentOutOfRangeException(nameof(progress), progress, "progress must be a finite number");
            }

            spec = spec ?? ReloadHandSpec.Default;
            progress = Math.Clamp(progress, 0f, 1f);
            switch (style)
            {
                case ReloadStyle.Whole:
                    return EvaluateWhole(progress, spec);
                case ReloadStyle.PerRound:
                    if (rounds < 1)
                    {
                        throw new ArgumentOutOfRangeException(nameof(rounds), rounds, "rounds must be at least 1");
                    }

                    return EvaluatePerRound(progress, rounds, spec);
                default:
                    throw new ArgumentOutOfRangeException(nameof(style), style, "unknown reload style");
            }
        }

        private static ReloadHandSegment EvaluateWhole(float progress, ReloadHandSpec spec)
        {
            if (progress < spec.MagazineAt)
            {
                return Leg(ReloadHandPoint.Support, ReloadHandPoint.Magazine, progress, 0f, spec.MagazineAt);
            }

            if (progress < spec.HipAt)
            {
                return Leg(ReloadHandPoint.Magazine, ReloadHandPoint.Hip, progress, spec.MagazineAt, spec.HipAt);
            }

            if (progress < spec.MagazineReturnAt)
            {
                return Leg(ReloadHandPoint.Hip, ReloadHandPoint.Magazine, progress, spec.HipAt, spec.MagazineReturnAt);
            }

            return Leg(ReloadHandPoint.Magazine, ReloadHandPoint.Support, progress, spec.MagazineReturnAt, 1f);
        }

        private static ReloadHandSegment EvaluatePerRound(float progress, int rounds, ReloadHandSpec spec)
        {
            var scaled = progress * rounds;
            var round = Math.Min((int)Math.Floor(scaled), rounds - 1);
            var local = scaled - round;
            var first = round == 0;
            var last = round == rounds - 1;
            if (local < spec.RoundHipAt)
            {
                return Leg(first ? ReloadHandPoint.Support : ReloadHandPoint.Magazine, ReloadHandPoint.Hip, local, 0f, spec.RoundHipAt);
            }

            if (local < spec.RoundMagazineAt)
            {
                return Leg(ReloadHandPoint.Hip, ReloadHandPoint.Magazine, local, spec.RoundHipAt, spec.RoundMagazineAt);
            }

            return Leg(ReloadHandPoint.Magazine, last ? ReloadHandPoint.Support : ReloadHandPoint.Magazine, local, spec.RoundMagazineAt, 1f);
        }

        private static ReloadHandSegment Leg(ReloadHandPoint from, ReloadHandPoint to, float progress, float start, float end)
        {
            return new ReloadHandSegment(from, to, Smooth((progress - start) / (end - start)));
        }

        private static float Smooth(float t)
        {
            t = Math.Clamp(t, 0f, 1f);
            return t * t * (3f - (2f * t));
        }
    }
}
