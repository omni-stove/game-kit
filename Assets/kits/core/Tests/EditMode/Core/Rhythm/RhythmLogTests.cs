using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class RhythmLogTests
    {
        private const string _tag = "[Rhythm]";

        [Test]
        public void ReadFailuresNameTheFileAndWhatHappensNext()
        {
            Assert.That(
                RhythmLog.ChartRejected(_tag, "Charts/intro", "bad lane"),
                Is.EqualTo("[Rhythm] the chart 'Charts/intro' could not be read (bad lane); it cannot be played"));
            Assert.That(
                RhythmLog.JudgeWindowsRejected(_tag, "Tuning/judge-windows", "bad tier"),
                Is.EqualTo("[Rhythm] the judge windows 'Tuning/judge-windows' could not be read (bad tier); using the built-in windows perfect=40ms great=80ms good=120ms"));
            Assert.That(
                RhythmLog.CalibrationRejected(_tag, "Tuning/latency-calibration", "bad range"),
                Is.EqualTo("[Rhythm] the latency calibration 'Tuning/latency-calibration' could not be read (bad range); using the built-in range"));
        }

        [Test]
        public void CalibrationLinesSayWhatWasSet()
        {
            var measured = new LatencyCalibrationResult(LatencyCalibrationStatus.Measured, 31.24, 31.24, 10, 8);
            var clamped = new LatencyCalibrationResult(LatencyCalibrationStatus.Clamped, 300, 412.5, 8, 8);
            var tooFew = new LatencyCalibrationResult(LatencyCalibrationStatus.TooFewTaps, 0, 0, 9, 5);

            Assert.That(RhythmLog.Calibrated(_tag, measured, 8), Is.EqualTo("[Rhythm] latency offset set to 31.2ms from 8 of 10 taps (2 discarded)"));
            Assert.That(
                RhythmLog.Calibrated(_tag, clamped, 8),
                Is.EqualTo("[Rhythm] latency offset measured 412.5ms from 8 of 8 taps (0 discarded), outside the allowed range; set to 300ms"));
            Assert.That(
                RhythmLog.Calibrated(_tag, tooFew, 8),
                Is.EqualTo("[Rhythm] latency offset kept: only 5 of 9 taps agreed with the others, below the 8 needed"));
        }

        [Test]
        public void SavedLatencyLinesNameTheSlotAndTheOffsetInUse()
        {
            Assert.That(
                RhythmLog.LatencySettingsUnreadable(_tag, "latency", "bad version", 0),
                Is.EqualTo("[Rhythm] the saved latency offset 'latency' could not be read (bad version); using 0ms until it is saved again"));
            Assert.That(
                RhythmLog.LatencySettingsOutOfRange(_tag, "latency", 412.5, 300),
                Is.EqualTo("[Rhythm] the saved latency offset 'latency' is 412.5ms, outside the allowed range; using 300ms"));
            Assert.That(
                RhythmLog.LatencySettingsNotSaved(_tag, "latency", "disk full"),
                Is.EqualTo("[Rhythm] the latency offset could not be saved to 'latency' (disk full); the previous save is kept"));
        }

        [Test]
        public void ATagIsRequired()
        {
            Assert.Throws<ArgumentNullException>(() => RhythmLog.ChartRejected(null, "a", "b"));
            Assert.Throws<ArgumentNullException>(() => RhythmLog.LatencySettingsNotSaved(null, "a", "b"));
            Assert.Throws<ArgumentNullException>(() => RhythmLog.Calibrated(null, default(LatencyCalibrationResult), 8));
        }
    }
}
