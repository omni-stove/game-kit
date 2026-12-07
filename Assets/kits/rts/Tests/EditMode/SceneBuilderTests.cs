using System;
using System.Linq;
using GameKit.Runtime;
using NUnit.Framework;
using Rts.Core;
using Rts.Editor;
using Rts.Runtime;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using MapPoint = System.Numerics.Vector2;

namespace Rts.Tests
{
    // シーンを保存する Build はプロジェクトのファイルを書き換えるので、-executeMethod Rts.Editor.SceneBuilder.Build で確かめる。
    public sealed class SceneBuilderTests
    {
        private Scene _scene;

        [SetUp]
        public void SetUp()
        {
            _scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        }

        [TearDown]
        public void TearDown()
        {
            if (_scene.IsValid())
            {
                EditorSceneManager.CloseScene(_scene, true);
            }
        }

        [Test]
        public void TheMenuAndTheEntryExist()
        {
            Assert.That(SceneBuilder.MenuPath, Is.EqualTo("Tools/Game Kit/Rts/Build Scene"));
            Assert.That(typeof(SceneBuilder).GetMethod(nameof(SceneBuilder.BuildFromMenu), Type.EmptyTypes)
                .GetCustomAttributes(typeof(UnityEditor.MenuItem), false), Is.Not.Empty);
            Assert.That(typeof(SceneBuilder).FullName + "." + nameof(SceneBuilder.Build), Is.EqualTo("Rts.Editor.SceneBuilder.Build"));
            Assert.That(typeof(SceneBuilder).GetMethod(nameof(SceneBuilder.Build), Type.EmptyTypes), Is.Not.Null);
        }

        [Test]
        public void TheDefaultSceneIsOutsideTheKit()
        {
            Assert.That(SceneBuilder.DefaultScenePath, Does.StartWith("Assets/"));
            Assert.That(SceneBuilder.DefaultScenePath, Does.Not.Contain("kits/rts"), "the kit may be read-only under Packages");
            Assert.That(
                SceneBuilder.ResolveScenePath(new[] { "Unity", "-batchmode", "-executeMethod", "Rts.Editor.SceneBuilder.Build" }),
                Is.EqualTo(SceneBuilder.DefaultScenePath));
            Assert.That(SceneBuilder.ResolveScenePath(null), Is.EqualTo(SceneBuilder.DefaultScenePath));
        }

        [Test]
        public void ReadsTheScenePathArgument()
        {
            var args = new[] { "Unity", "-rtsScenePath", @"Assets\Scenes\Other.unity", "-quit" };

            Assert.That(SceneBuilder.ScenePathArgument, Is.EqualTo("-rtsScenePath"));
            Assert.That(SceneBuilder.ResolveScenePath(args), Is.EqualTo("Assets/Scenes/Other.unity"));
        }

        private static readonly object[] _malformedArgs =
        {
            new object[] { new[] { "-rtsScenePath" } },
            new object[] { new[] { "-rtsScenePath", "-quit" } },
            new object[] { new[] { "-rtsScenePath", " " } },
            new object[] { new[] { "-rtsScenePath", "Assets/A.unity", "-rtsScenePath", "Assets/B.unity" } },
            new object[] { new[] { "-rtsScenePath", "Rts.unity" } },
        };

        [TestCaseSource(nameof(_malformedArgs))]
        public void RefusesAMalformedScenePathArgument(string[] args)
        {
            Assert.Throws<ArgumentException>(() => SceneBuilder.ResolveScenePath(args));
        }

        [TestCase("")]
        [TestCase("Rts.unity")]
        [TestCase("/Assets/Rts.unity")]
        [TestCase("Assets/Rts.prefab")]
        [TestCase("Assets/../Rts.unity")]
        [TestCase("Assets/./Rts.unity")]
        [TestCase("Assets//Rts.unity")]
        public void RefusesAScenePathOutsideAssets(string path)
        {
            Assert.Throws<ArgumentException>(() => SceneBuilder.ValidateScenePath(path));
        }

        [Test]
        public void ThePopulatedSceneHoldsTheLightTheCameraAndTheBootstrapWithItsVoice()
        {
            var bootstrap = SceneBuilder.PopulateScene(_scene, Content.Default);

            var roots = _scene.GetRootGameObjects();
            Assert.That(roots.Select(r => r.name), Is.EqualTo(new[] { SceneBuilder.LightName, SceneBuilder.CameraName, SceneBuilder.BootstrapName }));
            Assert.That(roots[0].GetComponent<Light>().type, Is.EqualTo(LightType.Directional));
            Assert.That(roots[1].CompareTag(SceneBuilder.MainCameraTag), Is.True);
            Assert.That(roots[2].GetComponent<Bootstrap>(), Is.SameAs(bootstrap));
            Assert.That(bootstrap.Camera, Is.SameAs(roots[1].GetComponent<Camera>()));
            Assert.That(bootstrap.GetComponent<VoiceControl>(), Is.Not.Null, "voice orders are wired");
            Assert.That(bootstrap.GetComponent<VoiceCommandInput>(), Is.Not.Null);
            Assert.That(bootstrap.GetComponent<WhisperSpeechRecognizer>(), Is.Not.Null, "whisper is the recognizer");
            Assert.That(bootstrap.Match, Is.Null, "the match is made in Play from the JSON read then");
            Assert.That(bootstrap.UsesEnemyAi, Is.True);
            Assert.That(bootstrap.Data.Maps, Is.Null, "empty slots read the kit files in Play");
        }

        [Test]
        public void TheKitSceneBuildsTheFrontierAndLooksAtTheBlueBase()
        {
            var data = new DataFiles();
            var content = SceneBuilder.LoadContent(data);
            var view = SceneBuilder.LoadView(data);

            var bootstrap = SceneBuilder.PopulateScene(_scene, content, view, data, SceneBuilder.DefaultMapId);

            Assert.That(SceneBuilder.DefaultMapId, Is.EqualTo(MapSpec.FrontierId));
            Assert.That(bootstrap.MapId, Is.EqualTo(MapSpec.FrontierId));
            Assert.That(SceneBuilder.StartFocus(content, content.FindMap(MapSpec.FrontierId)), Is.EqualTo(new MapPoint(3.5f, 9.5f)), "the blue headquarters at (2, 8) is 3 cells wide");
            Assert.That(bootstrap.Camera.transform.position.y, Is.GreaterThan(0f));
            Assert.That(bootstrap.Camera.transform.forward.y, Is.LessThan(0f), "the camera looks down on the battlefield");
        }

        [Test]
        public void AnUnknownMapIsBuiltAsTheFirstMap()
        {
            LogAssert.Expect(LogType.Error, "[Rts] no map 'nowhere' is in the maps; building the first map");

            var bootstrap = SceneBuilder.PopulateScene(_scene, Content.Default, ViewSpec.Default, new DataFiles(), "nowhere");

            Assert.That(bootstrap.MapId, Is.EqualTo(MapSpec.DefaultId));
        }

        [Test]
        public void RefusesANonEmptySceneOrNoContent()
        {
            Assert.Throws<ArgumentNullException>(() => SceneBuilder.PopulateScene(_scene, null));
            Assert.Throws<ArgumentNullException>(() => SceneBuilder.PopulateScene(_scene, Content.Default, null, new DataFiles(), null));
            Assert.Throws<ArgumentException>(() => SceneBuilder.PopulateScene(default, Content.Default));
            Assert.That(_scene.rootCount, Is.Zero);

            var stray = new GameObject("Stray");
            SceneManager.MoveGameObjectToScene(stray, _scene);

            Assert.Throws<InvalidOperationException>(() => SceneBuilder.PopulateScene(_scene, Content.Default));
            Assert.That(_scene.rootCount, Is.EqualTo(1));
        }
    }
}
