using System;

namespace GameKit.Net
{
    // 届いた tick へ飛ばずフレームの時間で少しずつ寄せるのは、届き方の揺れで表示が止まったり跳んだりしないため。
    public sealed class InterpolationClock
    {
        public const float DefaultDelayTicks = InterpolationClockSettings.DefaultDelayTicks;

        private readonly float _maxDriftTicks;

        public InterpolationClock(int tickRate, float delayTicks = DefaultDelayTicks)
            : this(tickRate, new InterpolationClockSettings(delayTicks))
        {
        }

        public InterpolationClock(int tickRate, InterpolationClockSettings settings)
        {
            if (tickRate <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(tickRate), tickRate, "tick rate must be positive");
            }

            Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            TickRate = tickRate;
            _maxDriftTicks = tickRate * settings.MaxDriftSeconds;
        }

        public int TickRate { get; }

        public InterpolationClockSettings Settings { get; }

        public float DelayTicks => Settings.DelayTicks;

        public bool HasStarted { get; private set; }

        // float で持つと長く動かしたサーバーの tick (2^23 以上) で 1 フレームの増分が丸めで消え、時計が進まなくなる。
        public double RenderTick { get; private set; }

        public void Advance(float deltaSeconds, int newestTick)
        {
            if (!(deltaSeconds >= 0f) || float.IsInfinity(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "delta must be zero or more");
            }

            var target = newestTick - (double)DelayTicks;
            if (!HasStarted || Math.Abs(target - RenderTick) > _maxDriftTicks)
            {
                HasStarted = true;
                RenderTick = target;
                return;
            }

            var error = (float)(target - RenderTick);
            var maxCatchUp = Settings.MaxCatchUp;
            var rate = 1f + Clamp(error * Settings.CatchUpGain, -maxCatchUp, maxCatchUp);
            RenderTick = Math.Min(RenderTick + ((double)deltaSeconds * TickRate * rate), newestTick);
        }

        private static float Clamp(float value, float min, float max)
        {
            return value < min ? min : value > max ? max : value;
        }
    }
}
