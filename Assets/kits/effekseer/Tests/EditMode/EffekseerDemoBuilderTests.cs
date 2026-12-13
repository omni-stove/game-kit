using System;
using System.Linq;
using GameKit.Effekseer.Editor;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace GameKit.Effekseer.Tests
{
    // シーンを保存する BuildScene はプロジェクトのファイルを書き換えるので、-executeMethod GameKit.Effekseer.Editor.EffekseerDemoBuilder.Build で確かめる。
    public sealed class EffekseerDemoBuilderTests
    {
        // Assets の外に置くので、保存してもアセットにはならない。
        private const string BaseScenePath = "Temp/EffekseerDemoTestBase.unity";

        private Scene _scene;
        private EffekseerEffectAsset[] _effects = Array.Empty<EffekseerEffectAsset>();

        [SetUp]
        public void SetUp()
        {
            _scene = NewAdditive();
            _effects = new[] { Effect("A"), Effect("B"), Effect("C") };
        }

        [TearDown]
        public void TearDown()
        {
            if (_scene.IsValid())
            {
                EditorSceneManager.CloseScene(_scene, true);
            }

            foreach (var effect in _effects)
            {
                Object.DestroyImmediate(effect);
            }
        }

        [Test]
        public void TheScenePathDefaultsAndCanBeGiven()
        {
            Assert.That(EffekseerDemoBuilder.ResolveScenePath(new[] { "Unity" }), Is.EqualTo(EffekseerDemoBuilder.DefaultScenePath));
            Assert.That(
                EffekseerDemoBuilder.ResolveScenePath(new[] { "Unity", EffekseerDemoBuilder.ScenePathArgument, "Assets/Demo/Fx.unity" }),
                Is.EqualTo("Assets/Demo/Fx.unity"));
            Assert.Throws<ArgumentException>(() => EffekseerDemoBuilder.ResolveScenePath(new[] { EffekseerDemoBuilder.ScenePathArgument, "Packages/Fx.unity" }));
        }

        [Test]
        public void TheEffectAssetsGoBesideTheScene()
        {
            Assert.That(EffekseerDemoBuilder.EffectsFolder("Assets/Demo/Fx.unity"), Is.EqualTo("Assets/Demo/Effects"));
        }

        [Test]
        public void ClashingFileNamesGetANumber()
        {
            var names = EffekseerDemoBuilder.AssetFileNames(new[] { "Laser", "laser", "Laser", "Fire" });

            Assert.That(names, Is.EqualTo(new[] { "Laser.asset", "laser_2.asset", "Laser_3.asset", "Fire.asset" }));
        }

        [Test]
        public void EmptyAndInvalidNamesStillMakeFileNames()
        {
            var names = EffekseerDemoBuilder.AssetFileNames(new[] { string.Empty, null, "a/b" });

            Assert.That(names, Is.EqualTo(new[] { "Effect.asset", "Effect_2.asset", "a_b.asset" }));
        }

        [Test]
        public void TheShowcaseHoldsTheEffectsInOrderUnderACameraAndALight()
        {
            var showcase = EffekseerDemoBuilder.PopulateScene(_scene, _effects);
            var roots = _scene.GetRootGameObjects();

            Assert.That(roots.Select(root => root.name), Is.EquivalentTo(new[] { EffekseerDemoBuilder.LightName, EffekseerDemoBuilder.ShowcaseName, EffekseerDemoBuilder.CameraName }));
            Assert.That(showcase.Effects.Select(reference => reference.Asset), Is.EqualTo(_effects));
            Assert.That(showcase.Effects.All(reference => reference.Prefab == null), Is.True);

            var camera = roots.Single(root => root.name == EffekseerDemoBuilder.CameraName).GetComponent<Camera>();
            Assert.That(camera.CompareTag(EffekseerDemoBuilder.MainCameraTag), Is.True);
            Assert.That(camera.transform.position.z, Is.LessThan(0f));
            Assert.That(Vector3.Dot(camera.transform.forward, Vector3.forward), Is.GreaterThan(0f));
            Assert.That(roots.Single(root => root.name == EffekseerDemoBuilder.LightName).GetComponent<Light>().type, Is.EqualTo(LightType.Directional));
        }

        [Test]
        public void OnlyAnEmptySceneIsPopulated()
        {
            EffekseerDemoBuilder.PopulateScene(_scene, _effects);

            Assert.Throws<InvalidOperationException>(() => EffekseerDemoBuilder.PopulateScene(_scene, _effects));
            Assert.Throws<ArgumentNullException>(() => EffekseerDemoBuilder.PopulateScene(_scene, null));
        }

        [Test]
        public void TheCameraBacksOffForAWiderRow()
        {
            var one = EffekseerDemoBuilder.CameraPosition(1, 4, 4f);
            var four = EffekseerDemoBuilder.CameraPosition(4, 4, 4f);

            Assert.That(one, Is.EqualTo(new Vector3(0f, EffekseerDemoBuilder.CameraTargetHeight + (EffekseerDemoBuilder.CameraMargin * 0.5f), -EffekseerDemoBuilder.CameraMargin)));
            Assert.That(four.z, Is.EqualTo(-(12f + EffekseerDemoBuilder.CameraMargin)).Within(1e-4f));
        }

        private static EffekseerEffectAsset Effect(string name)
        {
            var effect = ScriptableObject.CreateInstance<EffekseerEffectAsset>();
            effect.name = name;
            return effect;
        }

        private static Scene NewAdditive()
        {
            // 保存されていない Untitled シーンがあると Additive の NewScene は例外を投げ、batchmode のテストは Untitled から始まる。
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                if (string.IsNullOrEmpty(SceneManager.GetSceneAt(i).path))
                {
                    var baseScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                    EditorSceneManager.SaveScene(baseScene, BaseScenePath);
                    break;
                }
            }

            return EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        }
    }
}
