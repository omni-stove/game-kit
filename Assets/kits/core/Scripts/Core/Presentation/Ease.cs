using System;

namespace GameKit.Core
{
    public static class Ease
    {
        private const float _bounceScale = 7.5625f;
        private const float _bounceSpan = 2.75f;

        public static float Evaluate(EaseKind kind, float progress)
        {
            return Evaluate(kind, progress, EaseSpec.Default);
        }

        public static float Evaluate(EaseKind kind, float progress, EaseSpec spec)
        {
            SpecGuard.Defined(kind, nameof(kind));
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            if (float.IsNaN(progress))
            {
                throw new ArgumentOutOfRangeException(nameof(progress), progress, nameof(progress) + " must be a number");
            }

            // 端を式に任せると float の誤差で 0 や 1 からわずかにずれ、終わった値が終了値に揃わないので、両端は値を決めて返す。
            if (progress <= 0f)
            {
                return 0f;
            }

            if (progress >= 1f)
            {
                return 1f;
            }

            var t = progress;
            switch (kind)
            {
                case EaseKind.EaseInQuad:
                    return t * t;
                case EaseKind.EaseOutQuad:
                    return 1f - ((1f - t) * (1f - t));
                case EaseKind.EaseInOutQuad:
                    return t < 0.5f ? 2f * t * t : 1f - (2f * (1f - t) * (1f - t));
                case EaseKind.EaseInCubic:
                    return t * t * t;
                case EaseKind.EaseOutCubic:
                    return 1f - Cube(1f - t);
                case EaseKind.EaseInOutCubic:
                    return t < 0.5f ? 4f * t * t * t : 1f - (4f * Cube(1f - t));
                case EaseKind.EaseOutBack:
                    return OutBack(t, spec.BackOvershoot);
                case EaseKind.EaseOutElastic:
                    return OutElastic(t, spec.ElasticPeriod);
                case EaseKind.EaseOutBounce:
                    return OutBounce(t);
                default:
                    return t;
            }
        }

        private static float Cube(float value)
        {
            return value * value * value;
        }

        private static float OutBack(float t, float overshoot)
        {
            var u = t - 1f;
            return 1f + ((overshoot + 1f) * u * u * u) + (overshoot * u * u);
        }

        private static float OutElastic(float t, float period)
        {
            // 揺れの始まりを周期の 1/4 ずらし、t = 0 で sin が -1 になって 0 から動き出すようにする。
            var phase = (t - (period / 4f)) * (2.0 * Math.PI) / period;
            return (float)((Math.Pow(2.0, -10.0 * t) * Math.Sin(phase)) + 1.0);
        }

        // 跳ねる区間の切れ目と高さは、_bounceScale = _bounceSpan の 2 乗で各区間の端が 1 に届くよう決まっているので、調整値にしない。
        private static float OutBounce(float t)
        {
            if (t < 1f / _bounceSpan)
            {
                return _bounceScale * t * t;
            }

            if (t < 2f / _bounceSpan)
            {
                var u = t - (1.5f / _bounceSpan);
                return (_bounceScale * u * u) + 0.75f;
            }

            if (t < 2.5f / _bounceSpan)
            {
                var u = t - (2.25f / _bounceSpan);
                return (_bounceScale * u * u) + 0.9375f;
            }

            var v = t - (2.625f / _bounceSpan);
            return (_bounceScale * v * v) + 0.984375f;
        }
    }
}
