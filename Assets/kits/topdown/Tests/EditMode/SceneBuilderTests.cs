using System;
using System.Linq;
using GameKit.Runtime;
using NUnit.Framework;
using TopDown.Core;
using TopDown.Editor;
using TopDown.Runtime;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TopDown.Tests
{
    // シーンを保存する Build はプロジェクトのファイルを書き換えるので、-executeMethod TopDown.Editor.SceneBuilder.Build で確かめる。
    public sealed class SceneBuilderTests
    {
        private const string OneRoom = "{ \"playerSpawn\": [0, -3], \"rooms\": [ { \"id\": \"only\", \"width\": 10, \"length\": 10, "
            + "\"enemies\": [ { \"kind\": \"grunt\", \"position\": [0, 3] } ] } ] }";

        private static readonly string[] _notTheKitFiles = { ResourcePaths.TuningFile, ResourcePaths.RoomsFile };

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
            Assert.That(SceneBuilder.DefaultScenePath, Does.StartWith("Assets/"));
            Assert.That(SceneBuilder.DefaultScenePath, Does.Not.Contain("kits/topdown"), "the kit may be read-only under Packages");
            Assert.That(
                SceneBuilder.ResolveScenePath(new[] { "Unity", "-batchmode", "-executeMethod", "TopDown.Editor.SceneBuilder.Build" }),
                Is.EqualTo(SceneBuilder.DefaultScenePath));
            Assert.That(SceneBuilder.ResolveScenePath(null), Is.EqualTo(SceneBuilder.DefaultScenePath));
        }

        [Test]
        public void ReadsTheScenePathArgument()
        {
            var args = new[] { "Unity", SceneBuilder.ScenePathArgument, @"Assets\Scenes\Other.unity", "-quit" };

            Assert.That(SceneBuilder.ResolveScenePath(args), Is.EqualTo("Assets/Scenes/Other.unity"));
        }

        private static readonly object[] _malformedArgs =
        {
            new object[] { new[] { "-topDownScenePath" } },
            new object[] { new[] { "-topDownScenePath", "-quit" } },
            new object[] { new[] { "-topDownScenePath", " " } },
            new object[] { new[] { "-topDownScenePath", "Assets/A.unity", "-topDownScenePath", "Assets/B.unity" } },
            new object[] { new[] { "-topDownScenePath", "TopDown.unity" } },
        };

        [TestCaseSource(nameof(_malformedArgs))]
        public void RefusesAMalformedScenePathArgument(string[] args)
        {
            Assert.Throws<ArgumentException>(() => SceneBuilder.ResolveScenePath(args));
        }

        [TestCase("")]
        [TestCase("TopDown.unity")]
        [TestCase("/Assets/TopDown.unity")]
        [TestCase("Assets/TopDown.prefab")]
        [TestCase("Assets/../TopDown.unity")]
        [TestCase("Assets/./TopDown.unity")]
        [TestCase("Assets//TopDown.unity")]
        public void RefusesAScenePathOutsideAssets(string path)
        {
            Assert.Throws<ArgumentException>(() => SceneBuilder.BuildScene(path));
            Assert.Throws<ArgumentException>(() => SceneBuilder.BuildScene(path, null), "the path is checked before the files");
        }

        [Test]
        public void TheBuilderReadsTheKitJson()
        {
            var content = SceneBuilder.LoadContent();

            Assert.That(content, Is.Not.SameAs(Content.Default), "the Resources files were found and read");
            Assert.That(content.Layout.Rooms.Count, Is.EqualTo(LayoutSpec.Default.Rooms.Count));
        }

        [Test]
        public void ThePopulatedSceneHoldsTheLightTheCameraTheBootstrapAndTheStage()
        {
            var content = Content.Default;

            var bootstrap = SceneBuilder.PopulateScene(_scene, content);

            var roots = _scene.GetRootGameObjects();
            Assert.That(
                roots.Select(r => r.name),
                Is.EqualTo(new[] { SceneBuilder.LightName, SceneBuilder.CameraName, SceneBuilder.BootstrapName, ArenaStage.StageName }));
            Assert.That(roots[0].GetComponent<Light>().type, Is.EqualTo(LightType.Directional));
            Assert.That(roots[1].CompareTag(SceneBuilder.MainCameraTag), Is.True);
            Assert.That(roots[1].GetComponent<AudioListener>(), Is.Not.Null, "the sounds and the music are heard from the camera");
            Assert.That(roots[1].transform.position.y, Is.GreaterThan(5f), "the camera looks down from above");
            Assert.That(roots[2].GetComponent<Bootstrap>(), Is.SameAs(bootstrap));

            var stage = roots[3].GetComponent<ArenaStage>();
            Assert.That(bootstrap.Stage, Is.SameAs(stage));
            Assert.That(bootstrap.Camera, Is.SameAs(roots[1].GetComponent<Camera>()));
            var game = new Game(content);
            Assert.That(stage.Fits(game), Is.True);
            Assert.That(stage.Floors, Has.Count.EqualTo(game.Arena.Floors.Count));
            Assert.That(stage.Walls, Has.Count.EqualTo(game.Arena.Walls.Count));
            Assert.That(stage.Doors, Has.Count.EqualTo(game.Arena.Doors.Count));
            Assert.That(stage.Enemies, Has.Count.EqualTo(content.Layout.EnemyCount));
            Assert.That(stage.Player.localPosition, Is.EqualTo(game.Player.Position.ToUnity()));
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
        public void TheBuilderReadsTheGivenFilesAndTheKitJsonForTheRest()
        {
            var rooms = new TextAsset(OneRoom) { name = "one-room" };
            try
            {
                var content = SceneBuilder.LoadContent(ResourcePaths.NewFiles().Set(ResourcePaths.RoomsFile, rooms));

                Assert.That(content.Layout.Rooms.Select(r => r.Id), Is.EqualTo(new[] { "only" }));
                Assert.That(content.Spec.MoveSpeed, Is.EqualTo(SceneBuilder.LoadContent().Spec.MoveSpeed), "the tuning still comes from the kit");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(rooms);
            }
        }

        [Test]
        public void TheGivenFilesAreKeptOnTheBootstrapForPlay()
        {
            var rooms = new TextAsset(OneRoom) { name = "one-room" };
            var input = new TextAsset(Resources.Load<TextAsset>(ResourcePaths.InputActionsPath).text) { name = "game-input" };
            try
            {
                var files = ResourcePaths.NewFiles().Set(ResourcePaths.RoomsFile, rooms).Set(ResourcePaths.InputActionsFile, input);

                var bootstrap = SceneBuilder.PopulateScene(_scene, SceneBuilder.LoadContent(files), files);

                Assert.That(bootstrap.Files[ResourcePaths.RoomsFile], Is.SameAs(rooms));
                Assert.That(bootstrap.Files[ResourcePaths.InputActionsFile], Is.SameAs(input));
                Assert.That(bootstrap.Files[ResourcePaths.TuningFile], Is.Null, "an empty slot reads the kit file in Play");
                Assert.That(bootstrap.ResolveInputActions(), Is.SameAs(input));
                Assert.That(bootstrap.ReadContent(new System.Collections.Generic.List<string>()).Layout.Rooms[0].Id, Is.EqualTo("only"));
                Assert.That(bootstrap.Stage.Enemies, Has.Count.EqualTo(1), "the stage is built from the given rooms");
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
            Assert.Throws<ArgumentNullException>(() => SceneBuilder.BuildScene("Assets/TopDown/Scenes/Unused.unity", null));
            Assert.That(_scene.rootCount, Is.Zero);
        }

        [Test]
        public void RefusesFilesWithoutTheKitFileNamesBeforeBuildingAnything()
        {
            var other = new DataFileSet(_notTheKitFiles);

            Assert.Throws<ArgumentException>(() => SceneBuilder.PopulateScene(_scene, Content.Default, other));
            Assert.Throws<ArgumentException>(() => SceneBuilder.BuildScene("Assets/TopDown/Scenes/Unused.unity", other));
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
