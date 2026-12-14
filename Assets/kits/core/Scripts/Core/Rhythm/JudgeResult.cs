namespace GameKit.Core
{
    public readonly struct JudgeResult
    {
        public const int MissIndex = -1;

        public JudgeResult(int tierIndex, string tierId, double offsetSeconds)
        {
            TierIndex = tierIndex;
            TierId = tierId ?? string.Empty;
            OffsetSeconds = offsetSeconds;
        }

        // 外れは MissIndex で、TierId は空になる。
        public int TierIndex { get; }

        public string TierId { get; }

        // 叩いた時刻からノーツの時刻を引いた秒。負なら早い。
        public double OffsetSeconds { get; }

        public bool IsHit => TierIndex != MissIndex;

        public bool IsMiss => TierIndex == MissIndex;

        public bool IsEarly => OffsetSeconds < 0.0;

        public bool IsLate => OffsetSeconds > 0.0;

        public static JudgeResult Miss(double offsetSeconds)
        {
            return new JudgeResult(MissIndex, string.Empty, offsetSeconds);
        }
    }
}
