using System;

namespace GameKit.Core
{
    public sealed class BoomRecovery
    {
        public const float DefaultSeconds = 0.15f;

        // 指数で寄せると目標に着かないので、残りがこれより短くなったら戻し切る。
        public const float SettleDistance = 0.005f;

        private float _seconds = DefaultSeconds;
        private float? _limit;

        // 戻り切る秒数でなく時定数にするのは、戻る途中で目標の長さが変わっても速さが飛ばないため。
        public float Seconds
        {
            get => _seconds;
            set
            {
                RequireNonNegativeFinite(value, nameof(value));
                _seconds = value;
            }
        }

        public bool IsRecovering { get; private set; }

        public void Reset()
        {
            _limit = null;
            IsRecovering = false;
        }

        // 遮られていない間は上限を持たないので、望む長さそのものの変化 (肩の持ち替えや覗き込み) は遅れない。
        public float Step(float desired, float allowed, float deltaSeconds)
        {
            RequireNonNegativeFinite(desired, nameof(desired));
            RequireNonNegativeFinite(allowed, nameof(allowed));
            RequireNonNegativeFinite(deltaSeconds, nameof(deltaSeconds));

            var target = Math.Min(desired, allowed);
            if (!_limit.HasValue || target <= _limit.Value || _seconds <= 0f)
            {
                _limit = target;
            }
            else
            {
                var remaining = (target - _limit.Value) * (float)Math.Exp(-deltaSeconds / _seconds);
                _limit = remaining <= SettleDistance ? target : target - remaining;
            }

            var length = _limit.Value;
            IsRecovering = length < target;
            if (length >= desired)
            {
                _limit = null;
            }

            return length;
        }

        private static void RequireNonNegativeFinite(float value, string paramName)
        {
            if (!(value >= 0f) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(paramName, value, paramName + " must be a non-negative finite number");
            }
        }
    }
}
