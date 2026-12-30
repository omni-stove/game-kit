using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class MusicSeamSpecTests
    {
        private const double _lead = 0.1;

        private static readonly int[] _chosenBars = { 5, 2 };

        private static readonly int[] _negativeBars = { -1 };

        // 120 BPM の 4 拍子なので 1 小節は 2 秒、4 小節は 8 秒。
        [TestCase(3.0, 32.0, 5.0)]
        [TestCase(7.95, 32.0, 8.05)]
        [TestCase(9.0, 12.0, 3.0)]
        [TestCase(11.95, 12.0, 8.05)]
        public void ALoopWaitsForTheNextFourBarsOrItsEnd(double position, double length, double expected)
        {
            Assert.That(Wait(new MusicSeamSpec(TempoMap.Constant(120.0)), position, length), Is.EqualTo(expected).Within(1e-6));
        }

        [TestCase(3.0, 1.0)]
        [TestCase(5.0, 5.0)]
        [TestCase(11.0, 21.0)]
        public void ChosenBarsReplaceTheInterval(double position, double expected)
        {
            var seams = new MusicSeamSpec(TempoMap.Constant(120.0), bars: _chosenBars);

            Assert.That(Wait(seams, position, 32.0), Is.EqualTo(expected).Within(1e-6));
        }

        [Test]
        public void TheOffsetAndTheMeterMoveTheSeams()
        {
            Assert.That(Wait(new MusicSeamSpec(TempoMap.Constant(120.0, 1.0)), 3.0, 32.0), Is.EqualTo(6.0).Within(1e-6));
            Assert.That(Wait(new MusicSeamSpec(TempoMap.Constant(120.0, 0.0, 3), 1), 2.0, 32.0), Is.EqualTo(1.0).Within(1e-6));
        }

        [Test]
        public void ASongThatPlaysOnceHasNoSeamAfterItsEnd()
        {
            var seams = new MusicSeamSpec(TempoMap.Constant(120.0));

            Assert.That(seams.TryWait(11.0, 12.0, false, _lead, out var wait), Is.True);
            Assert.That(wait, Is.EqualTo(1.0).Within(1e-6));
            Assert.That(seams.TryWait(11.95, 12.0, false, _lead, out _), Is.False);
        }

        [Test]
        public void InvalidValuesAreRejected()
        {
            var tempo = TempoMap.Constant(120.0);

            Assert.Throws<ArgumentNullException>(() => new MusicSeamSpec(null));
            Assert.Throws<ArgumentOutOfRangeException>(() => new MusicSeamSpec(tempo, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new MusicSeamSpec(tempo, 4, _negativeBars));
            Assert.Throws<ArgumentOutOfRangeException>(() => new MusicSeamSpec(tempo).TryWait(0.0, 0.0, true, _lead, out _));
            Assert.Throws<ArgumentOutOfRangeException>(() => new MusicSeamSpec(tempo).TryWait(0.0, 1.0, true, -1.0, out _));
        }

        private static double Wait(MusicSeamSpec seams, double position, double length)
        {
            Assert.That(seams.TryWait(position, length, true, _lead, out var wait), Is.True);
            return wait;
        }
    }
}
