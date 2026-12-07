using NUnit.Framework;
using Tactics.Runtime;
using UnityEngine;

namespace Tactics.Tests
{
    // ブートストラップは Resources.Load でこのパスを引くので、パスとファイルの名前がずれると黙って既定値で遊ぶことになる。
    public sealed class ResourcePathsTests
    {
        private static readonly string[] _expectedFiles = { "rules", "terrain", "units", "ai", "map", "input" };

        [TestCase(ResourcePaths.RulesPath)]
        [TestCase(ResourcePaths.TerrainPath)]
        [TestCase(ResourcePaths.UnitsPath)]
        [TestCase(ResourcePaths.AiPath)]
        [TestCase(ResourcePaths.MapPath)]
        [TestCase(ResourcePaths.InputActionsPath)]
        public void EveryContentPathLoadsTheShippedJson(string path)
        {
            var asset = Resources.Load<TextAsset>(path);

            Assert.That(asset, Is.Not.Null, path);
            Assert.That(asset.text, Does.StartWith("{"), path);
        }

        [Test]
        public void TheKitPathsAreTheFileNamesInTheKitFolder()
        {
            Assert.That(ResourcePaths.RulesPath, Is.EqualTo("Tactics/rules"));
            Assert.That(ResourcePaths.TerrainPath, Is.EqualTo("Tactics/terrain"));
            Assert.That(ResourcePaths.UnitsPath, Is.EqualTo("Tactics/units"));
            Assert.That(ResourcePaths.AiPath, Is.EqualTo("Tactics/ai"));
            Assert.That(ResourcePaths.MapPath, Is.EqualTo("Tactics/map"));
            Assert.That(ResourcePaths.InputActionsPath, Is.EqualTo("Tactics/input"));
        }

        [Test]
        public void TheDataSetNamesEveryFileTheBootstrapReads()
        {
            Assert.That(ResourcePaths.Files, Is.EqualTo(_expectedFiles));
            Assert.That(ResourcePaths.EmptyData().Names, Is.EqualTo(_expectedFiles));
        }

        [Test]
        public void TheKitDataHoldsEveryShippedJson()
        {
            var kit = ResourcePaths.KitData;

            Assert.That(kit[ResourcePaths.RulesFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.RulesPath)));
            Assert.That(kit[ResourcePaths.TerrainFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.TerrainPath)));
            Assert.That(kit[ResourcePaths.UnitsFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.UnitsPath)));
            Assert.That(kit[ResourcePaths.AiFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.AiPath)));
            Assert.That(kit[ResourcePaths.MapFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.MapPath)));
            Assert.That(kit[ResourcePaths.InputActionsFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.InputActionsPath)));
        }

        [Test]
        public void AFolderWithoutTheFilesLeavesEveryFileEmpty()
        {
            var files = ResourcePaths.DataIn("NoSuchTacticsFolder");

            foreach (var name in ResourcePaths.Files)
            {
                Assert.That(files[name], Is.Null, name);
            }
        }

        [Test]
        public void WithResourcesKeepsTheGivenFilesAndFillsTheRestFromTheKit()
        {
            var map = new TextAsset("{}") { name = "own-map" };
            try
            {
                var files = ResourcePaths.EmptyData().Set(ResourcePaths.MapFile, map).WithResources(ResourcePaths.Folder);

                Assert.That(files[ResourcePaths.MapFile], Is.SameAs(map));
                Assert.That(files[ResourcePaths.RulesFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.RulesPath)));
                Assert.That(files[ResourcePaths.TerrainFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.TerrainPath)));
                Assert.That(files[ResourcePaths.UnitsFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.UnitsPath)));
                Assert.That(files[ResourcePaths.AiFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.AiPath)));
                Assert.That(files[ResourcePaths.InputActionsFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.InputActionsPath)));
            }
            finally
            {
                Object.DestroyImmediate(map);
            }
        }
    }
}
