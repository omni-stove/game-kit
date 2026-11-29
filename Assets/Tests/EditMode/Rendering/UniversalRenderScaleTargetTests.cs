using System;
using GameKit.Core;
using GameKit.Runtime.Universal;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Project.Rendering.Tests
{
    public sealed class UniversalRenderScaleTargetTests
    {
        private UniversalRenderPipelineAsset _first;
        private UniversalRenderPipelineAsset _second;
        private UniversalRenderPipelineAsset _current;
        private UniversalRenderScaleTarget _target;

        [SetUp]
        public void SetUp()
        {
            // Assets/Settings の段のアセットを書き換えると、テストが落ちたときに値が残るので、使い捨てのアセットで試す。
            _first = Asset(1f, UpscalingFilterSelection.Auto);
            _second = Asset(0.8f, UpscalingFilterSelection.FSR);
            _current = _first;
            _target = new UniversalRenderScaleTarget(() => _current);
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(_first);
            UnityEngine.Object.DestroyImmediate(_second);
        }

        [Test]
        public void ApplySetsTheScaleAndFilterOnTheCurrentAsset()
        {
            Assert.That(_target.Apply(0.67f, GraphicsUpscaler.Fsr), Is.True);

            Assert.That(_first.renderScale, Is.EqualTo(0.67f).Within(0.0001f));
            Assert.That(_first.upscalingFilter, Is.EqualTo(UpscalingFilterSelection.FSR));
        }

        [Test]
        public void RestorePutsBackTheAssetsOwnValues()
        {
            _target.Apply(0.5f, GraphicsUpscaler.Point);
            _target.Apply(0.75f, GraphicsUpscaler.Linear);

            _target.Restore();

            Assert.That(_first.renderScale, Is.EqualTo(1f));
            Assert.That(_first.upscalingFilter, Is.EqualTo(UpscalingFilterSelection.Auto), "the first value seen is the one put back");
        }

        [Test]
        public void MovingToAnotherTierPutsBackTheOneLeft()
        {
            _target.Apply(0.5f, GraphicsUpscaler.Linear);
            _current = _second;

            _target.Apply(0.6f, GraphicsUpscaler.Linear);

            Assert.That(_first.renderScale, Is.EqualTo(1f));
            Assert.That(_first.upscalingFilter, Is.EqualTo(UpscalingFilterSelection.Auto));
            Assert.That(_second.renderScale, Is.EqualTo(0.6f).Within(0.0001f));
            Assert.That(_second.upscalingFilter, Is.EqualTo(UpscalingFilterSelection.Linear));
        }

        [Test]
        public void TheTierUpscalerKeepsTheAssetsOwnFilter()
        {
            _current = _second;
            _target.Apply(0.5f, GraphicsUpscaler.Linear);

            _target.Apply(0.9f, GraphicsUpscaler.Tier);

            Assert.That(_second.renderScale, Is.EqualTo(0.9f).Within(0.0001f));
            Assert.That(_second.upscalingFilter, Is.EqualTo(UpscalingFilterSelection.FSR));
        }

        [Test]
        public void WithoutAUrpAssetNothingIsAppliedAndTheLastOneIsPutBack()
        {
            _target.Apply(0.5f, GraphicsUpscaler.Fsr);
            _current = null;

            Assert.That(_target.Apply(0.5f, GraphicsUpscaler.Fsr), Is.False);
            Assert.That(_first.renderScale, Is.EqualTo(1f));
        }

        [Test]
        public void ADestroyedAssetIsForgottenWithoutThrowing()
        {
            _target.Apply(0.5f, GraphicsUpscaler.Fsr);
            UnityEngine.Object.DestroyImmediate(_first);
            _current = _second;

            Assert.That(() => _target.Apply(0.7f, GraphicsUpscaler.Fsr), Throws.Nothing);
            Assert.That(() => _target.Restore(), Throws.Nothing);
            Assert.That(_second.renderScale, Is.EqualTo(0.8f).Within(0.0001f));
        }

        [TestCase(GraphicsUpscaler.Linear, UpscalingFilterSelection.Linear)]
        [TestCase(GraphicsUpscaler.Point, UpscalingFilterSelection.Point)]
        [TestCase(GraphicsUpscaler.Fsr, UpscalingFilterSelection.FSR)]
        public void EachUpscalerMapsToItsUrpFilter(GraphicsUpscaler upscaler, UpscalingFilterSelection filter)
        {
            Assert.That(UniversalRenderScaleTarget.FilterFor(upscaler), Is.EqualTo(filter));
        }

        [Test]
        public void TheTierUpscalerHasNoFilterOfItsOwn()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => UniversalRenderScaleTarget.FilterFor(GraphicsUpscaler.Tier));
        }

        private static UniversalRenderPipelineAsset Asset(float scale, UpscalingFilterSelection filter)
        {
            var asset = ScriptableObject.CreateInstance<UniversalRenderPipelineAsset>();
            asset.renderScale = scale;
            asset.upscalingFilter = filter;
            return asset;
        }
    }
}
