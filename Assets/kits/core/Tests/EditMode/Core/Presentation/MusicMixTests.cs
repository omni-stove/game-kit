using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class MusicMixTests
    {
        private const double _shift = 0.06;

        [TestCase(-1.0, 1f, 0f, 0f, 1f)]
        [TestCase(0.0, 1f, 0f, 0f, 1f)]
        [TestCase(0.25, 1f, 0.70711f, 0f, 1f)]
        [TestCase(0.5, 1f, 1f, 0.5f, 0.5f)]
        [TestCase(0.75, 0.70711f, 1f, 1f, 0f)]
        [TestCase(1.0, 0f, 1f, 1f, 0f)]
        public void TheLowsSwapInTheMiddle(double progress, float outVolume, float inVolume, float outLowCut, float inLowCut)
        {
            var levels = MusicMixLevels.At(progress);

            Assert.That(levels.OutVolume, Is.EqualTo(outVolume).Within(1e-4f));
            Assert.That(levels.InVolume, Is.EqualTo(inVolume).Within(1e-4f));
            Assert.That(levels.OutLowCut, Is.EqualTo(outLowCut).Within(1e-4f));
            Assert.That(levels.InLowCut, Is.EqualTo(inLowCut).Within(1e-4f));
        }

        [Test]
        public void TheNextSongTakesTheTempoAndStartsOnItsFirstBar()
        {
            var plan = Plan(TempoMap.Constant(120.0), 8.0, TempoMap.Constant(125.0, 0.5));

            Assert.That(plan.Rate, Is.EqualTo(0.96).Within(1e-9));
            Assert.That(plan.StartSeconds, Is.EqualTo(0.5).Within(1e-9));
            Assert.That(plan.Seconds, Is.EqualTo(8.0).Within(1e-9));
        }

        [Test]
        public void ASongAlreadyOffItsTempoIsMatchedAsItPlays()
        {
            var plan = Plan(TempoMap.Constant(120.0), 8.0, TempoMap.Constant(120.0), fromRate: 0.96);

            Assert.That(plan.Rate, Is.EqualTo(0.96).Within(1e-9));
            Assert.That(plan.Seconds, Is.EqualTo(8.0 / 0.96).Within(1e-9));
        }

        [Test]
        public void SongsThatCannotShareTheirBarsAreNotMixed()
        {
            var tempo = TempoMap.Constant(120.0);

            Assert.That(Plan(tempo, 8.0, TempoMap.Constant(130.0)), Is.Null, "too far apart");
            Assert.That(Plan(tempo, 8.0, TempoMap.Constant(120.0, 0.0, 3)), Is.Null, "another meter");
            Assert.That(Plan(tempo, 8.0, new TempoMap(new[] { new TempoChange(0.0, 120.0), new TempoChange(16.0, 122.0) })), Is.Null, "a tempo that changes");
            Assert.That(Plan(tempo, 9.0, tempo), Is.Null, "the seam is off the bars");
            Assert.That(Plan(tempo, 8.0, tempo, bars: 0), Is.Null, "no bars to overlap");
        }

        [Test]
        public void AMixOverTheLoopPointNeedsWholeBars()
        {
            var tempo = TempoMap.Constant(120.0);

            Assert.That(Plan(tempo, 28.0, tempo), Is.Not.Null);
            Assert.That(Plan(tempo, 32.0, tempo), Is.Not.Null, "the loop point itself");
            Assert.That(Plan(tempo, 28.0, tempo, fromLoops: false), Is.Null, "the song ends during the mix");
            Assert.That(Plan(tempo, 28.0, tempo, fromLength: 33.0), Is.Null, "the bars shift at the loop point");
        }

        [Test]
        public void InvalidValuesAreRejected()
        {
            var tempo = TempoMap.Constant(120.0);

            Assert.Throws<ArgumentOutOfRangeException>(() => MusicMixLevels.At(double.NaN));
            Assert.Throws<ArgumentNullException>(() => Plan(null, 8.0, tempo));
            Assert.Throws<ArgumentNullException>(() => Plan(tempo, 8.0, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(tempo, 8.0, tempo, fromLength: 0.0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(tempo, 8.0, tempo, bars: -1));
        }

        private static MusicMixPlan Plan(TempoMap from, double seam, TempoMap to, double fromRate = 1.0, int bars = 4, bool fromLoops = true, double fromLength = 32.0)
        {
            MusicMixPlan.TryCreate(from, fromLength, fromLoops, fromRate, seam, to, 32.0, true, bars, _shift, out var plan);
            return plan;
        }
    }
}
