using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 拍に合わせて叩いた時刻の列から、音の遅れの補正値を出す。
    // 平均だけだと叩き損ねた 1 回に引きずられるので、中央値から OutlierMs より離れた叩きを捨ててから平均を取る。
    public sealed class LatencyCalibration
    {
        public LatencyCalibration(LatencyCalibrationSpec spec)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
        }

        public LatencyCalibrationSpec Spec { get; }

        // tapSeconds は tempo と同じ時計 (曲の再生位置の秒) で測った叩いた時刻。各叩きは一番近い拍と比べる。
        public LatencyCalibrationResult MeasureTaps(IEnumerable<double> tapSeconds, TempoMap tempo)
        {
            if (tapSeconds == null)
            {
                throw new ArgumentNullException(nameof(tapSeconds));
            }

            if (tempo == null)
            {
                throw new ArgumentNullException(nameof(tempo));
            }

            var offsets = new List<double>();
            foreach (var tap in tapSeconds)
            {
                SpecGuard.Finite(tap, nameof(tapSeconds));
                var beat = Math.Round(tempo.BeatAt(tap), MidpointRounding.AwayFromZero);
                offsets.Add(tap - tempo.SecondsAt(beat));
            }

            return Measure(offsets);
        }

        // offsetSeconds は叩いた時刻から狙った拍の時刻を引いた秒の列。
        public LatencyCalibrationResult Measure(IEnumerable<double> offsetSeconds)
        {
            if (offsetSeconds == null)
            {
                throw new ArgumentNullException(nameof(offsetSeconds));
            }

            var offsetsMs = new List<double>();
            foreach (var offset in offsetSeconds)
            {
                SpecGuard.Finite(offset, nameof(offsetSeconds));
                offsetsMs.Add(offset * 1000.0);
            }

            if (offsetsMs.Count < Spec.MinTaps)
            {
                return TooFew(offsetsMs.Count, offsetsMs.Count);
            }

            var median = Median(offsetsMs);
            var sum = 0.0;
            var used = 0;
            foreach (var offset in offsetsMs)
            {
                if (Math.Abs(offset - median) <= Spec.OutlierMs)
                {
                    sum += offset;
                    used++;
                }
            }

            if (used < Spec.MinTaps)
            {
                return TooFew(offsetsMs.Count, used);
            }

            var measured = sum / used;
            if (measured < Spec.MinOffsetMs || measured > Spec.MaxOffsetMs)
            {
                var clamped = Math.Min(Math.Max(measured, Spec.MinOffsetMs), Spec.MaxOffsetMs);
                return new LatencyCalibrationResult(LatencyCalibrationStatus.Clamped, clamped, measured, offsetsMs.Count, used);
            }

            return new LatencyCalibrationResult(LatencyCalibrationStatus.Measured, measured, measured, offsetsMs.Count, used);
        }

        private static LatencyCalibrationResult TooFew(int tapCount, int usedCount)
        {
            return new LatencyCalibrationResult(LatencyCalibrationStatus.TooFewTaps, 0.0, 0.0, tapCount, usedCount);
        }

        private static double Median(List<double> values)
        {
            var sorted = values.ToArray();
            Array.Sort(sorted);
            var middle = sorted.Length / 2;
            return sorted.Length % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2.0;
        }
    }
}
