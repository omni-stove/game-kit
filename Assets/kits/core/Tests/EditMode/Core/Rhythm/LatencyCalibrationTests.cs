using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class LatencyCalibrationTests
    {
        private const double _tolerance = 1e-6;

        // 平均 30 ms 遅れの 8 回。
        private static readonly double[] _steadyMs = { 28, 30, 32, 29, 31, 30, 27, 33 };

        private static readonly double[] _oneTap = { 0.0 };

        [Test]
        public void OutliersAreDroppedBeforeAveraging()
        {
            // 叩き損ねた 2 回 (+250 ms と -200 ms) を混ぜても、中央値 30 ms から 50 ms 以内の 8 回だけで平均する。
            var offsets = Seconds(_steadyMs);
            offsets.Insert(3, 0.250);
            offsets.Add(-0.200);

            var result = new LatencyCalibration(LatencyCalibrationSpec.Default).Measure(offsets);

            Assert.That(result.Status, Is.EqualTo(LatencyCalibrationStatus.Measured));
            Assert.That(result.HasOffset, Is.True);
            Assert.That(result.OffsetMs, Is.EqualTo(30.0).Within(_tolerance));
            Assert.That(result.MeasuredMs, Is.EqualTo(30.0).Within(_tolerance));
            Assert.That(result.TapCount, Is.EqualTo(10));
            Assert.That(result.UsedCount, Is.EqualTo(8));
            Assert.That(result.DiscardedCount, Is.EqualTo(2));
        }

        [Test]
        public void WithoutOutliersEveryTapCounts()
        {
            var result = new LatencyCalibration(LatencyCalibrationSpec.Default).Measure(Seconds(_steadyMs));

            Assert.That(result.OffsetMs, Is.EqualTo(30.0).Within(_tolerance));
            Assert.That(result.DiscardedCount, Is.EqualTo(0));
        }

        [Test]
        public void TapsAreComparedWithTheNearestBeat()
        {
            // 120 BPM (1 拍 0.5 秒)、曲頭の空き 0.1 秒。11 回叩き、うち 2 回は大きく外す。
            var tempo = TempoMap.Constant(120, 0.1);
            var taps = new List<double>();
            for (var i = 0; i < _steadyMs.Length; i++)
            {
                taps.Add(tempo.SecondsAt(4 + i) + (_steadyMs[i] / 1000.0));
            }

            taps.Add(tempo.SecondsAt(20) + 0.180);
            taps.Add(tempo.SecondsAt(21) - 0.150);
            taps.Add(tempo.SecondsAt(22) - 0.010);

            var result = new LatencyCalibration(LatencyCalibrationSpec.Default).MeasureTaps(taps, tempo);

            // +180 ms と -150 ms は中央値 30 ms から 50 ms より離れるので捨て、8 回と -10 ms の 1 回が残る。(240 - 10) / 9 ms。
            Assert.That(result.Status, Is.EqualTo(LatencyCalibrationStatus.Measured));
            Assert.That(result.UsedCount, Is.EqualTo(9));
            Assert.That(result.OffsetMs, Is.EqualTo(230.0 / 9.0).Within(_tolerance));
        }

        [Test]
        public void TapsBeforeBeatZeroStillCount()
        {
            var tempo = TempoMap.Constant(120, 2.0);
            var taps = new List<double>();
            for (var i = 0; i < 8; i++)
            {
                taps.Add(tempo.SecondsAt(-4 + i) + 0.015);
            }

            var result = new LatencyCalibration(LatencyCalibrationSpec.Default).MeasureTaps(taps, tempo);

            Assert.That(result.OffsetMs, Is.EqualTo(15.0).Within(_tolerance));
        }

        [Test]
        public void TooFewTapsKeepTheCurrentOffset()
        {
            var calibration = new LatencyCalibration(LatencyCalibrationSpec.Default);

            var short7 = calibration.Measure(Seconds(new double[] { 30, 30, 30, 30, 30, 30, 30 }));
            var scattered = calibration.Measure(Seconds(new double[] { 30, 30, 30, 30, 30, 30, 200, -200 }));

            Assert.That(short7.Status, Is.EqualTo(LatencyCalibrationStatus.TooFewTaps));
            Assert.That(short7.HasOffset, Is.False);
            Assert.That(short7.OffsetMs, Is.EqualTo(0.0));
            Assert.That(short7.TapCount, Is.EqualTo(7));
            Assert.That(short7.UsedCount, Is.EqualTo(7));
            Assert.That(short7.DiscardedCount, Is.EqualTo(0));
            Assert.That(scattered.Status, Is.EqualTo(LatencyCalibrationStatus.TooFewTaps));
            Assert.That(scattered.UsedCount, Is.EqualTo(6));
            Assert.That(scattered.DiscardedCount, Is.EqualTo(2));
        }

        [Test]
        public void AnOffsetOutsideTheRangeIsClamped()
        {
            var spec = new LatencyCalibrationSpec(minTaps: 4, outlierMs: 50, minOffsetMs: -10, maxOffsetMs: 20);
            var calibration = new LatencyCalibration(spec);

            var late = calibration.Measure(Seconds(new double[] { 30, 30, 30, 30 }));
            var early = calibration.Measure(Seconds(new double[] { -40, -40, -40, -40 }));
            var inside = calibration.Measure(Seconds(new double[] { 19, 19, 19, 19 }));

            Assert.That(late.Status, Is.EqualTo(LatencyCalibrationStatus.Clamped));
            Assert.That(late.HasOffset, Is.True);
            Assert.That(late.OffsetMs, Is.EqualTo(20.0));
            Assert.That(late.MeasuredMs, Is.EqualTo(30.0).Within(_tolerance));
            Assert.That(early.Status, Is.EqualTo(LatencyCalibrationStatus.Clamped));
            Assert.That(early.OffsetMs, Is.EqualTo(-10.0));
            Assert.That(inside.Status, Is.EqualTo(LatencyCalibrationStatus.Measured));
            Assert.That(inside.OffsetMs, Is.EqualTo(19.0).Within(_tolerance));
        }

        [Test]
        public void BadInputIsRefused()
        {
            var calibration = new LatencyCalibration(LatencyCalibrationSpec.Default);

            Assert.Throws<ArgumentNullException>(() => new LatencyCalibration(null));
            Assert.Throws<ArgumentNullException>(() => calibration.Measure(null));
            Assert.Throws<ArgumentNullException>(() => calibration.MeasureTaps(null, TempoMap.Constant(120)));
            Assert.Throws<ArgumentNullException>(() => calibration.MeasureTaps(_oneTap, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => calibration.Measure(new[] { double.NaN }));
            Assert.Throws<ArgumentOutOfRangeException>(() => calibration.MeasureTaps(new[] { double.PositiveInfinity }, TempoMap.Constant(120)));
        }

        [Test]
        public void ABadSpecNamesItsArgument()
        {
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => new LatencyCalibrationSpec(minTaps: 0)).ParamName, Is.EqualTo("minTaps"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => new LatencyCalibrationSpec(outlierMs: 0)).ParamName, Is.EqualTo("outlierMs"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => new LatencyCalibrationSpec(outlierMs: double.NaN)).ParamName, Is.EqualTo("outlierMs"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => new LatencyCalibrationSpec(minOffsetMs: -2000)).ParamName, Is.EqualTo("minOffsetMs"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => new LatencyCalibrationSpec(maxOffsetMs: double.NaN)).ParamName, Is.EqualTo("maxOffsetMs"));
            Assert.That(Assert.Throws<ArgumentException>(() => new LatencyCalibrationSpec(minOffsetMs: 10, maxOffsetMs: 5)).ParamName, Is.EqualTo("maxOffsetMs"));
        }

        private static List<double> Seconds(double[] milliseconds)
        {
            var list = new List<double>(milliseconds.Length);
            foreach (var ms in milliseconds)
            {
                list.Add(ms / 1000.0);
            }

            return list;
        }
    }
}
