using NUnit.Framework;
using UnityEngine.Rendering.Universal;

namespace Project.Rendering.Tests
{
    public sealed class LowTierTests
    {
        private const string LowPipelineAsset = "Mobile_RPAsset";

        private static UniversalRenderPipelineAsset Low()
        {
            return RenderingAssets.LoadPipelineAsset(LowPipelineAsset);
        }

        // カメラ側の SMAA / TAA はゲームがカメラを作る所で決めるので、キットはアンチエイリアスを RP アセットの MSAA で入れる。
        [Test]
        public void LowUsesTwoTimesMsaa()
        {
            Assert.That(Low().msaaSampleCount, Is.EqualTo(2));
        }

        // STP は負荷が重いので、描画倍率を下げる Low の拡大は FSR にする。
        [Test]
        public void LowUpscalesWithFsr()
        {
            Assert.That(Low().upscalingFilter, Is.EqualTo(UpscalingFilterSelection.FSR));
        }

        [Test]
        public void LowRendersAtEightyPercentScale()
        {
            Assert.That(Low().renderScale, Is.EqualTo(0.8f).Within(0.0001f));
        }

        // 深度と不透明のコピーはモバイルの GPU にタイルの外への書き出しと読み直しを強い、キットの既定のシーンはどちらも読まないので、Low では切って帯域を空ける。
        [Test]
        public void LowLeavesTheCameraDepthTextureOff()
        {
            Assert.That(Low().supportsCameraDepthTexture, Is.False);
        }

        [Test]
        public void LowLeavesTheCameraOpaqueTextureOff()
        {
            Assert.That(Low().supportsCameraOpaqueTexture, Is.False);
        }

        [Test]
        public void LowRendersWithoutAnHdrColourBuffer()
        {
            Assert.That(Low().supportsHDR, Is.False);
        }

        [Test]
        public void LowKeepsColorGradingInLdr()
        {
            Assert.That(Low().colorGradingMode, Is.EqualTo(ColorGradingMode.LowDynamicRange));
        }

        [Test]
        public void LowKeepsOneMainLightShadowCascadeOutToFiftyMetres()
        {
            var low = Low();

            Assert.That(low.supportsMainLightShadows, Is.True);
            Assert.That(low.shadowDistance, Is.EqualTo(50f).Within(0.0001f));
            Assert.That(low.shadowCascadeCount, Is.EqualTo(1));
            Assert.That(low.mainLightShadowmapResolution, Is.EqualTo(1024));
        }
    }
}
