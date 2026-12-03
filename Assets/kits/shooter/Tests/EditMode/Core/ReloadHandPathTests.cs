using System;
using NUnit.Framework;

namespace Shooter.Core.Tests
{
    // Unity の EditMode テストと dotnet/Shooter.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class ReloadHandPathTests
    {
        private const float _frame = 1f / 60f;
        private const float _tolerance = 1e-3f;

        // 60 fps で、寄せの間に 1 フレームで動ける重みの和の上限。瞬間移動すれば 2 になる。
        private const float _maxFrameStep = 0.5f;

        private static void AssertAt(ReloadHandWeights weights, ReloadHandPoint point)
        {
            Assert.That(weights.Of(point), Is.EqualTo(1f).Within(_tolerance), point.ToString());
        }

        private static float DriveReload(ReloadHandPath path, float fromProgress, float toProgress, float seconds, ReloadStyle style, int rounds = 1)
        {
            var maxStep = 0f;
            var frames = (int)Math.Ceiling(seconds / _frame);
            for (var i = 1; i <= frames; i++)
            {
                var before = path.Weights;
                path.Tick(_frame, true, fromProgress + ((toProgress - fromProgress) * i / frames), style, rounds);
                maxStep = Math.Max(maxStep, ReloadHandWeights.Distance(before, path.Weights));
            }

            return maxStep;
        }

        private static float DriveIdle(ReloadHandPath path, float seconds)
        {
            var maxStep = 0f;
            var frames = (int)Math.Ceiling(seconds / _frame);
            for (var i = 0; i < frames; i++)
            {
                var before = path.Weights;
                path.Tick(_frame, false, 0f, ReloadStyle.Whole);
                maxStep = Math.Max(maxStep, ReloadHandWeights.Distance(before, path.Weights));
            }

            return maxStep;
        }

        [Test]
        public void TheDefaultsSplitTheWholeReloadInOrder()
        {
            var spec = ReloadHandSpec.Default;

            Assert.That(spec.MagazineAt, Is.EqualTo(0.2f));
            Assert.That(spec.HipAt, Is.EqualTo(0.45f));
            Assert.That(spec.MagazineReturnAt, Is.EqualTo(0.75f));
            Assert.That(spec.RoundHipAt, Is.EqualTo(0.35f));
            Assert.That(spec.RoundMagazineAt, Is.EqualTo(0.75f));
            Assert.That(spec.ReturnSeconds, Is.EqualTo(0.15f));
        }

        [TestCase(0f, ReloadHandPoint.Support)]
        [TestCase(0.2f, ReloadHandPoint.Magazine)]
        [TestCase(0.45f, ReloadHandPoint.Hip)]
        [TestCase(0.75f, ReloadHandPoint.Magazine)]
        [TestCase(1f, ReloadHandPoint.Support)]
        public void AWholeReloadPassesTheMagazineAndTheHipBetweenSupports(float progress, ReloadHandPoint expected)
        {
            AssertAt(ReloadHandPath.Evaluate(progress, ReloadStyle.Whole).Weights, expected);
        }

        [TestCase(0.1f, ReloadHandPoint.Support, ReloadHandPoint.Magazine, 0.5f)]
        [TestCase(0.325f, ReloadHandPoint.Magazine, ReloadHandPoint.Hip, 0.5f)]
        [TestCase(0.6f, ReloadHandPoint.Hip, ReloadHandPoint.Magazine, 0.5f)]
        [TestCase(0.875f, ReloadHandPoint.Magazine, ReloadHandPoint.Support, 0.5f)]
        [TestCase(0.05f, ReloadHandPoint.Support, ReloadHandPoint.Magazine, 0.15625f)]
        public void EachWholeLegReportsItsEndsAndASmoothedBlend(float progress, ReloadHandPoint from, ReloadHandPoint to, float blend)
        {
            var segment = ReloadHandPath.Evaluate(progress, ReloadStyle.Whole);

            Assert.That(segment.From, Is.EqualTo(from));
            Assert.That(segment.To, Is.EqualTo(to));
            Assert.That(segment.Blend, Is.EqualTo(blend).Within(1e-4f));
            Assert.That(segment.Weights.Of(from), Is.EqualTo(1f - blend).Within(1e-4f));
            Assert.That(segment.Weights.Of(to), Is.EqualTo(blend).Within(1e-4f));
        }

        [Test]
        public void ProgressOutsideZeroToOneStaysOnTheSupport()
        {
            AssertAt(ReloadHandPath.Evaluate(-0.5f, ReloadStyle.Whole).Weights, ReloadHandPoint.Support);
            AssertAt(ReloadHandPath.Evaluate(1.5f, ReloadStyle.Whole).Weights, ReloadHandPoint.Support);
        }

        [TestCase(ReloadStyle.Whole, 1)]
        [TestCase(ReloadStyle.PerRound, 1)]
        [TestCase(ReloadStyle.PerRound, 3)]
        [TestCase(ReloadStyle.PerRound, 8)]
        public void TheHandMovesWithoutJumpsAcrossTheWholeReload(ReloadStyle style, int rounds)
        {
            var previous = ReloadHandPath.Evaluate(0f, style, rounds).Weights;
            for (var i = 1; i <= 1000; i++)
            {
                var weights = ReloadHandPath.Evaluate(i / 1000f, style, rounds).Weights;
                Assert.That(ReloadHandWeights.Distance(previous, weights), Is.LessThan(0.1f), $"progress {i / 1000f}");
                Assert.That(weights.SupportWeight + weights.MagazineWeight + weights.HipWeight, Is.EqualTo(1f).Within(1e-4f));
                previous = weights;
            }
        }

        [Test]
        public void APerRoundReloadGoesToTheHipAndBackToTheMagazineForEachRound()
        {
            const int rounds = 3;
            var spec = ReloadHandSpec.Default;

            AssertAt(ReloadHandPath.Evaluate(0f, ReloadStyle.PerRound, rounds).Weights, ReloadHandPoint.Support);
            for (var round = 0; round < rounds; round++)
            {
                AssertAt(ReloadHandPath.Evaluate((round + spec.RoundHipAt) / rounds, ReloadStyle.PerRound, rounds).Weights, ReloadHandPoint.Hip);
                AssertAt(ReloadHandPath.Evaluate((round + spec.RoundMagazineAt) / rounds, ReloadStyle.PerRound, rounds).Weights, ReloadHandPoint.Magazine);
            }

            AssertAt(ReloadHandPath.Evaluate(1f / rounds, ReloadStyle.PerRound, rounds).Weights, ReloadHandPoint.Magazine);
            AssertAt(ReloadHandPath.Evaluate(2f / rounds, ReloadStyle.PerRound, rounds).Weights, ReloadHandPoint.Magazine);
            AssertAt(ReloadHandPath.Evaluate(1f, ReloadStyle.PerRound, rounds).Weights, ReloadHandPoint.Support);
        }

        [Test]
        public void APerRoundReloadOnlyLeavesTheMagazineForTheSupportAfterTheLastRound()
        {
            var middle = ReloadHandPath.Evaluate(0.9f / 3f, ReloadStyle.PerRound, 3);
            var last = ReloadHandPath.Evaluate(2.9f / 3f, ReloadStyle.PerRound, 3);

            Assert.That(middle.From, Is.EqualTo(ReloadHandPoint.Magazine));
            Assert.That(middle.To, Is.EqualTo(ReloadHandPoint.Magazine));
            Assert.That(last.From, Is.EqualTo(ReloadHandPoint.Magazine));
            Assert.That(last.To, Is.EqualTo(ReloadHandPoint.Support));
        }

        [Test]
        public void ItRestsOnTheSupportBeforeAnyReload()
        {
            var path = new ReloadHandPath();

            DriveIdle(path, 1f);

            AssertAt(path.Weights, ReloadHandPoint.Support);
            Assert.That(path.IsReturning, Is.False);
        }

        [Test]
        public void StartingAReloadFromRestFollowsTheProgressWithoutDelay()
        {
            var path = new ReloadHandPath();

            path.Tick(_frame, true, 0f, ReloadStyle.Whole);
            Assert.That(path.IsReturning, Is.False);

            DriveReload(path, 0f, 0.45f, 0.9f, ReloadStyle.Whole);

            AssertAt(path.Weights, ReloadHandPoint.Hip);
        }

        [Test]
        public void InterruptingAReloadReturnsToTheSupportOverTheReturnTime()
        {
            var path = new ReloadHandPath();
            DriveReload(path, 0f, 0.45f, 0.9f, ReloadStyle.Whole);

            path.Tick(_frame, false, 0f, ReloadStyle.Whole);

            // 1 フレーム (1/60 秒) は 0.15 秒の 1/9。smoothstep(1/9) = 0.0343 だけ支える位置へ寄る。
            Assert.That(path.IsReturning, Is.True);
            Assert.That(path.Weights.HipWeight, Is.EqualTo(1f - 0.0343f).Within(1e-3f));
            Assert.That(path.Weights.SupportWeight, Is.EqualTo(0.0343f).Within(1e-3f));

            var maxStep = DriveIdle(path, ReloadHandSpec.DefaultReturnSeconds);

            Assert.That(maxStep, Is.LessThan(_maxFrameStep));
            Assert.That(path.IsReturning, Is.False);
            AssertAt(path.Weights, ReloadHandPoint.Support);
        }

        [Test]
        public void RestartingAReloadMidwayDoesNotJumpTheHandBackToTheSupport()
        {
            var path = new ReloadHandPath();
            DriveReload(path, 0f, 0.45f, 0.9f, ReloadStyle.Whole);

            var before = path.Weights;
            path.Tick(_frame, true, 0f, ReloadStyle.Whole);

            Assert.That(path.IsReturning, Is.True);
            Assert.That(ReloadHandWeights.Distance(before, path.Weights), Is.LessThan(_maxFrameStep));

            var maxStep = DriveReload(path, 0f, 0.2f, 0.4f, ReloadStyle.Whole);

            Assert.That(maxStep, Is.LessThan(_maxFrameStep));
            Assert.That(path.IsReturning, Is.False);
            AssertAt(path.Weights, ReloadHandPoint.Magazine);
        }

        [Test]
        public void InterruptingAgainWhileReturningStartsFromWhereTheHandIs()
        {
            var path = new ReloadHandPath();
            DriveReload(path, 0f, 0.45f, 0.9f, ReloadStyle.Whole);
            path.Tick(_frame, false, 0f, ReloadStyle.Whole);
            path.Tick(_frame, false, 0f, ReloadStyle.Whole);

            var before = path.Weights;
            path.Tick(_frame, true, 0.5f, ReloadStyle.Whole);

            Assert.That(ReloadHandWeights.Distance(before, path.Weights), Is.LessThan(_maxFrameStep));
        }

        [Test]
        public void FinishingAReloadSettlesOnTheSupportWithoutAReturn()
        {
            var path = new ReloadHandPath();
            DriveReload(path, 0f, 1f, 2f, ReloadStyle.Whole);

            path.Tick(_frame, false, 0f, ReloadStyle.Whole);

            Assert.That(path.IsReturning, Is.False);
            AssertAt(path.Weights, ReloadHandPoint.Support);
        }

        [Test]
        public void PickingUpAmmoMidPerRoundReloadDoesNotJumpTheHand()
        {
            var path = new ReloadHandPath();
            DriveReload(path, 0f, 0.6f, 1.2f, ReloadStyle.PerRound, 2);

            var before = path.Weights;
            path.Tick(_frame, true, 0.4f, ReloadStyle.PerRound, 3);

            Assert.That(ReloadHandWeights.Distance(before, path.Weights), Is.LessThan(_maxFrameStep));
        }

        [Test]
        public void AZeroReturnTimePlacesTheHandAtOnce()
        {
            var path = new ReloadHandPath(new ReloadHandSpec(returnSeconds: 0f));
            DriveReload(path, 0f, 0.45f, 0.9f, ReloadStyle.Whole);

            path.Tick(_frame, false, 0f, ReloadStyle.Whole);

            Assert.That(path.IsReturning, Is.False);
            AssertAt(path.Weights, ReloadHandPoint.Support);
        }

        [Test]
        public void ResetPutsTheHandBackOnTheSupportAtOnce()
        {
            var path = new ReloadHandPath();
            DriveReload(path, 0f, 0.45f, 0.9f, ReloadStyle.Whole);
            path.Tick(_frame, false, 0f, ReloadStyle.Whole);

            path.Reset();

            Assert.That(path.IsReturning, Is.False);
            AssertAt(path.Weights, ReloadHandPoint.Support);
            Assert.That(path.Segment.From, Is.EqualTo(ReloadHandPoint.Support));
            Assert.That(path.Segment.To, Is.EqualTo(ReloadHandPoint.Support));
        }

        [Test]
        public void ATunedSpecMovesTheBoundaries()
        {
            var spec = new ReloadHandSpec(magazineAt: 0.1f, hipAt: 0.3f, magazineReturnAt: 0.9f);

            AssertAt(ReloadHandPath.Evaluate(0.1f, ReloadStyle.Whole, spec: spec).Weights, ReloadHandPoint.Magazine);
            AssertAt(ReloadHandPath.Evaluate(0.3f, ReloadStyle.Whole, spec: spec).Weights, ReloadHandPoint.Hip);
            AssertAt(ReloadHandPath.Evaluate(0.9f, ReloadStyle.Whole, spec: spec).Weights, ReloadHandPoint.Magazine);
        }

        [TestCase("magazineAt", 0f)]
        [TestCase("magazineAt", 1f)]
        [TestCase("magazineAt", float.NaN)]
        [TestCase("hipAt", 0.2f)]
        [TestCase("magazineReturnAt", 0.45f)]
        [TestCase("magazineReturnAt", 1f)]
        [TestCase("roundHipAt", 0f)]
        [TestCase("roundMagazineAt", 0.3f)]
        [TestCase("roundMagazineAt", 1f)]
        [TestCase("returnSeconds", -0.1f)]
        [TestCase("returnSeconds", float.PositiveInfinity)]
        [TestCase("returnSeconds", float.NaN)]
        public void BadSpecValuesAreRefusedByName(string param, float value)
        {
            var e = Assert.Throws<ArgumentOutOfRangeException>(() => Build(param, value));

            Assert.That(e.ParamName, Is.EqualTo(param));
        }

        [Test]
        public void BadEvaluateInputsAreRefusedByName()
        {
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => ReloadHandPath.Evaluate(float.NaN, ReloadStyle.Whole)).ParamName, Is.EqualTo("progress"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => ReloadHandPath.Evaluate(float.PositiveInfinity, ReloadStyle.Whole)).ParamName, Is.EqualTo("progress"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => ReloadHandPath.Evaluate(0.5f, ReloadStyle.PerRound, 0)).ParamName, Is.EqualTo("rounds"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => ReloadHandPath.Evaluate(0.5f, (ReloadStyle)9)).ParamName, Is.EqualTo("style"));
        }

        [Test]
        public void BadTickInputsAreRefused()
        {
            var path = new ReloadHandPath();

            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => path.Tick(-_frame, false, 0f, ReloadStyle.Whole)).ParamName, Is.EqualTo("deltaSeconds"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => path.Tick(float.NaN, false, 0f, ReloadStyle.Whole)).ParamName, Is.EqualTo("deltaSeconds"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => path.Tick(_frame, true, 0.5f, ReloadStyle.PerRound, 0)).ParamName, Is.EqualTo("rounds"));
            Assert.Throws<ArgumentNullException>(() => path.Spec = null);
        }

        private static ReloadHandSpec Build(string param, float value)
        {
            switch (param)
            {
                case "magazineAt": return new ReloadHandSpec(magazineAt: value);
                case "hipAt": return new ReloadHandSpec(hipAt: value);
                case "magazineReturnAt": return new ReloadHandSpec(magazineReturnAt: value);
                case "roundHipAt": return new ReloadHandSpec(roundHipAt: value);
                case "roundMagazineAt": return new ReloadHandSpec(roundMagazineAt: value);
                case "returnSeconds": return new ReloadHandSpec(returnSeconds: value);
                default: throw new ArgumentException(param, nameof(param));
            }
        }
    }
}
