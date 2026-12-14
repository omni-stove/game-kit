using System;

namespace GameKit.Core
{
    public sealed class LatencyCalibrationSpec
    {
        public const int DefaultMinTaps = 8;
        public const double DefaultOutlierMs = 50.0;
        public const double DefaultMinOffsetMs = -300.0;
        public const double DefaultMaxOffsetMs = 300.0;

        public const int MaxTaps = 1000;

        // 補正が半拍を超えると近い拍を取り違えるので、どの BPM でもそれより十分小さい値までにする。
        public const double MaxAbsOffsetMs = 1000.0;

        // 引数名は補正 JSON の項目名と同じにする。SpecJsonReader が ArgumentException の ParamName で断った項目を示すため。
        public LatencyCalibrationSpec(
            int minTaps = DefaultMinTaps,
            double outlierMs = DefaultOutlierMs,
            double minOffsetMs = DefaultMinOffsetMs,
            double maxOffsetMs = DefaultMaxOffsetMs)
        {
            if (minTaps < 1 || minTaps > MaxTaps)
            {
                throw new ArgumentOutOfRangeException(nameof(minTaps), minTaps, "minTaps must be between 1 and " + MaxTaps);
            }

            if (!(outlierMs > 0.0 && outlierMs <= MaxAbsOffsetMs))
            {
                throw new ArgumentOutOfRangeException(nameof(outlierMs), outlierMs, "outlierMs must be greater than 0 and at most " + Text(MaxAbsOffsetMs));
            }

            if (!(Math.Abs(minOffsetMs) <= MaxAbsOffsetMs))
            {
                throw new ArgumentOutOfRangeException(nameof(minOffsetMs), minOffsetMs, "minOffsetMs must be between -" + Text(MaxAbsOffsetMs) + " and " + Text(MaxAbsOffsetMs));
            }

            if (!(Math.Abs(maxOffsetMs) <= MaxAbsOffsetMs))
            {
                throw new ArgumentOutOfRangeException(nameof(maxOffsetMs), maxOffsetMs, "maxOffsetMs must be between -" + Text(MaxAbsOffsetMs) + " and " + Text(MaxAbsOffsetMs));
            }

            if (!(minOffsetMs <= maxOffsetMs))
            {
                throw new ArgumentException(
                    "maxOffsetMs is " + Text(maxOffsetMs) + ", which is below the minOffsetMs " + Text(minOffsetMs), nameof(maxOffsetMs));
            }

            MinTaps = minTaps;
            OutlierMs = outlierMs;
            MinOffsetMs = minOffsetMs;
            MaxOffsetMs = maxOffsetMs;
        }

        public static LatencyCalibrationSpec Default { get; } = new LatencyCalibrationSpec();

        public int MinTaps { get; }

        // 全部のずれの中央値からこれより離れた叩きを外れ値として捨てる。
        public double OutlierMs { get; }

        public double MinOffsetMs { get; }

        public double MaxOffsetMs { get; }

        private static string Text(double value)
        {
            return JsonWriter.DoubleText(value);
        }
    }
}
