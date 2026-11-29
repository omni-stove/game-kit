using NUnit.Framework;
using UnityEngine.Rendering.Universal;

namespace Project.Rendering.Tests
{
    public sealed class HighTierTests
    {
        private const string HighTierAsset = "PC_RPAsset";
        private const float SplitTolerance = 0.001f;

        private UniversalRenderPipelineAsset asset;

        [SetUp]
        public void LoadAsset()
        {
            asset = RenderingAssets.LoadPipelineAsset(HighTierAsset);
        }

        [Test]
        public void MsaaIsFourSamples()
        {
            Assert.That(asset.msaaSampleCount, Is.EqualTo(4));
        }

        [Test]
        public void ShadowsReachOneHundredMeters()
        {
            Assert.That(asset.shadowDistance, Is.EqualTo(100f));
        }

        [Test]
        public void ShadowsUseFourCascades()
        {
            Assert.That(asset.shadowCascadeCount, Is.EqualTo(4));
        }

        [Test]
        public void TheFourCascadeSplitsAreSet()
        {
            var split = asset.cascade4Split;

            Assert.That(split.x, Is.EqualTo(0.067f).Within(SplitTolerance));
            Assert.That(split.y, Is.EqualTo(0.2f).Within(SplitTolerance));
            Assert.That(split.z, Is.EqualTo(0.467f).Within(SplitTolerance));
        }

        [Test]
        public void ColorGradingIsHighDynamicRange()
        {
            Assert.That(asset.colorGradingMode, Is.EqualTo(ColorGradingMode.HighDynamicRange));
        }

        [Test]
        public void TheDepthTextureStaysOn()
        {
            Assert.That(asset.supportsCameraDepthTexture, Is.True);
        }

        [Test]
        public void TheOpaqueTextureStaysOn()
        {
            Assert.That(asset.supportsCameraOpaqueTexture, Is.True);
        }
    }
}
