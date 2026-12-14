using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Platformer.Core;
using Platformer.Editor;
using Platformer.Runtime;
using Platformer.Samples.Demo.Editor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Platformer.Samples.Demo.Tests
{
    // シーンを保存する BuildScene はプロジェクトのファイルを書き換えるので、-executeMethod Platformer.Samples.Demo.Editor.DemoSceneBuilder.Build で確かめる。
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

        [TestCase("Assets/Samples/Platformer Kit/0.1.0/Demo/Scripts/Editor/Platformer.Samples.Demo.Editor.asmdef", "Assets/Samples/Platformer Kit/0.1.0/Demo")]
        [TestCase(@"Assets\Demo\Scripts\Editor\Platformer.Samples.Demo.Editor.asmdef", "Assets/Demo")]
        [TestCase("Packages/com.omnistove.game-kit.platformer/Samples~/Demo/Scripts/Editor/Platformer.Samples.Demo.Editor.asmdef", null)]
        [TestCase("Scripts/Editor/Platformer.Samples.Demo.Editor.asmdef", null)]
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

            foreach (var name in ResourcePaths.DataFiles)
            {
                Assert.That(files[name], Is.Not.Null, name);
                Assert.That(bootstrap.Files[name], Is.SameAs(files[name]), name);
            }

            Assert.That(bootstrap.ResolveInputActions(), Is.SameAs(files[ResourcePaths.InputActionsFile]));
        }

        [Test]
        public void TheBuiltSceneSavesToASlotOfItsOwn()
        {
            var bootstrap = DemoSceneBuilder.PopulateScene(_scene);

            Assert.That(bootstrap.SaveSlot, Is.EqualTo(DemoSceneBuilder.SaveSlot));
            Assert.That(bootstrap.SaveSlot, Is.Not.EqualTo(Game.DefaultSaveSlot));
        }

        [Test]
        public void PlayReadsTheSampleValuesFromTheBuiltScene()
        {
            var bootstrap = DemoSceneBuilder.PopulateScene(_scene);
            var problems = new List<string>();

            var content = bootstrap.ReadContent(problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content.Map.Rooms.Select(r => r.Id), Is.EqualTo(DemoDataTests.RoomIds));
            Assert.That(content.Map.Rooms.SelectMany(r => r.Pickups).Select(p => p.Ability), Is.EqualTo(DemoDataTests.AbilityOrder));
            Assert.That(content.Spec.PlayerMaxHealth, Is.EqualTo(3));
            Assert.That(content.Enemies.Contains("hound"), Is.True);
        }

        [Test]
        public void TheCameraFramesTheSampleStartRoom()
        {
            var content = DemoSceneBuilder.LoadContent();

            var bootstrap = DemoSceneBuilder.PopulateScene(_scene);

            var camera = bootstrap.Camera;
            var game = new Game(content);
            Assert.That(game.Room.Id, Is.EqualTo(DemoDataTests.StartRoomId));
            Assert.That(camera.orthographicSize, Is.EqualTo(content.Spec.CameraHeight / 2f));
            var focus = game.Player.Body.Box.Center;
            var aspect = camera.aspect > 0f ? camera.aspect : 1f;
            var view = new Vector2(content.Spec.CameraHeight * aspect, content.Spec.CameraHeight);
            var center = SideCamera.Center(new Vector2(focus.X, focus.Y), new Vector2(game.Grid.Width, game.Grid.Height), view);
            Assert.That(camera.transform.position, Is.EqualTo(new Vector3(center.x, center.y, -content.Spec.CameraDistance)));
        }
    }
}
