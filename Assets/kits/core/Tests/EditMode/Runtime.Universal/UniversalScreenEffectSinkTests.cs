using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GameKit.Runtime.Universal.Tests
{
    public sealed class UniversalScreenEffectSinkTests
    {
        private static readonly ScreenEffectWeights _full = new ScreenEffectWeights(1f, 1f, 1f, 1f, 1f, 1f, 1f);
        private static readonly ScreenEffectWeights _half = new ScreenEffectWeights(0.5f, 0.5f, 0.5f, 0.5f, 0.5f, 0.5f, 0.5f);

        private VolumeProfile _template;
        private UniversalScreenEffectSink _sink;

        [SetUp]
        public void SetUp()
        {
            _template = ScriptableObject.CreateInstance<VolumeProfile>();

            var motionBlur = _template.Add<MotionBlur>();
            motionBlur.intensity.Override(0.7f);
            var radialBlur = _template.Add<RadialBlurVolume>();
            radialBlur.intensity.Override(0.9f);
            var chromaticAberration = _template.Add<ChromaticAberration>();
            chromaticAberration.intensity.Override(0.8f);
            var vignette = _template.Add<Vignette>();
            vignette.intensity.Override(0.3f);
            var lensDistortion = _template.Add<LensDistortion>();
            lensDistortion.intensity.Override(-0.5f);
            var colorAdjustments = _template.Add<ColorAdjustments>();
            colorAdjustments.postExposure.Override(2f);
            colorAdjustments.colorFilter.Override(Color.red);
            var depthOfField = _template.Add<DepthOfField>();
            depthOfField.gaussianStart.Override(3f);
            depthOfField.gaussianEnd.Override(25f);
        }

        [TearDown]
        public void TearDown()
        {
            _sink?.Dispose();
            foreach (var component in _template.components)
            {
                Object.DestroyImmediate(component);
            }

            Object.DestroyImmediate(_template);
        }

        [Test]
        public void FullStrengthPutsTheMaximaOfTheProfile()
        {
            _sink = new UniversalScreenEffectSink(() => _template);

            _sink.Apply(_full);

            var profile = _sink.Profile;
            Assert.That(Get<MotionBlur>(profile).intensity.value, Is.EqualTo(0.7f).Within(1e-6f));
            Assert.That(Get<RadialBlurVolume>(profile).intensity.value, Is.EqualTo(0.9f).Within(1e-6f));
            Assert.That(Get<ChromaticAberration>(profile).intensity.value, Is.EqualTo(0.8f).Within(1e-6f));
            Assert.That(Get<Vignette>(profile).intensity.value, Is.EqualTo(0.3f).Within(1e-6f));
            Assert.That(Get<LensDistortion>(profile).intensity.value, Is.EqualTo(-0.5f).Within(1e-6f));
            Assert.That(Get<ColorAdjustments>(profile).postExposure.value, Is.EqualTo(2f).Within(1e-6f));
            Assert.That(Get<ColorAdjustments>(profile).colorFilter.value, Is.EqualTo(Color.red));
            Assert.That(Get<DepthOfField>(profile).mode.value, Is.EqualTo(DepthOfFieldMode.Gaussian));
            Assert.That(Get<DepthOfField>(profile).gaussianStart.value, Is.EqualTo(3f).Within(1e-6f));
            Assert.That(Get<DepthOfField>(profile).gaussianEnd.value, Is.EqualTo(25f).Within(1e-6f));
            foreach (var component in profile.components)
            {
                Assert.That(component.active, Is.True, component.GetType().Name);
            }
        }

        [Test]
        public void HalfStrengthPutsHalfTheMaximaAndMovesTheFocusHalfway()
        {
            _sink = new UniversalScreenEffectSink(() => _template);

            _sink.Apply(_half);

            var profile = _sink.Profile;
            Assert.That(Get<ChromaticAberration>(profile).intensity.value, Is.EqualTo(0.4f).Within(1e-6f));
            Assert.That(Get<LensDistortion>(profile).intensity.value, Is.EqualTo(-0.25f).Within(1e-6f));
            Assert.That(Get<ColorAdjustments>(profile).postExposure.value, Is.EqualTo(1f).Within(1e-6f));
            Assert.That(Get<ColorAdjustments>(profile).colorFilter.value, Is.EqualTo(new Color(1f, 0.5f, 0.5f, 1f)));

            // 25 から 3 へ半分寄せる。
            Assert.That(Get<DepthOfField>(profile).gaussianStart.value, Is.EqualTo(14f).Within(1e-5f));
        }

        [Test]
        public void TheVolumeIsGlobalAndOnTopOfTheGame()
        {
            _sink = new UniversalScreenEffectSink(() => _template);

            _sink.Apply(_full);

            Assert.That(_sink.Volume, Is.Not.Null);
            Assert.That(_sink.Volume.isGlobal, Is.True);
            Assert.That(_sink.Volume.priority, Is.EqualTo(UniversalScreenEffectSink.VolumePriority));
            Assert.That(_sink.Volume.weight, Is.EqualTo(1f));
            Assert.That(_sink.Volume.sharedProfile, Is.SameAs(_sink.Profile));
        }

        [Test]
        public void AllZeroTurnsTheVolumeWeightToZero()
        {
            _sink = new UniversalScreenEffectSink(() => _template);
            _sink.Apply(_full);

            _sink.Apply(ScreenEffectWeights.Zero);

            Assert.That(_sink.Volume.weight, Is.EqualTo(0f));
        }

        [Test]
        public void AllZeroBeforeAnyEffectMakesNoVolume()
        {
            _sink = new UniversalScreenEffectSink(() => _template);

            _sink.Apply(ScreenEffectWeights.Zero);

            Assert.That(_sink.Volume, Is.Null);
            Assert.That(_sink.Profile, Is.Null);
        }

        [Test]
        public void AnEffectAtZeroLeavesTheGamesVolumesAlone()
        {
            _sink = new UniversalScreenEffectSink(() => _template);

            _sink.Apply(new ScreenEffectWeights(0f, 0f, 0.5f, 0f, 0f, 0f, 0f));

            var profile = _sink.Profile;
            Assert.That(Get<ChromaticAberration>(profile).active, Is.True);
            Assert.That(Get<MotionBlur>(profile).active, Is.False);
            Assert.That(Get<RadialBlurVolume>(profile).active, Is.False);
            Assert.That(Get<Vignette>(profile).active, Is.False);
            Assert.That(Get<LensDistortion>(profile).active, Is.False);
            Assert.That(Get<ColorAdjustments>(profile).active, Is.False);
            Assert.That(Get<DepthOfField>(profile).active, Is.False);
        }

        [Test]
        public void TheProfileIsACopyAndTheTemplateIsLeftAsItIs()
        {
            _sink = new UniversalScreenEffectSink(() => _template);

            _sink.Apply(_half);

            Assert.That(_sink.Profile, Is.Not.SameAs(_template));
            Assert.That(Get<ChromaticAberration>(_sink.Profile), Is.Not.SameAs(Get<ChromaticAberration>(_template)));
            Assert.That(Get<ChromaticAberration>(_template).intensity.value, Is.EqualTo(0.8f));
            Assert.That(Get<DepthOfField>(_template).gaussianStart.value, Is.EqualTo(3f));
        }

        [Test]
        public void WithoutAProfileItIsBuiltInCode()
        {
            _sink = new UniversalScreenEffectSink(() => null);

            _sink.Apply(_full);

            var profile = _sink.Profile;
            Assert.That(profile, Is.Not.Null);
            Assert.That(Get<MotionBlur>(profile).intensity.value, Is.EqualTo(UniversalScreenEffectSink.DefaultMotionBlurMax));
            Assert.That(Get<RadialBlurVolume>(profile).intensity.value, Is.EqualTo(UniversalScreenEffectSink.DefaultRadialBlurMax));
            Assert.That(Get<ChromaticAberration>(profile).intensity.value, Is.EqualTo(UniversalScreenEffectSink.DefaultChromaticAberrationMax));
            Assert.That(Get<Vignette>(profile).intensity.value, Is.EqualTo(UniversalScreenEffectSink.DefaultVignetteMax));
            Assert.That(Get<LensDistortion>(profile).intensity.value, Is.EqualTo(UniversalScreenEffectSink.DefaultLensDistortionMax));
            Assert.That(Get<ColorAdjustments>(profile).postExposure.value, Is.EqualTo(UniversalScreenEffectSink.DefaultFlashExposureMax));
            Assert.That(Get<ColorAdjustments>(profile).colorFilter.value, Is.EqualTo(UniversalScreenEffectSink.DefaultFlashColor));
            Assert.That(Get<DepthOfField>(profile).gaussianStart.value, Is.EqualTo(UniversalScreenEffectSink.DefaultFocusStart));
            Assert.That(Get<DepthOfField>(profile).gaussianEnd.value, Is.EqualTo(UniversalScreenEffectSink.DefaultFocusEnd));
            Assert.That(Get<ChromaticAberration>(profile).intensity.overrideState, Is.True);
            Assert.That(_sink.Volume.weight, Is.EqualTo(1f));
        }

        [Test]
        public void AProfileWithSomeEffectsGetsTheRestFromCode()
        {
            var partial = ScriptableObject.CreateInstance<VolumeProfile>();
            var vignette = partial.Add<Vignette>();
            vignette.intensity.Override(0.6f);
            try
            {
                _sink = new UniversalScreenEffectSink(() => partial);

                _sink.Apply(_full);

                Assert.That(Get<Vignette>(_sink.Profile).intensity.value, Is.EqualTo(0.6f).Within(1e-6f));
                Assert.That(Get<ChromaticAberration>(_sink.Profile).intensity.value, Is.EqualTo(UniversalScreenEffectSink.DefaultChromaticAberrationMax));
            }
            finally
            {
                Object.DestroyImmediate(vignette);
                Object.DestroyImmediate(partial);
            }
        }

        [Test]
        public void DisposeDestroysWhatItMade()
        {
            _sink = new UniversalScreenEffectSink(() => _template);
            _sink.Apply(_full);
            var host = _sink.Volume.gameObject;
            var profile = _sink.Profile;
            var component = Get<ChromaticAberration>(profile);

            _sink.Dispose();

            Assert.That(host == null, Is.True);
            Assert.That(profile == null, Is.True);
            Assert.That(component == null, Is.True);
            Assert.That(_sink.Volume, Is.Null);
            Assert.That(Get<ChromaticAberration>(_template) == null, Is.False);
        }

        [Test]
        public void ItMakesTheVolumeAgainAfterDispose()
        {
            _sink = new UniversalScreenEffectSink(() => _template);
            _sink.Apply(_full);
            _sink.Dispose();

            _sink.Apply(_half);

            Assert.That(_sink.Volume, Is.Not.Null);
            Assert.That(_sink.Volume.weight, Is.EqualTo(1f));
        }

        [Test]
        public void TheProfileIsReadFromGameKitScreenEffectsInResources()
        {
            Assert.That(UniversalScreenEffectSink.ProfileResourcePath, Is.EqualTo("GameKit/ScreenEffects"));
        }

        private static T Get<T>(VolumeProfile profile)
            where T : VolumeComponent
        {
            Assert.That(profile.TryGet(out T component), Is.True, typeof(T).Name);
            return component;
        }
    }
}
