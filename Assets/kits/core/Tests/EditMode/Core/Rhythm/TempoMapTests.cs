using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class TempoMapTests
    {
        private const double _tolerance = 1e-9;

        [Test]
        public void ABpmChangeCountsEachPartAtItsOwnSpeed()
        {
            // 拍 0〜4 は 120 BPM で 1 拍 0.5 秒、拍 4〜8 は 180 BPM で 1 拍 1/3 秒。拍 8 は 4 × 0.5 + 4 / 3 = 3.3333... 秒。
            var tempo = new TempoMap(new[] { new TempoChange(0, 120), new TempoChange(4, 180) });

            Assert.That(tempo.SecondsAt(0), Is.EqualTo(0.0).Within(_tolerance));
            Assert.That(tempo.SecondsAt(4), Is.EqualTo(2.0).Within(_tolerance));
            Assert.That(tempo.SecondsAt(8), Is.EqualTo(2.0 + (4.0 / 3.0)).Within(_tolerance));
            Assert.That(tempo.SecondsAt(2), Is.EqualTo(1.0).Within(_tolerance));
            Assert.That(tempo.BpmAt(3.999), Is.EqualTo(120.0));
            Assert.That(tempo.BpmAt(4), Is.EqualTo(180.0));
        }

        [Test]
        public void TheOffsetMovesEveryBeatLater()
        {
            var tempo = new TempoMap(new[] { new TempoChange(0, 120), new TempoChange(4, 180) }, 0.25);

            Assert.That(tempo.OffsetSeconds, Is.EqualTo(0.25));
            Assert.That(tempo.SecondsAt(0), Is.EqualTo(0.25).Within(_tolerance));
            Assert.That(tempo.SecondsAt(8), Is.EqualTo(0.25 + 2.0 + (4.0 / 3.0)).Within(_tolerance));
            Assert.That(tempo.BeatAt(0.25), Is.EqualTo(0.0).Within(_tolerance));
        }

        [Test]
        public void SecondsTurnBackIntoTheSameBeats()
        {
            var tempo = new TempoMap(new[] { new TempoChange(0, 120), new TempoChange(4, 180), new TempoChange(10, 90) }, 0.1);

            foreach (var beat in new[] { 0.0, 1.5, 4.0, 5.25, 8.0, 10.0, 17.75 })
            {
                Assert.That(tempo.BeatAt(tempo.SecondsAt(beat)), Is.EqualTo(beat).Within(_tolerance), beat.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }

            Assert.That(tempo.BeatAt(0.1 + 2.0 + (4.0 / 3.0)), Is.EqualTo(8.0).Within(_tolerance));
        }

        [Test]
        public void BeforeBeatZeroTheFirstBpmGoesOn()
        {
            var tempo = TempoMap.Constant(120, 1.0);

            Assert.That(tempo.SecondsAt(-2), Is.EqualTo(0.0).Within(_tolerance));
            Assert.That(tempo.BeatAt(0.0), Is.EqualTo(-2.0).Within(_tolerance));
            Assert.That(tempo.BeatAt(0.5), Is.EqualTo(-1.0).Within(_tolerance));
        }

        [Test]
        public void BarsFollowTheBeatsPerBar()
        {
            // 4/4 を 2 小節 (拍 0〜8)、そこから 3/4。
            var tempo = new TempoMap(new[] { new TempoChange(0, 120, 4), new TempoChange(8, 150, 3) });

            Assert.That(tempo.BarAt(0), Is.EqualTo(0));
            Assert.That(tempo.BarAt(3.9), Is.EqualTo(0));
            Assert.That(tempo.BarAt(4), Is.EqualTo(1));
            Assert.That(tempo.BarAt(8), Is.EqualTo(2));
            Assert.That(tempo.BarAt(10.9), Is.EqualTo(2));
            Assert.That(tempo.BarAt(11), Is.EqualTo(3));
            Assert.That(tempo.BarAt(-0.5), Is.EqualTo(-1));
            Assert.That(tempo.BarStartBeat(0), Is.EqualTo(0.0));
            Assert.That(tempo.BarStartBeat(2), Is.EqualTo(8.0));
            Assert.That(tempo.BarStartBeat(3), Is.EqualTo(11.0));
            Assert.That(tempo.BarStartBeat(-1), Is.EqualTo(-4.0));
            Assert.That(tempo.BeatsPerBarAt(7.5), Is.EqualTo(4));
            Assert.That(tempo.BeatsPerBarAt(8), Is.EqualTo(3));
        }

        [Test]
        public void ATempoChangeInsideABarKeepsTheBars()
        {
            var tempo = new TempoMap(new[] { new TempoChange(0, 120, 4), new TempoChange(2, 180, 4), new TempoChange(8, 150, 3) });

            Assert.That(tempo.BarAt(8), Is.EqualTo(2));
            Assert.That(tempo.BarStartBeat(3), Is.EqualTo(11.0));
        }

        [Test]
        public void ABadTempoMapIsRefused()
        {
            Assert.Throws<ArgumentNullException>(() => new TempoMap(null));
            Assert.Throws<ArgumentException>(() => new TempoMap(Array.Empty<TempoChange>()));
            Assert.Throws<ArgumentException>(() => new TempoMap(new TempoChange[] { null }));
            Assert.Throws<ArgumentException>(() => new TempoMap(new[] { new TempoChange(1, 120) }));
            Assert.Throws<ArgumentException>(() => new TempoMap(new[] { new TempoChange(0, 120), new TempoChange(4, 140), new TempoChange(4, 160) }));
            Assert.Throws<ArgumentException>(() => new TempoMap(new[] { new TempoChange(0, 120), new TempoChange(4, 140), new TempoChange(2, 160) }));
            Assert.Throws<ArgumentException>(() => new TempoMap(new[] { new TempoChange(0, 120, 4), new TempoChange(6, 120, 3) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => TempoMap.Constant(120, double.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => TempoMap.Constant(120, TempoMap.MaxOffsetSeconds + 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => TempoMap.Constant(120).SecondsAt(double.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => TempoMap.Constant(120).BeatAt(double.PositiveInfinity));
        }

        [Test]
        public void ABadTempoChangeNamesItsArgument()
        {
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => new TempoChange(-1, 120)).ParamName, Is.EqualTo("beat"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => new TempoChange(double.NaN, 120)).ParamName, Is.EqualTo("beat"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => new TempoChange(0, 0)).ParamName, Is.EqualTo("bpm"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => new TempoChange(0, double.PositiveInfinity)).ParamName, Is.EqualTo("bpm"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => new TempoChange(0, 120, 0)).ParamName, Is.EqualTo("beatsPerBar"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => new TempoChange(0, 120, TempoChange.MaxBeatsPerBar + 1)).ParamName, Is.EqualTo("beatsPerBar"));
        }
    }
}
