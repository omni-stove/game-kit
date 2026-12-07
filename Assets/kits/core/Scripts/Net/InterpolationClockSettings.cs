using System;

namespace GameKit.Net
{
    // InterpolationClock の調整値。ここには既定値だけを置き、ゲームは自分の設定から作って渡す。
    public sealed class InterpolationClockSettings
    {
        public const float DefaultDelayTicks = 2f;
        public const float DefaultCatchUpGain = 0.1f;
        public const float DefaultMaxCatchUp = 0.2f;
        public const float DefaultMaxDriftSeconds = 0.5f;

        public InterpolationClockSettings(
            float delayTicks = DefaultDelayTicks,
            float catchUpGain = DefaultCatchUpGain,
            float maxCatchUp = DefaultMaxCatchUp,
            float maxDriftSeconds = DefaultMaxDriftSeconds)
        {
            if (!(delayTicks >= 0f) || float.IsInfinity(delayTicks))
            {
                throw new ArgumentOutOfRangeException(nameof(delayTicks), delayTicks, "delay must be zero or more");
            }

            if (!(catchUpGain >= 0f) || float.IsInfinity(catchUpGain))
            {
                throw new ArgumentOutOfRangeException(nameof(catchUpGain), catchUpGain, "catch-up gain must be finite and not negative");
            }

            // 1 以上だと遅れているときに時計が止まるか逆に進むので、1 未満に限る。
            if (!(maxCatchUp >= 0f) || maxCatchUp >= 1f)
            {
                throw new ArgumentOutOfRangeException(nameof(maxCatchUp), maxCatchUp, "max catch-up must be at least 0 and below 1");
            }

            if (!(maxDriftSeconds > 0f) || float.IsInfinity(maxDriftSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(maxDriftSeconds), maxDriftSeconds, "max drift must be finite and positive");
            }

            DelayTicks = delayTicks;
            CatchUpGain = catchUpGain;
            MaxCatchUp = maxCatchUp;
            MaxDriftSeconds = maxDriftSeconds;
        }

        public static InterpolationClockSettings Default { get; } = new InterpolationClockSettings();

        // 表示を最新の tick から遅らせる tick の数。大きいほど届き方の揺れに強く、遅れて見える。
        public float DelayTicks { get; }

        // 狙いの時刻とのずれ 1 tick あたり、時計の進む速さを何割増減させるか。
        public float CatchUpGain { get; }

        // 時計の進む速さを増減させる割合の上限。
        public float MaxCatchUp { get; }

        // 狙いの時刻とこの秒数より離れたら、寄せずにそこへ飛ぶ。
        public float MaxDriftSeconds { get; }
    }
}
