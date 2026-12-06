using System;
using System.Collections.Generic;
using System.Linq;
using Brawler.Editor;
using Brawler.Runtime;
using Brawler.Samples.Demo.Editor;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace Brawler.Samples.Demo.Tests
{
    // シーンを保存する BuildScene はプロジェクトのファイルを書き換えるので、-executeMethod Brawler.Samples.Demo.Editor.DemoSceneBuilder.Build で確かめる。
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
        public void TheMenuAndTheEntryAreTheSamples()
        {
            Assert.That(DemoSceneBuilder.MenuPath, Is.EqualTo("Tools/Game Kit/Brawler Demo/Build Scene").And.Not.EqualTo(SceneBuilder.MenuPath));
            Assert.That(typeof(DemoSceneBuilder).GetMethod(nameof(DemoSceneBuilder.BuildFromMenu), Type.EmptyTypes)
                .GetCustomAttributes(typeof(UnityEditor.MenuItem), false), Is.Not.Empty);
            Assert.That(typeof(DemoSceneBuilder).FullName + "." + nameof(DemoSceneBuilder.Build), Is.EqualTo("Brawler.Samples.Demo.Editor.DemoSceneBuilder.Build"));
            Assert.That(typeof(DemoSceneBuilder).GetMethod(nameof(DemoSceneBuilder.Build), Type.EmptyTypes), Is.Not.Null);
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

        [TestCase("Assets/Samples/Brawler Kit/0.1.0/Demo/Scripts/Editor/Brawler.Samples.Demo.Editor.asmdef", "Assets/Samples/Brawler Kit/0.1.0/Demo")]
        [TestCase(@"Assets\Demo\Scripts\Editor\Brawler.Samples.Demo.Editor.asmdef", "Assets/Demo")]
        [TestCase("Packages/com.omnistove.game-kit.brawler/Samples~/Demo/Scripts/Editor/Brawler.Samples.Demo.Editor.asmdef", null)]
        [TestCase("Scripts/Editor/Brawler.Samples.Demo.Editor.asmdef", null)]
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

            Assert.That(_scene.GetRootGameObjects().Select(r => r.name), Is.EqualTo(new[] { SceneBuilder.LightName, SceneBuilder.CameraName, SceneBuilder.BootstrapName }));
            Assert.That(bootstrap.Files.Tuning, Is.SameAs(files.Tuning));
            Assert.That(bootstrap.Files.Moves, Is.SameAs(files.Moves));
            Assert.That(bootstrap.Files.Enemies, Is.SameAs(files.Enemies));
            Assert.That(bootstrap.Files.Stages, Is.SameAs(files.Stages));
            Assert.That(bootstrap.Files.View, Is.SameAs(files.View));
            Assert.That(bootstrap.Files.InputActions, Is.SameAs(files.InputActions));
            Assert.That(bootstrap.ResolveInputActions(), Is.SameAs(files.InputActions));
            Assert.That(bootstrap.StageId, Is.Empty, "the first stage of the sample is played");
        }

        [Test]
        public void PlayReadsTheSampleValuesFromTheBuiltScene()
        {
            var bootstrap = DemoSceneBuilder.PopulateScene(_scene);
            var problems = new List<string>();

            var content = bootstrap.ReadContent(problems);
            var view = bootstrap.ReadView(problems);
            var stage = Bootstrap.ChooseStage(content, bootstrap.StageId, problems);

            Assert.That(problems, Is.Empty);
            Assert.That(stage.Id, Is.EqualTo(DemoDataTests.StageId));
            Assert.That(stage.Sections.Select(s => s.Id), Is.EqualTo(DemoDataTests.SectionIds));
            Assert.That(content.Moves.ChainFrom(content.Moves.Light).Select(m => m.Id), Is.EqualTo(DemoDataTests.LightChain));
            Assert.That(content.Enemies.Find("foreman"), Is.Not.Null);
            Assert.That(view.FieldOfView, Is.EqualTo(DemoDataTests.FieldOfView));
        }

        [Test]
        public void TheCameraIsFramedByTheSampleView()
        {
            var content = DemoSceneBuilder.LoadContent();
            var view = DemoSceneBuilder.LoadView();

            var bootstrap = DemoSceneBuilder.PopulateScene(_scene);

            var camera = bootstrap.Camera;
            Assert.That(camera.fieldOfView, Is.EqualTo(DemoDataTests.FieldOfView).Within(1e-4f));
            Assert.That(camera.transform.position.y, Is.EqualTo(DemoDataTests.CameraHeight).Within(1e-4f));
            Assert.That(camera.transform.position.x, Is.EqualTo(SceneBuilder.StartCameraX(content, DemoDataTests.StageId, view)).Within(1e-4f));
        }
    }
}
