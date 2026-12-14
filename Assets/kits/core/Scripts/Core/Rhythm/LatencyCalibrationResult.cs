namespace GameKit.Core
{
    public readonly struct LatencyCalibrationResult
    {
        public LatencyCalibrationResult(LatencyCalibrationStatus status, double offsetMs, double measuredMs, int tapCount, int usedCount)
        {
            Status = status;
            OffsetMs = offsetMs;
            MeasuredMs = measuredMs;
            TapCount = tapCount;
            UsedCount = usedCount;
        }

        public LatencyCalibrationStatus Status { get; }

        // 拍より遅れて叩くほど正になる補正値。TooFewTaps では 0 で、今の補正値を変えてはいけない。
        public double OffsetMs { get; }

        // 範囲に寄せる前の値。Clamped のとき、どれだけ外れたかをログで見られるよう残す。
        public double MeasuredMs { get; }

        public int TapCount { get; }

        public int UsedCount { get; }

        public int DiscardedCount => TapCount - UsedCount;

        public bool HasOffset => Status != LatencyCalibrationStatus.TooFewTaps;
    }
}
