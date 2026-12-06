using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shmup.Editor;
using Shmup.Runtime;
using Shmup.Samples.Demo.Editor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Shmup.Samples.Demo.Tests
{
    // シーンを保存する BuildScene はプロジェクトのファイルを書き換えるので、-executeMethod Shmup.Samples.Demo.Editor.DemoSceneBuilder.Build で確かめる。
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

        [TestCase("Assets/Samples/Shmup Kit/0.1.0/Demo/Scripts/Editor/Shmup.Samples.Demo.Editor.asmdef", "Assets/Samples/Shmup Kit/0.1.0/Demo")]
        [TestCase(@"Assets\Demo\Scripts\Editor\Shmup.Samples.Demo.Editor.asmdef", "Assets/Demo")]
        [TestCase("Packages/com.omnistove.game-kit.shmup/Samples~/Demo/Scripts/Editor/Shmup.Samples.Demo.Editor.asmdef", null)]
        [TestCase("Scripts/Editor/Shmup.Samples.Demo.Editor.asmdef", null)]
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
            Assert.Throws<ArgumentException>(() => DemoSceneBuilder.ResolveScenePath(new[] { DemoSceneBuilder.ScenePathArgument, "Demo.unity" }));
        }

        [Test]
        public void TheBuiltSceneKeepsTheSampleFilesOnTheBootstrap()
        {
            var files = DemoSceneBuilder.LoadFiles();

            var bootstrap = DemoSceneBuilder.PopulateScene(_scene);

            Assert.That(bootstrap.Files.Tuning, Is.SameAs(files.Tuning));
            Assert.That(bootstrap.Files.Patterns, Is.SameAs(files.Patterns));
            Assert.That(bootstrap.Files.Enemies, Is.SameAs(files.Enemies));
            Assert.That(bootstrap.Files.Stage, Is.SameAs(files.Stage));
            Assert.That(bootstrap.Files.InputActions, Is.SameAs(files.InputActions));
            Assert.That(bootstrap.ResolveInputActions(), Is.SameAs(files.InputActions));
        }

        [Test]
        public void PlayReadsTheSampleValuesFromTheBuiltScene()
        {
            var bootstrap = DemoSceneBuilder.PopulateScene(_scene);
            var problems = new List<string>();

            var content = bootstrap.ReadContent(problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content.Patterns.Patterns.Select(p => p.Id), Is.EqualTo(DemoDataTests.PatternIds));
            Assert.That(content.Enemies.Kinds.Select(k => k.Id), Is.EqualTo(DemoDataTests.EnemyIds));
            Assert.That(content.Stage.Spawns, Has.Count.EqualTo(DemoDataTests.SpawnCount));
            Assert.That(content.Stage.Boss.EnemyId, Is.EqualTo(DemoDataTests.BossId));
            Assert.That(content.Spec.FieldWidth, Is.EqualTo(DemoDataTests.FieldWidth));
        }

        [Test]
        public void TheCameraFramesTheSampleField()
        {
            DemoSceneBuilder.PopulateScene(_scene);

            var camera = _scene.GetRootGameObjects().Single(r => r.name == SceneBuilder.CameraName).GetComponent<Camera>();
            Assert.That(
                camera.transform.position,
                Is.EqualTo(new Vector3(DemoDataTests.FieldWidth / 2f, DemoDataTests.FieldHeight / 2f, -Field.CameraDistance)),
                "the camera looks at the middle of the sample field, not the kit's");
            Assert.That(camera.orthographicSize, Is.GreaterThanOrEqualTo(DemoDataTests.FieldHeight / 2f));
        }

        [Test]
        public void RefusesASceneThatIsNotEmpty()
        {
            var stray = new GameObject("Stray");
            SceneManager.MoveGameObjectToScene(stray, _scene);

            Assert.Throws<InvalidOperationException>(() => DemoSceneBuilder.PopulateScene(_scene));
            Assert.That(_scene.rootCount, Is.EqualTo(1));
        }
    }
}
