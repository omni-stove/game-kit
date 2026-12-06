using System.Linq;
using GameKit.Runtime.Universal.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace GameKit.Runtime.Universal.Tests
{
    public sealed class RadialBlurFeatureInstallerTests
    {
        private const string Folder = "Assets/__RadialBlurFeatureInstallerTests";
        private const string RendererPath = Folder + "/Renderer.asset";

        private UniversalRendererData _data;

        [SetUp]
        public void SetUp()
        {
            AssetDatabase.DeleteAsset(Folder);
            AssetDatabase.CreateFolder("Assets", Folder.Substring("Assets/".Length));
            _data = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(_data, RendererPath);
        }

        [TearDown]
        public void TearDown()
        {
            AssetDatabase.DeleteAsset(Folder);
        }

        [Test]
        public void ItAddsTheFeatureToARendererWithoutIt()
        {
            Assert.That(RadialBlurFeatureInstaller.Install(_data), Is.True);

            var features = _data.rendererFeatures.OfType<RadialBlurFeature>().ToArray();
            Assert.That(features, Has.Length.EqualTo(1));
            Assert.That(AssetDatabase.GetAssetPath(features[0]), Is.EqualTo(RendererPath));
            Assert.That(features[0].Shader, Is.EqualTo(Shader.Find(RadialBlurFeature.ShaderName)));
            Assert.That(features[0].Shader, Is.Not.Null);
        }

        [Test]
        public void ItDoesNotAddTheFeatureTwice()
        {
            Assert.That(RadialBlurFeatureInstaller.Install(_data), Is.True);
            Assert.That(RadialBlurFeatureInstaller.Install(_data), Is.False);

            Assert.That(_data.rendererFeatures.OfType<RadialBlurFeature>().Count(), Is.EqualTo(1));
        }

        [Test]
        public void TheSavedRendererKeepsTheFeature()
        {
            RadialBlurFeatureInstaller.Install(_data);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(RendererPath, ImportAssetOptions.ForceUpdate);

            var reloaded = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);

            Assert.That(reloaded.rendererFeatures.OfType<RadialBlurFeature>().Count(), Is.EqualTo(1));
            Assert.That(RadialBlurFeatureInstaller.Install(reloaded), Is.False);
        }

        [Test]
        public void TheFeatureIdsMatchTheFeatures()
        {
            RadialBlurFeatureInstaller.Install(_data);

            var map = new SerializedObject(_data).FindProperty("m_RendererFeatureMap");
            Assert.That(map.arraySize, Is.EqualTo(_data.rendererFeatures.Count));
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(_data.rendererFeatures.Last(), out _, out long localId);
            Assert.That(map.GetArrayElementAtIndex(map.arraySize - 1).longValue, Is.EqualTo(localId));
        }

        [Test]
        public void TheMenuItemIsUnderGameKitTools()
        {
            Assert.That(RadialBlurFeatureInstaller.MenuPath, Is.EqualTo("Tools/Game Kit/Install Radial Blur Feature"));
            Assert.That(RadialBlurFeatureInstaller.LogTag, Is.EqualTo("[RadialBlur]"));
        }
    }
}
