using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.Rendering.Universal;

namespace Project.Rendering.Tests
{
    public sealed class MediumUltraTierTests
    {
        private const string MediumAsset = "Medium_RPAsset";
        private const string MediumRenderer = "Medium_Renderer";
        private const string UltraAsset = "Ultra_RPAsset";
        private const string UltraRenderer = "Ultra_Renderer";

        // URP の ScreenSpaceAmbientOcclusion と設定の列挙は internal で型を参照できないので、型の完全名と列挙の数値で見る。
        private const string SsaoTypeName = "UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion";
        private const int SamplesHigh = 0;
        private const int SamplesLow = 2;
        private const int BlurQualityHigh = 0;

        // URP の SoftShadowQuality の Medium。Low=1 / Medium=2 / High=3。
        private const int SoftShadowQualityMedium = 2;

        private const float SplitTolerance = 0.0001f;

        [Test]
        public void MediumUsesTwoTimesMsaa()
        {
            Assert.That(RenderingAssets.LoadPipelineAsset(MediumAsset).msaaSampleCount, Is.EqualTo(2));
        }

        [Test]
        public void MediumCastsShadowsTo80MetresInTwoCascadesAt2048()
        {
            var asset = RenderingAssets.LoadPipelineAsset(MediumAsset);

            Assert.That(asset.shadowDistance, Is.EqualTo(80f));
            Assert.That(asset.shadowCascadeCount, Is.EqualTo(2));
            Assert.That(asset.mainLightShadowmapResolution, Is.EqualTo(2048));
        }

        [Test]
        public void MediumSoftensShadowsAtMediumQuality()
        {
            Assert.That(
                new SerializedObject(RenderingAssets.LoadPipelineAsset(MediumAsset))
                    .FindProperty("m_SoftShadowQuality").intValue,
                Is.EqualTo(SoftShadowQualityMedium));
        }

        [Test]
        public void MediumGradesColourInHdr()
        {
            Assert.That(
                RenderingAssets.LoadPipelineAsset(MediumAsset).colorGradingMode,
                Is.EqualTo(ColorGradingMode.HighDynamicRange));
        }

        [Test]
        public void MediumKeepsTheDepthAndOpaqueTextures()
        {
            var asset = RenderingAssets.LoadPipelineAsset(MediumAsset);

            Assert.That(asset.supportsCameraDepthTexture, Is.True);
            Assert.That(asset.supportsCameraOpaqueTexture, Is.True);
        }

        [Test]
        public void MediumRendersAtFullScale()
        {
            Assert.That(RenderingAssets.LoadPipelineAsset(MediumAsset).renderScale, Is.EqualTo(1f));
        }

        [Test]
        public void UltraUsesFourTimesMsaa()
        {
            Assert.That(RenderingAssets.LoadPipelineAsset(UltraAsset).msaaSampleCount, Is.EqualTo(4));
        }

        [Test]
        public void UltraCastsShadowsTo150MetresInFourCascadesAt4096()
        {
            var asset = RenderingAssets.LoadPipelineAsset(UltraAsset);

            Assert.That(asset.shadowDistance, Is.EqualTo(150f));
            Assert.That(asset.shadowCascadeCount, Is.EqualTo(4));
            Assert.That(asset.mainLightShadowmapResolution, Is.EqualTo(4096));
        }

        [Test]
        public void UltraSplitsTheCascadesAtTheHighTierBorders()
        {
            var split = RenderingAssets.LoadPipelineAsset(UltraAsset).cascade4Split;

            Assert.That(split.x, Is.EqualTo(0.067f).Within(SplitTolerance));
            Assert.That(split.y, Is.EqualTo(0.2f).Within(SplitTolerance));
            Assert.That(split.z, Is.EqualTo(0.467f).Within(SplitTolerance));
        }

        [Test]
        public void UltraGradesColourInHdr()
        {
            Assert.That(
                RenderingAssets.LoadPipelineAsset(UltraAsset).colorGradingMode,
                Is.EqualTo(ColorGradingMode.HighDynamicRange));
        }

        [Test]
        public void UltraKeepsTheDepthAndOpaqueTextures()
        {
            var asset = RenderingAssets.LoadPipelineAsset(UltraAsset);

            Assert.That(asset.supportsCameraDepthTexture, Is.True);
            Assert.That(asset.supportsCameraOpaqueTexture, Is.True);
        }

        [TestCase(MediumAsset, MediumRenderer)]
        [TestCase(UltraAsset, UltraRenderer)]
        public void EachPipelineAssetUsesOnlyItsOwnRenderer(string assetName, string rendererName)
        {
            var renderers = RendererDataList(assetName);

            Assert.That(renderers, Has.Length.EqualTo(1));
            Assert.That(renderers[0], Is.SameAs(RenderingAssets.LoadRenderer(rendererName)));
            Assert.That(
                new SerializedObject(RenderingAssets.LoadPipelineAsset(assetName))
                    .FindProperty("m_DefaultRendererIndex").intValue,
                Is.EqualTo(0));
        }

        [TestCase(MediumAsset)]
        [TestCase(UltraAsset)]
        public void EachPipelineAssetsRendererHasOneActiveSsao(string assetName)
        {
            var renderer = RendererDataList(assetName)[0];
            var ssao = renderer.rendererFeatures.Where(IsSsao).ToArray();

            Assert.That(ssao, Has.Length.EqualTo(1));
            Assert.That(ssao[0].isActive, Is.True);
        }

        [Test]
        public void MediumSsaoIsDownsampledWithFewSamples()
        {
            var settings = SsaoSettings(MediumRenderer);

            Assert.That(settings.FindPropertyRelative("Downsample").boolValue, Is.True);
            Assert.That(settings.FindPropertyRelative("Samples").intValue, Is.EqualTo(SamplesLow));
        }

        [Test]
        public void UltraSsaoIsFullResolutionWithManySamplesAndHighQualityBlur()
        {
            var settings = SsaoSettings(UltraRenderer);

            Assert.That(settings.FindPropertyRelative("Downsample").boolValue, Is.False);
            Assert.That(settings.FindPropertyRelative("Samples").intValue, Is.EqualTo(SamplesHigh));
            Assert.That(settings.FindPropertyRelative("BlurQuality").intValue, Is.EqualTo(BlurQualityHigh));
        }

        [Test]
        public void TheNewAssetsHaveGuidsNoOtherSettingsAssetUses()
        {
            var names = new[]
            {
                MediumAsset, MediumRenderer, UltraAsset, UltraRenderer,
                "PC_RPAsset", "PC_Renderer", "Mobile_RPAsset", "Mobile_Renderer",
            };
            var guids = names.Select(n => AssetDatabase.AssetPathToGUID(RenderingAssets.PathFor(n))).ToArray();

            Assert.That(guids, Has.None.Empty);
            Assert.That(guids, Is.Unique);
        }

        private static ScriptableRendererData[] RendererDataList(string assetName)
        {
            var list = new SerializedObject(RenderingAssets.LoadPipelineAsset(assetName))
                .FindProperty("m_RendererDataList");

            return Enumerable.Range(0, list.arraySize)
                .Select(i => list.GetArrayElementAtIndex(i).objectReferenceValue as ScriptableRendererData)
                .ToArray();
        }

        private static SerializedProperty SsaoSettings(string rendererName)
        {
            var ssao = RenderingAssets.LoadRenderer(rendererName).rendererFeatures.Single(IsSsao);
            var settings = new SerializedObject(ssao).FindProperty("m_Settings");

            Assert.That(settings, Is.Not.Null, $"{rendererName} の SSAO に m_Settings が無い。");
            return settings;
        }

        private static bool IsSsao(ScriptableRendererFeature feature)
        {
            return feature != null && feature.GetType().FullName == SsaoTypeName;
        }
    }
}
