using System;
using System.Collections.Generic;
using System.Linq;
using GameKit.Runtime;
using NUnit.Framework;
using TopDown.Core;
using TopDown.Editor;
using TopDown.Runtime;
using TopDown.Samples.Demo.Editor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TopDown.Samples.Demo.Tests
{
    // シーンを保存する BuildScene はプロジェクトのファイルを書き換えるので、-executeMethod TopDown.Samples.Demo.Editor.DemoSceneBuilder.Build で確かめる。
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

        [TestCase("Assets/Samples/Top-Down Action Kit/0.1.0/Demo/Scripts/Editor/TopDown.Samples.Demo.Editor.asmdef", "Assets/Samples/Top-Down Action Kit/0.1.0/Demo")]
        [TestCase(@"Assets\Demo\Scripts\Editor\TopDown.Samples.Demo.Editor.asmdef", "Assets/Demo")]
        [TestCase("Packages/com.omnistove.game-kit.topdown/Samples~/Demo/Scripts/Editor/TopDown.Samples.Demo.Editor.asmdef", null)]
        [TestCase("Scripts/Editor/TopDown.Samples.Demo.Editor.asmdef", null)]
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
            Assert.That(bootstrap.Files.Stamina, Is.SameAs(files.Stamina));
            Assert.That(bootstrap.Files.Enemies, Is.SameAs(files.Enemies));
            Assert.That(bootstrap.Files.Behaviors, Is.SameAs(files.Behaviors));
            Assert.That(bootstrap.Files.Rooms, Is.SameAs(files.Rooms));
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
            Assert.That(content.Layout.Rooms.Select(r => r.Id), Is.EqualTo(DemoDataTests.RoomIds));
            Assert.That(content.Layout.EnemyCount, Is.EqualTo(DemoDataTests.EnemyCount));
            Assert.That(content.Spec.MoveSpeed, Is.EqualTo(7.5f));
            Assert.That(content.Stamina.Max, Is.EqualTo(80f));
        }

        [Test]
        public void TheStageIsBuiltFromTheSampleRooms()
        {
            var content = DemoSceneBuilder.LoadContent();

            var bootstrap = DemoSceneBuilder.PopulateScene(_scene);

            var game = new Game(content);
            var stage = bootstrap.Stage;
            Assert.That(stage.Fits(game), Is.True);
            Assert.That(stage.Fits(new Game(Content.Default)), Is.False, "the stage is not the kit's");
            Assert.That(stage.Floors, Has.Count.EqualTo(game.Arena.Floors.Count));
            Assert.That(stage.Doors, Has.Count.EqualTo(game.Arena.Doors.Count));
            Assert.That(stage.Enemies, Has.Count.EqualTo(DemoDataTests.EnemyCount));
            Assert.That(stage.Player.localPosition, Is.EqualTo(game.Player.Position.ToUnity()));
        }

        [Test]
        public void TheCameraLooksDownFromTheSampleOffset()
        {
            var content = DemoSceneBuilder.LoadContent();

            var bootstrap = DemoSceneBuilder.PopulateScene(_scene);

            var player = new Game(content).Player.Position.ToUnity();
            var offset = bootstrap.Camera.transform.position - player;
            Assert.That(offset.x, Is.EqualTo(0f).Within(1e-4f));
            Assert.That(offset.y, Is.EqualTo(18f).Within(1e-4f));
            Assert.That(offset.z, Is.EqualTo(-9f).Within(1e-4f));
        }
    }
}
