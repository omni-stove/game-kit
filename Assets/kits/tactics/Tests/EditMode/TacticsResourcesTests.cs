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
    }
}
