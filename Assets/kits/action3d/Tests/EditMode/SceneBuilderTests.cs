using System;
using System.Collections.Generic;
using System.Linq;
using Action3D.Core;
using Action3D.Editor;
using Action3D.Runtime;
using GameKit.Runtime;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Action3D.Tests
{
    // シーンを保存する Build はプロジェクトのファイルを書き換えるので、-executeMethod Action3D.Editor.SceneBuilder.Build で確かめる。
    public sealed class SceneBuilderTests
    {
        private const string OneStage = "{ \"hub\": \"only\", \"stages\": [ { \"id\": \"only\", \"start\": [10, 0, 20], "
            + "\"blocks\": [ { \"min\": [0, -1, 10], \"max\": [20, 0, 30] } ], \"stars\": [ { \"id\": \"only.star\", \"at\": [13, 1, 23] } ] } ] }";

        private const string FarCamera = "{ \"distance\": 12 }";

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
            Assert.That(SceneBuilder.DefaultScenePath, Does.Not.Contain("kits/action3d"), "the kit may be read-only under Packages");
            Assert.That(
                SceneBuilder.ResolveScenePath(new[] { "Unity", "-batchmode", "-executeMethod", "Action3D.Editor.SceneBuilder.Build" }),
                Is.EqualTo(SceneBuilder.DefaultScenePath));
            Assert.That(SceneBuilder.ResolveScenePath(null), Is.EqualTo(SceneBuilder.DefaultScenePath));
        }

        [Test]
        public void ReadsTheScenePathArgument()
        {
            var args = new[] { "Unity", SceneBuilder.ScenePathArgument, @"Assets\Scenes\Other.unity", "-quit" };

            Assert.That(SceneBuilder.ScenePathArgument, Is.EqualTo("-action3dScenePath"));
            Assert.That(SceneBuilder.ResolveScenePath(args), Is.EqualTo("Assets/Scenes/Other.unity"));
        }

        private static readonly object[] _malformedArgs =
        {
            new object[] { new[] { "-action3dScenePath" } },
            new object[] { new[] { "-action3dScenePath", "-quit" } },
            new object[] { new[] { "-action3dScenePath", " " } },
            new object[] { new[] { "-action3dScenePath", "Assets/A.unity", "-action3dScenePath", "Assets/B.unity" } },
            new object[] { new[] { "-action3dScenePath", "Action3D.unity" } },
        };

        [TestCaseSource(nameof(_malformedArgs))]
        public void RefusesAMalformedScenePathArgument(string[] args)
        {
            Assert.Throws<ArgumentException>(() => SceneBuilder.ResolveScenePath(args));
        }

        [TestCase("")]
        [TestCase("Action3D.unity")]
        [TestCase("/Assets/Action3D.unity")]
        [TestCase("Assets/Action3D.prefab")]
        [TestCase("Assets/../Action3D.unity")]
        [TestCase("Assets/./Action3D.unity")]
        [TestCase("Assets//Action3D.unity")]
        public void BuildingRefusesAScenePathOutsideAssetsBeforeOpeningAScene(string path)
        {
            Assert.Throws<ArgumentException>(() => SceneBuilder.BuildScene(path, ResourcePaths.NewFiles()));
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
            var orbit = SceneBuilder.LoadOrbit(ResourcePaths.NewFiles());

            Assert.That(content.World.Hub.Id, Is.EqualTo(WorldSpec.HubId));
            Assert.That(content.World.Stages.Count, Is.EqualTo(4), "stages.json has the hub, meadow, cavern and tower");
            Assert.That(orbit, Is.Not.SameAs(OrbitSpec.Default), "the Resources camera file was found and read");
        }

        [Test]
        public void ThePopulatedSceneHoldsTheLightTheCameraAndTheBootstrap()
        {
            var bootstrap = SceneBuilder.PopulateScene(_scene, Content.Default);

            var roots = _scene.GetRootGameObjects();
            Assert.That(roots.Select(r => r.name), Is.EqualTo(new[] { SceneBuilder.LightName, SceneBuilder.CameraName, SceneBuilder.BootstrapName }));
            Assert.That(roots[0].GetComponent<Light>().type, Is.EqualTo(LightType.Directional));
            Assert.That(roots[1].CompareTag(SceneBuilder.MainCameraTag), Is.True);
            Assert.That(roots[2].GetComponent<Bootstrap>(), Is.SameAs(bootstrap));
            Assert.That(bootstrap.Camera, Is.SameAs(roots[1].GetComponent<Camera>()));
            Assert.That(bootstrap.View, Is.Null, "the stage is made from the content read in Play");
            Assert.That(bootstrap.Game, Is.Null, "the game starts in Play");
        }

        [Test]
        public void TheCameraStartsBehindAndAboveThePlayerInTheHubLookingAtIt()
        {
            var content = Content.Default;

            var bootstrap = SceneBuilder.PopulateScene(_scene, content);

            var camera = bootstrap.Camera.transform;
            var start = content.World.Hub.Start.ToUnity();
            var toPlayer = start - camera.position;
            Assert.That(camera.position.y, Is.GreaterThan(start.y), "the camera looks down at the player");
            Assert.That(Vector3.Dot(toPlayer, camera.forward), Is.GreaterThan(0f), "the player is in front of the camera");
            Assert.That(Vector3.Dot(camera.forward, Player.Direction(0f).ToUnity()), Is.GreaterThan(0f), "the camera faces the way the player faces");
        }

        [Test]
        public void TheCameraIsPlacedByTheGivenOrbitAndStages()
        {
            var stages = new TextAsset(OneStage) { name = "one-stage" };
            var camera = new TextAsset(FarCamera) { name = "far-camera" };
            try
            {
                var files = ResourcePaths.NewFiles().Set(ResourcePaths.StagesFile, stages).Set(ResourcePaths.CameraFile, camera);
                var content = SceneBuilder.LoadContent(files);
                var orbit = SceneBuilder.LoadOrbit(files);

                var bootstrap = SceneBuilder.PopulateScene(_scene, content, orbit, files);

                var focus = new Orbit(orbit).Focus(content.World.Hub.Start).ToUnity();
                Assert.That(orbit.Distance, Is.EqualTo(12f));
                Assert.That(Vector3.Distance(bootstrap.Camera.transform.position, focus), Is.EqualTo(12f).Within(1e-3f), "nothing stands between the focus and the camera");
                Assert.That(Vector3.Distance(focus, new Vector3(10f, focus.y, 20f)), Is.LessThan(1e-3f), "the focus is over the hub start of the given stages");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(stages);
                UnityEngine.Object.DestroyImmediate(camera);
            }
        }

        [Test]
        public void TheGivenFilesAreKeptOnTheBootstrapForPlay()
        {
            var stages = new TextAsset(OneStage) { name = "one-stage" };
            var camera = new TextAsset(FarCamera) { name = "far-camera" };
            var input = new TextAsset(Resources.Load<TextAsset>(ResourcePaths.InputActionsPath).text) { name = "game-input" };
            try
            {
                var files = ResourcePaths.NewFiles()
                    .Set(ResourcePaths.StagesFile, stages)
                    .Set(ResourcePaths.CameraFile, camera)
                    .Set(ResourcePaths.InputActionsFile, input);

                var bootstrap = SceneBuilder.PopulateScene(_scene, SceneBuilder.LoadContent(files), SceneBuilder.LoadOrbit(files), files);

                Assert.That(bootstrap.Files[ResourcePaths.StagesFile], Is.SameAs(stages));
                Assert.That(bootstrap.Files[ResourcePaths.CameraFile], Is.SameAs(camera));
                Assert.That(bootstrap.Files[ResourcePaths.InputActionsFile], Is.SameAs(input));
                Assert.That(bootstrap.Files[ResourcePaths.TuningFile], Is.Null, "an empty slot reads the kit file in Play");
                Assert.That(bootstrap.ResolveInputActions(), Is.SameAs(input));
                Assert.That(bootstrap.ReadContent(new List<string>()).World.Hub.Id, Is.EqualTo("only"));
                Assert.That(bootstrap.ReadOrbit(new List<string>()).Distance, Is.EqualTo(12f));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(stages);
                UnityEngine.Object.DestroyImmediate(camera);
                UnityEngine.Object.DestroyImmediate(input);
            }
        }

        [Test]
        public void RefusesNoFilesOrNoOrbit()
        {
            Assert.Throws<ArgumentNullException>(() => SceneBuilder.PopulateScene(_scene, Content.Default, OrbitSpec.Default, null));
            Assert.Throws<ArgumentNullException>(() => SceneBuilder.PopulateScene(_scene, Content.Default, null, ResourcePaths.NewFiles()));
            Assert.Throws<ArgumentNullException>(() => SceneBuilder.BuildScene("Assets/Action3D/Scenes/Unused.unity", null));
            Assert.That(_scene.rootCount, Is.Zero);
        }

        [Test]
        public void TheKitSceneUsesTheKitSaveSlot()
        {
            var bootstrap = SceneBuilder.PopulateScene(_scene, Content.Default, OrbitSpec.Default, ResourcePaths.NewFiles());

            Assert.That(bootstrap.SaveSlot, Is.EqualTo(Game.DefaultSaveSlot));
        }

        [Test]
        public void AGameSceneKeepsItsOwnSaveSlot()
        {
            var bootstrap = SceneBuilder.PopulateScene(_scene, Content.Default, OrbitSpec.Default, ResourcePaths.NewFiles(), "other-game");

            Assert.That(bootstrap.SaveSlot, Is.EqualTo("other-game"));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        public void RefusesABlankSaveSlotBeforeTouchingTheScene(string slot)
        {
            Assert.Throws<ArgumentException>(() => SceneBuilder.PopulateScene(_scene, Content.Default, OrbitSpec.Default, ResourcePaths.NewFiles(), slot));
            Assert.Throws<ArgumentException>(() => SceneBuilder.BuildScene("Assets/Action3D/Scenes/Unused.unity", ResourcePaths.NewFiles(), slot));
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
