using System;
using System.IO;
using NUnit.Framework;

namespace Project.Rendering.Tests
{
    public sealed class RenderingAssetsTests
    {
        [Test]
        public void ThePcPipelineAssetLoads()
        {
            var asset = RenderingAssets.LoadPipelineAsset("PC_RPAsset");

            Assert.That(asset, Is.Not.Null);
            Assert.That(asset.name, Is.EqualTo("PC_RPAsset"));
        }

        [Test]
        public void TheMobilePipelineAssetLoads()
        {
            var asset = RenderingAssets.LoadPipelineAsset("Mobile_RPAsset");

            Assert.That(asset, Is.Not.Null);
            Assert.That(asset.name, Is.EqualTo("Mobile_RPAsset"));
        }

        [Test]
        public void AFileNameWithTheExtensionLoadsTheSameAsset()
        {
            Assert.That(
                RenderingAssets.LoadPipelineAsset("PC_RPAsset.asset"),
                Is.SameAs(RenderingAssets.LoadPipelineAsset("PC_RPAsset")));
        }

        [TestCase("PC_Renderer")]
        [TestCase("Mobile_Renderer")]
        public void EachRendererLoads(string fileName)
        {
            var renderer = RenderingAssets.LoadRenderer(fileName);

            Assert.That(renderer, Is.Not.Null);
            Assert.That(renderer.name, Is.EqualTo(fileName));
        }

        [TestCase("PC", "PC_RPAsset")]
        [TestCase("Mobile", "Mobile_RPAsset")]
        public void EachQualityLevelUsesItsPipelineAsset(string levelName, string fileName)
        {
            var expected = RenderingAssets.LoadPipelineAsset(fileName);

            Assert.That(RenderingAssets.PipelineAssetForQualityLevel(levelName), Is.SameAs(expected));
        }

        [Test]
        public void PathForPutsTheFileUnderTheSettingsFolder()
        {
            Assert.That(RenderingAssets.PathFor("PC_RPAsset"), Is.EqualTo("Assets/Settings/PC_RPAsset.asset"));
            Assert.That(RenderingAssets.PathFor("PC_RPAsset.asset"), Is.EqualTo("Assets/Settings/PC_RPAsset.asset"));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("  ")]
        [TestCase("../Settings/PC_RPAsset")]
        [TestCase("Sub\\PC_RPAsset")]
        public void PathForRejectsAMissingNameOrAPath(string fileName)
        {
            Assert.Throws<ArgumentException>(() => RenderingAssets.PathFor(fileName));
        }

        [Test]
        public void AMissingFileThrows()
        {
            Assert.Throws<FileNotFoundException>(() => RenderingAssets.LoadPipelineAsset("NoSuch_RPAsset"));
        }

        [Test]
        public void ARendererLoadedAsAPipelineAssetThrows()
        {
            Assert.Throws<InvalidOperationException>(() => RenderingAssets.LoadPipelineAsset("PC_Renderer"));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("NoSuchLevel")]
        public void AnUnknownQualityLevelThrows(string levelName)
        {
            Assert.Throws<ArgumentException>(() => RenderingAssets.PipelineAssetForQualityLevel(levelName));
        }
    }
}
