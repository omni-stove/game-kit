using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class ScreenEffectModelTests
    {
        private const float _tolerance = 1e-5f;

        [Test]
        public void APulseAddsItsStrengthsAtOnce()
        {
            var model = new ScreenEffectModel(ScreenEffectSpec.Default);

            Assert.That(model.Pulse(ScreenEffectSpec.HitId), Is.True);
            var weights = model.Tick(0f, 1f, 1f);

            Assert.That(weights.ChromaticAberration, Is.EqualTo(0.6f));
            Assert.That(weights.Vignette, Is.EqualTo(0.4f));
            Assert.That(weights.MotionBlur, Is.EqualTo(0f));
            Assert.That(weights.RadialBlur, Is.EqualTo(0f));
            Assert.That(weights.LensDistortion, Is.EqualTo(0f));
            Assert.That(weights.Flash, Is.EqualTo(0f));
            Assert.That(weights.DepthOfField, Is.EqualTo(0f));
        }

        [Test]
        public void APulseFadesByItsDecayPerSecond()
        {
            var model = new ScreenEffectModel(ScreenEffectSpec.Default);
            model.Pulse(ScreenEffectSpec.HitId);

            // 色ずれは 1 秒に 2.5、周辺減光は 1 秒に 1.5 下がる。
            var weights = model.Tick(0.1f, 1f, 1f);

            Assert.That(weights.ChromaticAberration, Is.EqualTo(0.35f).Within(_tolerance));
            Assert.That(weights.Vignette, Is.EqualTo(0.25f).Within(_tolerance));

            var faded = model.Tick(1f, 1f, 1f);

            Assert.That(faded.IsZero, Is.True);
            Assert.That(model.PulseOf(ScreenEffectKind.ChromaticAberration), Is.EqualTo(0f));
        }

        [Test]
        public void EachKindFadesByItsOwnDecay()
        {
            var spec = new ScreenEffectSpec(
                new[] { new ScreenEffectPulse("all", 1f, 1f, 1f, 1f, 1f, 1f, 1f) },
                1f, 2f, 3f, 4f, 5f, 6f, 7f);
            var model = new ScreenEffectModel(spec);
            model.Pulse("all");

            var weights = model.Tick(0.1f, 1f, 1f);

            Assert.That(weights.MotionBlur, Is.EqualTo(0.9f).Within(_tolerance));
            Assert.That(weights.RadialBlur, Is.EqualTo(0.8f).Within(_tolerance));
            Assert.That(weights.ChromaticAberration, Is.EqualTo(0.7f).Within(_tolerance));
            Assert.That(weights.Vignette, Is.EqualTo(0.6f).Within(_tolerance));
            Assert.That(weights.LensDistortion, Is.EqualTo(0.5f).Within(_tolerance));
            Assert.That(weights.Flash, Is.EqualTo(0.4f).Within(_tolerance));
            Assert.That(weights.DepthOfField, Is.EqualTo(0.3f).Within(_tolerance));
        }

        [Test]
        public void TheWeightIsTheLargerOfPulseAndLevel()
        {
            var model = new ScreenEffectModel(ScreenEffectSpec.Default);
            model.SetLevel(ScreenEffectKind.Vignette, 0.5f);
            model.Pulse(ScreenEffectSpec.HitId);

            Assert.That(model.Tick(0f, 1f, 1f).Vignette, Is.EqualTo(0.5f));

            model.SetLevel(ScreenEffectKind.Vignette, 0.2f);

            Assert.That(model.Tick(0f, 1f, 1f).Vignette, Is.EqualTo(0.4f));

            // pulse が消えても level は残る。
            Assert.That(model.Tick(1f, 1f, 1f).Vignette, Is.EqualTo(0.2f));
            Assert.That(model.Tick(10f, 1f, 1f).Vignette, Is.EqualTo(0.2f));
            Assert.That(model.LevelOf(ScreenEffectKind.Vignette), Is.EqualTo(0.2f));

            model.SetLevel(ScreenEffectKind.Vignette, 0f);

            Assert.That(model.Tick(0f, 1f, 1f).Vignette, Is.EqualTo(0f));
        }

        [Test]
        public void StackedPulsesStopAtOne()
        {
            var model = new ScreenEffectModel(ScreenEffectSpec.Default);
            model.Pulse(ScreenEffectSpec.HitId);
            model.Pulse(ScreenEffectSpec.HitId);

            Assert.That(model.PulseOf(ScreenEffectKind.ChromaticAberration), Is.EqualTo(1f));

            var weights = model.Tick(0f, 1f, 1f);

            Assert.That(weights.ChromaticAberration, Is.EqualTo(1f));
            Assert.That(weights.Vignette, Is.EqualTo(0.8f).Within(_tolerance));

            // 1 を超えた分は持たないので、1 から下がり始める。
            Assert.That(model.Tick(0.1f, 1f, 1f).ChromaticAberration, Is.EqualTo(0.75f).Within(_tolerance));
        }

        [Test]
        public void MotionScaleZeroTurnsOffOnlyTheThreeBlurs()
        {
            var model = new ScreenEffectModel(ScreenEffectSpec.Default);
            model.Pulse(ScreenEffectSpec.ExplosionId);
            model.SetLevel(ScreenEffectKind.MotionBlur, 0.7f);
            model.SetLevel(ScreenEffectKind.Vignette, 0.6f);
            model.SetLevel(ScreenEffectKind.DepthOfField, 0.3f);

            var weights = model.Tick(0f, 0f, 1f);

            Assert.That(weights.MotionBlur, Is.EqualTo(0f));
            Assert.That(weights.RadialBlur, Is.EqualTo(0f));
            Assert.That(weights.LensDistortion, Is.EqualTo(0f));
            Assert.That(weights.ChromaticAberration, Is.EqualTo(0.5f));
            Assert.That(weights.Vignette, Is.EqualTo(0.6f));
            Assert.That(weights.Flash, Is.EqualTo(0.8f));
            Assert.That(weights.DepthOfField, Is.EqualTo(0.3f));
        }

        [Test]
        public void MotionScaleAndFlashScaleMultiplyTheirKinds()
        {
            var model = new ScreenEffectModel(ScreenEffectSpec.Default);
            model.Pulse(ScreenEffectSpec.ExplosionId);
            model.SetLevel(ScreenEffectKind.MotionBlur, 0.8f);

            var weights = model.Tick(0f, 0.5f, 0.5f);

            Assert.That(weights.MotionBlur, Is.EqualTo(0.4f));
            Assert.That(weights.RadialBlur, Is.EqualTo(0.25f));
            Assert.That(weights.LensDistortion, Is.EqualTo(0.2f));
            Assert.That(weights.Flash, Is.EqualTo(0.4f));
            Assert.That(weights.ChromaticAberration, Is.EqualTo(0.5f));

            Assert.That(model.Tick(0f, 1f, 0f).Flash, Is.EqualTo(0f));
        }

        [Test]
        public void OnlyTheBlursFollowTheMotionScale()
        {
            Assert.That(ScreenEffectModel.FollowsMotionScale(ScreenEffectKind.MotionBlur), Is.True);
            Assert.That(ScreenEffectModel.FollowsMotionScale(ScreenEffectKind.RadialBlur), Is.True);
            Assert.That(ScreenEffectModel.FollowsMotionScale(ScreenEffectKind.LensDistortion), Is.True);
            Assert.That(ScreenEffectModel.FollowsMotionScale(ScreenEffectKind.ChromaticAberration), Is.False);
            Assert.That(ScreenEffectModel.FollowsMotionScale(ScreenEffectKind.Vignette), Is.False);
            Assert.That(ScreenEffectModel.FollowsMotionScale(ScreenEffectKind.Flash), Is.False);
            Assert.That(ScreenEffectModel.FollowsMotionScale(ScreenEffectKind.DepthOfField), Is.False);
        }

        [Test]
        public void AnUnknownPulseIdIsIgnored()
        {
            var model = new ScreenEffectModel(ScreenEffectSpec.Default);

            Assert.That(model.Pulse("missing"), Is.False);
            Assert.That(model.Pulse(null), Is.False);
            Assert.That(model.Pulse(string.Empty), Is.False);
            Assert.That(model.Tick(0f, 1f, 1f), Is.EqualTo(ScreenEffectWeights.Zero));
        }

        [Test]
        public void PulsesComeFromTheSpecById()
        {
            var spec = new ScreenEffectSpec(new[] { new ScreenEffectPulse("dash", radialBlur: 0.9f) });
            var model = new ScreenEffectModel(spec);

            Assert.That(model.Pulse("dash"), Is.True);
            Assert.That(model.Pulse(ScreenEffectSpec.HitId), Is.False);
            Assert.That(model.Tick(0f, 1f, 1f).RadialBlur, Is.EqualTo(0.9f));
        }

        [Test]
        public void ResetClearsPulsesAndLevels()
        {
            var model = new ScreenEffectModel(ScreenEffectSpec.Default);
            model.Pulse(ScreenEffectSpec.ExplosionId);
            model.SetLevel(ScreenEffectKind.Vignette, 0.5f);

            model.Reset();

            Assert.That(model.Tick(0f, 1f, 1f).IsZero, Is.True);
            Assert.That(model.LevelOf(ScreenEffectKind.Vignette), Is.EqualTo(0f));
        }

        [Test]
        public void WeightsReadByKind()
        {
            var weights = new ScreenEffectWeights(0.1f, 0.2f, 0.3f, 0.4f, 0.5f, 0.6f, 0.7f);

            Assert.That(weights.Of(ScreenEffectKind.MotionBlur), Is.EqualTo(0.1f));
            Assert.That(weights.Of(ScreenEffectKind.RadialBlur), Is.EqualTo(0.2f));
            Assert.That(weights.Of(ScreenEffectKind.ChromaticAberration), Is.EqualTo(0.3f));
            Assert.That(weights.Of(ScreenEffectKind.Vignette), Is.EqualTo(0.4f));
            Assert.That(weights.Of(ScreenEffectKind.LensDistortion), Is.EqualTo(0.5f));
            Assert.That(weights.Of(ScreenEffectKind.Flash), Is.EqualTo(0.6f));
            Assert.That(weights.Of(ScreenEffectKind.DepthOfField), Is.EqualTo(0.7f));
            Assert.That(weights.IsZero, Is.False);
            Assert.That(weights, Is.EqualTo(new ScreenEffectWeights(0.1f, 0.2f, 0.3f, 0.4f, 0.5f, 0.6f, 0.7f)));
            Assert.That(weights == ScreenEffectWeights.Zero, Is.False);
            Assert.That(ScreenEffectWeights.Zero.IsZero, Is.True);
        }

        [Test]
        public void TheKindCountMatchesTheEnum()
        {
            // Unity の .NET には Enum.GetValues<TEnum>() が無いので、dotnet でだけ出る CA2263 を止める
#pragma warning disable CA2263
            Assert.That(Enum.GetValues(typeof(ScreenEffectKind)).Length, Is.EqualTo(ScreenEffectWeights.KindCount));
#pragma warning restore CA2263
        }

        [Test]
        public void BadArgumentsAreRefused()
        {
            var model = new ScreenEffectModel(ScreenEffectSpec.Default);

            Assert.Throws<ArgumentNullException>(() => new ScreenEffectModel(null));
            Assert.Throws<ArgumentOutOfRangeException>(() => model.Tick(-0.1f, 1f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => model.Tick(float.NaN, 1f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => model.Tick(float.PositiveInfinity, 1f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => model.Tick(0f, 1.5f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => model.Tick(0f, -0.1f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => model.Tick(0f, 1f, 1.5f));
            Assert.Throws<ArgumentOutOfRangeException>(() => model.Tick(0f, 1f, float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => model.SetLevel(ScreenEffectKind.Vignette, -0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => model.SetLevel(ScreenEffectKind.Vignette, 1.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => model.SetLevel((ScreenEffectKind)99, 0.5f));
            Assert.Throws<ArgumentOutOfRangeException>(() => model.LevelOf((ScreenEffectKind)(-1)));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ScreenEffectWeights(1.1f, 0f, 0f, 0f, 0f, 0f, 0f));
        }
    }
}
