using System;
using System.Globalization;

namespace GameKit.Core
{
    // 譜面・判定幅・音の遅れの補正のログの行。kit ごとに違うのは頭に付ける Tag だけなので、KitLog と同じく Tag を受けて組み立てる。
    public static class RhythmLog
    {
        public static string ChartRejected(string tag, string name, string message)
        {
            return Checked(tag) + " the chart '" + name + "' could not be read (" + message + "); it cannot be played";
        }

        public static string JudgeWindowsRejected(string tag, string name, string message)
        {
            return Checked(tag) + " the judge windows '" + name + "' could not be read (" + message + "); using the built-in windows " + JudgeWindows.Default;
        }

        public static string CalibrationRejected(string tag, string name, string message)
        {
            return Checked(tag) + " the latency calibration '" + name + "' could not be read (" + message + "); using the built-in range";
        }

        public static string Calibrated(string tag, LatencyCalibrationResult result, int minTaps)
        {
            var counts = " from " + Count(result.UsedCount) + " of " + Count(result.TapCount) + " taps (" + Count(result.DiscardedCount) + " discarded)";
            switch (result.Status)
            {
                case LatencyCalibrationStatus.Measured:
                    return Checked(tag) + " latency offset set to " + Ms(result.OffsetMs) + counts;
                case LatencyCalibrationStatus.Clamped:
                    return Checked(tag) + " latency offset measured " + Ms(result.MeasuredMs) + counts + ", outside the allowed range; set to " + Ms(result.OffsetMs);
                case LatencyCalibrationStatus.TooFewTaps:
                    return Checked(tag) + " latency offset kept: only " + Count(result.UsedCount) + " of " + Count(result.TapCount) + " taps agreed with the others, below the " + Count(minTaps) + " needed";
                default:
                    throw new ArgumentOutOfRangeException(nameof(result), result.Status, "unknown latency calibration status");
            }
        }

        public static string LatencySettingsUnreadable(string tag, string slot, string message, double usedMs)
        {
            return Checked(tag) + " the saved latency offset '" + slot + "' could not be read (" + message + "); using " + Ms(usedMs) + " until it is saved again";
        }

        public static string LatencySettingsOutOfRange(string tag, string slot, double savedMs, double usedMs)
        {
            return Checked(tag) + " the saved latency offset '" + slot + "' is " + Ms(savedMs) + ", outside the allowed range; using " + Ms(usedMs);
        }

        public static string LatencySettingsNotSaved(string tag, string slot, string message)
        {
            return Checked(tag) + " the latency offset could not be saved to '" + slot + "' (" + message + "); the previous save is kept";
        }

        private static string Ms(double value)
        {
            return value.ToString("0.#", CultureInfo.InvariantCulture) + "ms";
        }

        private static string Count(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        private static string Checked(string tag)
        {
            return tag ?? throw new ArgumentNullException(nameof(tag));
        }
    }
}
