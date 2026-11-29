using NUnit.Framework;
using Tactics.Runtime;
using UnityEngine;

namespace Tactics.Tests
{
    // ブートストラップは Resources.Load でこのパスを引くので、パスとファイルの名前がずれると黙って既定値で遊ぶことになる。
    public sealed class TacticsResourcesTests
    {
        [TestCase(TacticsResources.RulesPath)]
        [TestCase(TacticsResources.TerrainPath)]
        [TestCase(TacticsResources.UnitsPath)]
        [TestCase(TacticsResources.AiPath)]
        [TestCase(TacticsResources.MapPath)]
        [TestCase(TacticsResources.InputActionsPath)]
        public void EveryContentPathLoadsTheShippedJson(string path)
        {
            var asset = Resources.Load<TextAsset>(path);

            Assert.That(asset, Is.Not.Null, path);
            Assert.That(asset.text, Does.StartWith("{"), path);
        }

        [Test]
        public void TheKitPathsAreTheFileNamesInTheKitFolder()
        {
            Assert.That(TacticsResources.RulesPath, Is.EqualTo("Tactics/rules"));
            Assert.That(TacticsResources.TerrainPath, Is.EqualTo("Tactics/terrain"));
            Assert.That(TacticsResources.UnitsPath, Is.EqualTo("Tactics/units"));
            Assert.That(TacticsResources.AiPath, Is.EqualTo("Tactics/ai"));
            Assert.That(TacticsResources.MapPath, Is.EqualTo("Tactics/map"));
            Assert.That(TacticsResources.InputActionsPath, Is.EqualTo("Tactics/input"));
        }

        [TestCase("MyGame", "rules", "MyGame/rules")]
        [TestCase(" MyGame/Tactics/ ", "map", "MyGame/Tactics/map")]
        [TestCase(@"MyGame\Tactics", "ai", "MyGame/Tactics/ai")]
        public void PathInPutsTheFileUnderTheFolder(string folder, string file, string expected)
        {
            Assert.That(TacticsResources.PathIn(folder, file), Is.EqualTo(expected));
        }

        [TestCase(null, "rules")]
        [TestCase(" ", "rules")]
        [TestCase("MyGame", null)]
        [TestCase("MyGame", "")]
        public void PathInRefusesAnEmptyFolderOrFile(string folder, string file)
        {
            Assert.Throws<System.ArgumentException>(() => TacticsResources.PathIn(folder, file));
        }

        [Test]
        public void TheKitFilesHoldEveryShippedJson()
        {
            var kit = TacticsDataFiles.Kit;

            Assert.That(kit.Rules, Is.SameAs(Resources.Load<TextAsset>(TacticsResources.RulesPath)));
            Assert.That(kit.Terrain, Is.SameAs(Resources.Load<TextAsset>(TacticsResources.TerrainPath)));
            Assert.That(kit.Units, Is.SameAs(Resources.Load<TextAsset>(TacticsResources.UnitsPath)));
            Assert.That(kit.Ai, Is.SameAs(Resources.Load<TextAsset>(TacticsResources.AiPath)));
            Assert.That(kit.Map, Is.SameAs(Resources.Load<TextAsset>(TacticsResources.MapPath)));
            Assert.That(kit.InputActions, Is.SameAs(Resources.Load<TextAsset>(TacticsResources.InputActionsPath)));
        }

        [Test]
        public void AFolderWithoutTheFilesLeavesEveryFileEmpty()
        {
            var files = TacticsDataFiles.FromResources("NoSuchTacticsFolder");

            Assert.That(files.Rules, Is.Null);
            Assert.That(files.Terrain, Is.Null);
            Assert.That(files.Units, Is.Null);
            Assert.That(files.Ai, Is.Null);
            Assert.That(files.Map, Is.Null);
            Assert.That(files.InputActions, Is.Null);
        }

        [Test]
        public void WithKitFilesKeepsTheGivenFilesAndFillsTheRestFromTheKit()
        {
            var map = new TextAsset("{}") { name = "own-map" };
            try
            {
                var files = new TacticsDataFiles(null, null, null, null, map, null).WithKitFiles();

                Assert.That(files.Map, Is.SameAs(map));
                Assert.That(files.Rules, Is.SameAs(Resources.Load<TextAsset>(TacticsResources.RulesPath)));
                Assert.That(files.Terrain, Is.SameAs(Resources.Load<TextAsset>(TacticsResources.TerrainPath)));
                Assert.That(files.Units, Is.SameAs(Resources.Load<TextAsset>(TacticsResources.UnitsPath)));
                Assert.That(files.Ai, Is.SameAs(Resources.Load<TextAsset>(TacticsResources.AiPath)));
                Assert.That(files.InputActions, Is.SameAs(Resources.Load<TextAsset>(TacticsResources.InputActionsPath)));
            }
            finally
            {
                Object.DestroyImmediate(map);
            }
        }
    }
}
