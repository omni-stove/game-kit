using System;
using System.Collections.Generic;
using System.Linq;
using Action3D.Core;
using Action3D.Editor;
using Action3D.Runtime;
using Action3D.Samples.Demo.Editor;
using GameKit.Runtime;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Action3D.Samples.Demo.Tests
{
    // シーンを保存する BuildScene はプロジェクトのファイルを書き換えるので、-executeMethod Action3D.Samples.Demo.Editor.DemoSceneBuilder.Build で確かめる。
    public sealed class DemoSceneBuilderTests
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
        public void TheSceneIsSavedInsideTheImportedSample()
        {
            Assert.That(DemoSceneBuilder.SampleRoot, Does.StartWith("Assets/"));
            Assert.That(
                DemoSceneBuilder.DefaultScenePath,
                Is.EqualTo(DemoSceneBuilder.SampleRoot + "/" + DemoSceneBuilder.ScenesFolderName + "/" + DemoSceneBuilder.SceneFileName));
            Assert.That(DemoSceneBuilder.DefaultScenePath, Is.Not.EqualTo(SceneBuilder.DefaultScenePath), "the kit scene is not overwritten");
        }

        [TestCase("Assets/Samples/3D Action Kit/0.1.0/Demo/Scripts/Editor/Action3D.Samples.Demo.Editor.asmdef", "Assets/Samples/3D Action Kit/0.1.0/Demo")]
        [TestCase(@"Assets\Demo\Scripts\Editor\Action3D.Samples.Demo.Editor.asmdef", "Assets/Demo")]
        [TestCase("Packages/com.omnistove.game-kit.action3d/Samples~/Demo/Scripts/Editor/Action3D.Samples.Demo.Editor.asmdef", null)]
        [TestCase("Scripts/Editor/Action3D.Samples.Demo.Editor.asmdef", null)]
        [TestCase("", null)]
        [TestCase(null, null)]
        public void TheSampleRootIsTheFolderAboveScriptsUnderAssets(string asmdefPath, string root)
        {
            Assert.That(DemoSceneBuilder.RootOf(asmdefPath), Is.EqualTo(root));
        }

        [Test]
        public void ReadsItsOwnScenePathArgument()
        {
            var args = new[] { "Unity", SceneBuilder.ScenePathArgument, "Assets/Kit.unity", DemoSceneBuilder.ScenePathArgument, @"Assets\Demo\Other.unity" };

            Assert.That(DemoSceneBuilder.ScenePathArgument, Is.Not.EqualTo(SceneBuilder.ScenePathArgument));
            Assert.That(DemoSceneBuilder.ResolveScenePath(args), Is.EqualTo("Assets/Demo/Other.unity"));
            Assert.That(DemoSceneBuilder.ResolveScenePath(new[] { "Unity", "-batchmode" }), Is.EqualTo(DemoSceneBuilder.DefaultScenePath));
            Assert.That(DemoSceneBuilder.ResolveScenePath(null), Is.EqualTo(DemoSceneBuilder.DefaultScenePath));
        }

        [TestCase("Demo.unity")]
        [TestCase("Assets/../Demo.unity")]
        [TestCase("-quit")]
        public void RefusesAMalformedScenePathArgument(string path)
        {
            Assert.Throws<ArgumentException>(() => DemoSceneBuilder.ResolveScenePath(new[] { DemoSceneBuilder.ScenePathArgument, path }));
        }

        [Test]
        public void TheBuiltSceneKeepsTheSampleFilesOnTheBootstrap()
        {
            var files = DemoSceneBuilder.LoadFiles();

            var bootstrap = DemoSceneBuilder.PopulateScene(_scene);

            Assert.That(bootstrap.Files.Tuning, Is.SameAs(files.Tuning));
            Assert.That(bootstrap.Files.Enemies, Is.SameAs(files.Enemies));
            Assert.That(bootstrap.Files.Stages, Is.SameAs(files.Stages));
            Assert.That(bootstrap.Files.Camera, Is.SameAs(files.Camera));
            Assert.That(bootstrap.Files.InputActions, Is.SameAs(files.InputActions));
            Assert.That(bootstrap.ResolveInputActions(), Is.SameAs(files.InputActions));
        }

        [Test]
        public void TheBuiltSceneSavesUnderItsOwnSlot()
        {
            var bootstrap = DemoSceneBuilder.PopulateScene(_scene);

            Assert.That(bootstrap.SaveSlot, Is.EqualTo(DemoSceneBuilder.SaveSlot).And.Not.EqualTo(Game.DefaultSaveSlot));
        }

        [Test]
        public void PlayReadsTheSampleValuesFromTheBuiltScene()
        {
            var bootstrap = DemoSceneBuilder.PopulateScene(_scene);
            var problems = new List<string>();

            var content = bootstrap.ReadContent(problems);
            var orbit = bootstrap.ReadOrbit(problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content.World.Stages.Select(s => s.Id), Is.EqualTo(DemoDataTests.StageIds));
            Assert.That(content.World.TotalStars, Is.EqualTo(DemoDataTests.StarCount));
            Assert.That(content.Spec.RunSpeed, Is.EqualTo(DemoDataTests.RunSpeed));
            Assert.That(orbit.Distance, Is.EqualTo(DemoDataTests.CameraDistance));
        }

        [Test]
        public void TheCameraStartsBehindTheSampleHubStartAtTheSampleDistance()
        {
            var orbit = DemoSceneBuilder.LoadOrbit();

            var bootstrap = DemoSceneBuilder.PopulateScene(_scene);

            var focus = new Orbit(orbit).Focus(DemoDataTests.HubStart).ToUnity();
            var camera = bootstrap.Camera.transform;
            Assert.That(Vector3.Distance(camera.position, focus), Is.EqualTo(DemoDataTests.CameraDistance).Within(1e-3f), "nothing stands between the focus and the camera");
            Assert.That(camera.position.z, Is.LessThan(focus.z), "the camera is behind the player, who faces +Z");
            Assert.That(Vector3.Dot(focus - camera.position, camera.forward), Is.GreaterThan(0f), "the player is in front of the camera");
        }
    }
}
