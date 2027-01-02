using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Platformer.Core;
using Platformer.Editor;
using Platformer.Runtime;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Platformer.Tests
{
    // シーンを保存する Build はプロジェクトのファイルを書き換えるので、-executeMethod Platformer.Editor.SceneBuilder.Build で確かめる。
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
        public void TheDefaultSceneIsOutsideTheKit()
        {
            Assert.That(SceneBuilder.DefaultScenePath, Is.EqualTo("Assets/Platformer/Scenes/Platformer.unity"));
            Assert.That(SceneBuilder.DefaultScenePath, Does.Not.Contain("kits/platformer"), "the kit may be read-only under Packages");
            Assert.That(
                SceneBuilder.ResolveScenePath(new[] { "Unity", "-batchmode", "-executeMethod", "Platformer.Editor.SceneBuilder.Build" }),
                Is.EqualTo(SceneBuilder.DefaultScenePath));
            Assert.That(SceneBuilder.ResolveScenePath(null), Is.EqualTo(SceneBuilder.DefaultScenePath));
        }

        [Test]
        public void ThePlayModeAndSaveErrorsNameThePlatformerScene()
        {
            Assert.That(SceneBuilder.SceneKind, Is.EqualTo("platformer"));
            var e = Assert.Throws<InvalidOperationException>(() => GameKit.Editor.SceneBuilderSteps.RefuseInPlayMode(SceneBuilder.SceneKind, true));
            Assert.That(e.Message, Is.EqualTo("leave Play Mode before building the platformer scene"));
        }

        [Test]
        public void ReadsTheScenePathArgument()
        {
            var args = new[] { "Unity", SceneBuilder.ScenePathArgument, @"Assets\Scenes\Other.unity", "-quit" };

            Assert.That(SceneBuilder.ScenePathArgument, Is.EqualTo("-platformerScenePath"));
            Assert.That(SceneBuilder.ResolveScenePath(args), Is.EqualTo("Assets/Scenes/Other.unity"));
        }

        private static readonly object[] _malformedArgs =
        {
            new object[] { new[] { "-platformerScenePath" } },
            new object[] { new[] { "-platformerScenePath", "-quit" } },
            new object[] { new[] { "-platformerScenePath", " " } },
            new object[] { new[] { "-platformerScenePath", "Assets/A.unity", "-platformerScenePath", "Assets/B.unity" } },
            new object[] { new[] { "-platformerScenePath", "Platformer.unity" } },
        };

        [TestCaseSource(nameof(_malformedArgs))]
        public void RefusesAMalformedScenePathArgument(string[] args)
        {
            Assert.Throws<ArgumentException>(() => SceneBuilder.ResolveScenePath(args));
        }

        [TestCase("")]
        [TestCase("Platformer.unity")]
        [TestCase("/Assets/Platformer.unity")]
        [TestCase("Assets/Platformer.prefab")]
        [TestCase("Assets/../Platformer.unity")]
        [TestCase("Assets/./Platformer.unity")]
        [TestCase("Assets//Platformer.unity")]
        public void RefusesToBuildIntoAScenePathOutsideAssets(string path)
        {
            var before = SceneManager.sceneCount;

            Assert.Throws<ArgumentException>(() => SceneBuilder.BuildScene(path));
            Assert.That(SceneManager.sceneCount, Is.EqualTo(before), "the open scenes are left as they are");
            Assert.That(_scene.IsValid(), Is.True);
        }

        [Test]
        public void ReadsAGameBuildersOwnArgumentAndDefault()
        {
            var args = new[] { "Unity", "-otherScenePath", @"Assets\Game\Game.unity", SceneBuilder.ScenePathArgument, "Assets/Kit.unity" };

            Assert.That(SceneBuilder.ResolveScenePath(args, "-otherScenePath", "Assets/Default.unity"), Is.EqualTo("Assets/Game/Game.unity"));
            Assert.That(SceneBuilder.ResolveScenePath(new[] { "Unity" }, "-otherScenePath", "Assets/Default.unity"), Is.EqualTo("Assets/Default.unity"));
            Assert.That(SceneBuilder.ResolveScenePath(null, "-otherScenePath", "Assets/Default.unity"), Is.EqualTo("Assets/Default.unity"));
            Assert.Throws<ArgumentException>(() => SceneBuilder.ResolveScenePath(new[] { "-otherScenePath", "Other.unity" }, "-otherScenePath", "Assets/Default.unity"));
            Assert.Throws<ArgumentException>(() => SceneBuilder.ResolveScenePath(args, " ", "Assets/Default.unity"));
        }

        [Test]
        public void TheBuilderReadsTheKitJson()
        {
            var content = SceneBuilder.LoadContent();

            Assert.That(content, Is.Not.SameAs(Content.Default), "the Resources files were found and read");
            Assert.That(content.Map.Rooms, Is.Not.Empty);
        }

        [Test]
        public void ThePopulatedSceneHoldsTheLightTheFramedCameraAndTheBootstrap()
        {
            var content = Content.Default;

            var bootstrap = SceneBuilder.PopulateScene(_scene, content);

            var roots = _scene.GetRootGameObjects();
            Assert.That(roots.Select(r => r.name), Is.EqualTo(new[] { SceneBuilder.LightName, SceneBuilder.CameraName, SceneBuilder.BootstrapName }));
            Assert.That(roots[0].GetComponent<Light>().type, Is.EqualTo(LightType.Directional));
            Assert.That(roots[0].transform.forward.z, Is.GreaterThan(0f), "the light shines from the camera's side onto the room");

            var camera = roots[1].GetComponent<Camera>();
            Assert.That(roots[1].CompareTag(SceneBuilder.MainCameraTag), Is.True);
            Assert.That(camera.orthographic, Is.True);
            Assert.That(camera.orthographicSize, Is.EqualTo(content.Spec.CameraHeight / 2f));
            Assert.That(camera.clearFlags, Is.EqualTo(CameraClearFlags.SolidColor));
            Assert.That(camera.backgroundColor, Is.EqualTo(Color.black));

            var game = new Game(content);
            var focus = game.Player.Body.Box.Center;
            var aspect = camera.aspect > 0f ? camera.aspect : 1f;
            var view = new Vector2(content.Spec.CameraHeight * aspect, content.Spec.CameraHeight);
            var center = SideCamera.Center(new Vector2(focus.X, focus.Y), new Vector2(game.Grid.Width, game.Grid.Height), view);
            Assert.That(
                camera.transform.position,
                Is.EqualTo(new Vector3(center.x, center.y, -content.Spec.CameraDistance)),
                "the camera already shows the start room around the player");

            Assert.That(roots[2].GetComponent<Bootstrap>(), Is.SameAs(bootstrap));
            var host = roots[2].GetComponent<GameKit.Runtime.KitHost>();
            Assert.That(host, Is.Not.Null, "the kit host sits beside the bootstrap so a game can set its fields");
            Assert.That(host.IsPrepared, Is.False, "the bootstrap prepares it in Play with the kit controls");
            Assert.That(bootstrap.Camera, Is.SameAs(camera));
            Assert.That(bootstrap.Stage, Is.Null, "the room is made from the content read in Play");
        }

        [Test]
        public void TheBuilderReadsTheGivenFilesAndTheKitJsonForTheRest()
        {
            var rooms = new TextAsset(Resources.Load<TextAsset>(ResourcePaths.RoomsPath).text) { name = "game-rooms" };
            try
            {
                var content = SceneBuilder.LoadContent(ResourcePaths.NewFiles().Set(ResourcePaths.RoomsFile, rooms));

                var kit = SceneBuilder.LoadContent();
                Assert.That(content, Is.Not.SameAs(Content.Default));
                Assert.That(content.Map.Rooms.Select(r => r.Id), Is.EqualTo(kit.Map.Rooms.Select(r => r.Id)));
                Assert.That(content.Spec.RunSpeed, Is.EqualTo(kit.Spec.RunSpeed), "the tuning still comes from the kit");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(rooms);
            }
        }

        [Test]
        public void TheGivenFilesAreKeptOnTheBootstrapForPlay()
        {
            var rooms = new TextAsset(Resources.Load<TextAsset>(ResourcePaths.RoomsPath).text) { name = "game-rooms" };
            var input = new TextAsset(Resources.Load<TextAsset>(ResourcePaths.InputActionsPath).text) { name = "game-input" };
            try
            {
                var files = ResourcePaths.NewFiles().Set(ResourcePaths.RoomsFile, rooms).Set(ResourcePaths.InputActionsFile, input);

                var bootstrap = SceneBuilder.PopulateScene(_scene, SceneBuilder.LoadContent(files), files);

                Assert.That(bootstrap.Files[ResourcePaths.RoomsFile], Is.SameAs(rooms));
                Assert.That(bootstrap.Files[ResourcePaths.InputActionsFile], Is.SameAs(input));
                Assert.That(bootstrap.Files[ResourcePaths.TuningFile], Is.Null, "an empty slot reads the kit file in Play");
                Assert.That(bootstrap.ResolveInputActions(), Is.SameAs(input));
                Assert.That(bootstrap.ReadContent(new List<string>()).Map.Rooms, Is.Not.Empty);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(rooms);
                UnityEngine.Object.DestroyImmediate(input);
            }
        }

        [Test]
        public void RefusesNoFiles()
        {
            Assert.Throws<ArgumentNullException>(() => SceneBuilder.PopulateScene(_scene, Content.Default, null));
            Assert.Throws<ArgumentNullException>(() => SceneBuilder.BuildScene("Assets/Platformer/Scenes/Unused.unity", null));
            Assert.That(_scene.rootCount, Is.Zero);
        }

        [Test]
        public void RefusesANonEmptySceneOrNoContent()
        {
            Assert.Throws<ArgumentNullException>(() => SceneBuilder.PopulateScene(_scene, null));
            Assert.Throws<ArgumentException>(() => SceneBuilder.PopulateScene(default, Content.Default));
            Assert.That(_scene.rootCount, Is.Zero);

            var stray = new GameObject("Stray");
            SceneManager.MoveGameObjectToScene(stray, _scene);

            Assert.Throws<InvalidOperationException>(() => SceneBuilder.PopulateScene(_scene, Content.Default));
            Assert.That(_scene.rootCount, Is.EqualTo(1));
        }
    }
}
