using System;
using System.Linq;
using NUnit.Framework;
using TopDown.Core;
using TopDown.Editor;
using TopDown.Runtime;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TopDown.Tests
{
    // シーンを保存する Build はプロジェクトのファイルを書き換えるので、-executeMethod TopDown.Editor.TopDownSceneBuilder.Build で確かめる。
    public sealed class TopDownSceneBuilderTests
    {
        private const string OneRoom = "{ \"playerSpawn\": [0, -3], \"rooms\": [ { \"id\": \"only\", \"width\": 10, \"length\": 10, "
            + "\"enemies\": [ { \"kind\": \"grunt\", \"position\": [0, 3] } ] } ] }";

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
            Assert.That(TopDownSceneBuilder.DefaultScenePath, Does.StartWith("Assets/"));
            Assert.That(TopDownSceneBuilder.DefaultScenePath, Does.Not.Contain("kits/topdown"), "the kit may be read-only under Packages");
            Assert.That(
                TopDownSceneBuilder.ResolveScenePath(new[] { "Unity", "-batchmode", "-executeMethod", "TopDown.Editor.TopDownSceneBuilder.Build" }),
                Is.EqualTo(TopDownSceneBuilder.DefaultScenePath));
            Assert.That(TopDownSceneBuilder.ResolveScenePath(null), Is.EqualTo(TopDownSceneBuilder.DefaultScenePath));
        }

        [Test]
        public void ReadsTheScenePathArgument()
        {
            var args = new[] { "Unity", TopDownSceneBuilder.ScenePathArgument, @"Assets\Scenes\Other.unity", "-quit" };

            Assert.That(TopDownSceneBuilder.ResolveScenePath(args), Is.EqualTo("Assets/Scenes/Other.unity"));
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
            Assert.Throws<ArgumentException>(() => TopDownSceneBuilder.ResolveScenePath(args));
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
            Assert.Throws<ArgumentException>(() => TopDownSceneBuilder.ValidateScenePath(path));
        }

        [Test]
        public void TheBuilderReadsTheKitJson()
        {
            var content = TopDownSceneBuilder.LoadContent();

            Assert.That(content, Is.Not.SameAs(TopDownContent.Default), "the Resources files were found and read");
            Assert.That(content.Layout.Rooms.Count, Is.EqualTo(TopDownLayoutSpec.Default.Rooms.Count));
        }

        [Test]
        public void ThePopulatedSceneHoldsTheLightTheCameraTheBootstrapAndTheStage()
        {
            var content = TopDownContent.Default;

            var bootstrap = TopDownSceneBuilder.PopulateScene(_scene, content);

            var roots = _scene.GetRootGameObjects();
            Assert.That(
                roots.Select(r => r.name),
                Is.EqualTo(new[] { TopDownSceneBuilder.LightName, TopDownSceneBuilder.CameraName, TopDownSceneBuilder.BootstrapName, TopDownStage.StageName }));
            Assert.That(roots[0].GetComponent<Light>().type, Is.EqualTo(LightType.Directional));
            Assert.That(roots[1].CompareTag(TopDownSceneBuilder.MainCameraTag), Is.True);
            Assert.That(roots[1].transform.position.y, Is.GreaterThan(5f), "the camera looks down from above");
            Assert.That(roots[2].GetComponent<TopDownBootstrap>(), Is.SameAs(bootstrap));

            var stage = roots[3].GetComponent<TopDownStage>();
            Assert.That(bootstrap.Stage, Is.SameAs(stage));
            Assert.That(bootstrap.Camera, Is.SameAs(roots[1].GetComponent<Camera>()));
            var game = new TopDownGame(content);
            Assert.That(stage.Fits(game), Is.True);
            Assert.That(stage.Floors, Has.Count.EqualTo(game.Arena.Floors.Count));
            Assert.That(stage.Walls, Has.Count.EqualTo(game.Arena.Walls.Count));
            Assert.That(stage.Doors, Has.Count.EqualTo(game.Arena.Doors.Count));
            Assert.That(stage.Enemies, Has.Count.EqualTo(content.Layout.EnemyCount));
            Assert.That(stage.Player.localPosition, Is.EqualTo(TopDownStage.ToUnity(game.Player.Position)));
        }

        [Test]
        public void ReadsAGameBuildersOwnArgumentAndDefault()
        {
            var args = new[] { "Unity", "-otherScenePath", @"Assets\Game\Game.unity", TopDownSceneBuilder.ScenePathArgument, "Assets/Kit.unity" };

            Assert.That(TopDownSceneBuilder.ResolveScenePath(args, "-otherScenePath", "Assets/Default.unity"), Is.EqualTo("Assets/Game/Game.unity"));
            Assert.That(TopDownSceneBuilder.ResolveScenePath(new[] { "Unity" }, "-otherScenePath", "Assets/Default.unity"), Is.EqualTo("Assets/Default.unity"));
            Assert.That(TopDownSceneBuilder.ResolveScenePath(null, "-otherScenePath", "Assets/Default.unity"), Is.EqualTo("Assets/Default.unity"));
            Assert.Throws<ArgumentException>(() => TopDownSceneBuilder.ResolveScenePath(new[] { "-otherScenePath", "Other.unity" }, "-otherScenePath", "Assets/Default.unity"));
            Assert.Throws<ArgumentException>(() => TopDownSceneBuilder.ResolveScenePath(args, " ", "Assets/Default.unity"));
        }

        [Test]
        public void TheBuilderReadsTheGivenFilesAndTheKitJsonForTheRest()
        {
            var rooms = new TextAsset(OneRoom) { name = "one-room" };
            try
            {
                var content = TopDownSceneBuilder.LoadContent(new TopDownFiles { Rooms = rooms });

                Assert.That(content.Layout.Rooms.Select(r => r.Id), Is.EqualTo(new[] { "only" }));
                Assert.That(content.Spec.MoveSpeed, Is.EqualTo(TopDownSceneBuilder.LoadContent().Spec.MoveSpeed), "the tuning still comes from the kit");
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
            var input = new TextAsset(Resources.Load<TextAsset>(TopDownResources.InputActionsPath).text) { name = "game-input" };
            try
            {
                var files = new TopDownFiles { Rooms = rooms, InputActions = input };

                var bootstrap = TopDownSceneBuilder.PopulateScene(_scene, TopDownSceneBuilder.LoadContent(files), files);

                Assert.That(bootstrap.Files.Rooms, Is.SameAs(rooms));
                Assert.That(bootstrap.Files.InputActions, Is.SameAs(input));
                Assert.That(bootstrap.Files.Tuning, Is.Null, "an empty slot reads the kit file in Play");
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
            Assert.Throws<ArgumentNullException>(() => TopDownSceneBuilder.PopulateScene(_scene, TopDownContent.Default, null));
            Assert.Throws<ArgumentNullException>(() => TopDownSceneBuilder.BuildScene("Assets/TopDown/Scenes/Unused.unity", null));
            Assert.That(_scene.rootCount, Is.Zero);
        }

        [Test]
        public void RefusesANonEmptySceneOrNoContent()
        {
            Assert.Throws<ArgumentNullException>(() => TopDownSceneBuilder.PopulateScene(_scene, null));
            Assert.Throws<ArgumentException>(() => TopDownSceneBuilder.PopulateScene(default, TopDownContent.Default));
            Assert.That(_scene.rootCount, Is.Zero);

            var stray = new GameObject("Stray");
            SceneManager.MoveGameObjectToScene(stray, _scene);

            Assert.Throws<InvalidOperationException>(() => TopDownSceneBuilder.PopulateScene(_scene, TopDownContent.Default));
            Assert.That(_scene.rootCount, Is.EqualTo(1));
        }
    }
}
