using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using GameKit.Runtime;
using NUnit.Framework;
using RailShooter.Core;
using RailShooter.Editor;
using RailShooter.Runtime;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RailShooter.Tests
{
    // シーンを保存する Build はプロジェクトのファイルを書き換えるので、-executeMethod RailShooter.Editor.SceneBuilder.Build で確かめる。
    public sealed class SceneBuilderTests
    {
        private const string ShortPaths = "{ \"paths\": [ { \"id\": \"opening\", \"points\": [[0, 0, 0], [0, 0, 50]], \"speeds\": [25] } ] }";

        private const string OneSpawn = "{ \"stages\": [ { \"id\": \"opening\", \"pathId\": \"opening\", "
            + "\"spawns\": [ { \"at\": 1, \"enemyId\": \"turret\", \"ahead\": 30, \"offset\": [0, 0] } ] } ] }";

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
            Assert.That(SceneBuilder.DefaultScenePath, Does.Not.Contain("kits/railshooter"), "the kit may be read-only under Packages");
            Assert.That(
                SceneBuilder.ResolveScenePath(new[] { "Unity", "-batchmode", "-executeMethod", "RailShooter.Editor.SceneBuilder.Build" }),
                Is.EqualTo(SceneBuilder.DefaultScenePath));
            Assert.That(SceneBuilder.ResolveScenePath(null), Is.EqualTo(SceneBuilder.DefaultScenePath));
        }

        [Test]
        public void ReadsTheScenePathArgument()
        {
            var args = new[] { "Unity", SceneBuilder.ScenePathArgument, @"Assets\Scenes\Other.unity", "-quit" };

            Assert.That(SceneBuilder.ScenePathArgument, Is.EqualTo("-railShooterScenePath"));
            Assert.That(SceneBuilder.ResolveScenePath(args), Is.EqualTo("Assets/Scenes/Other.unity"));
        }

        private static readonly object[] _malformedArgs =
        {
            new object[] { new[] { "-railShooterScenePath" } },
            new object[] { new[] { "-railShooterScenePath", "-quit" } },
            new object[] { new[] { "-railShooterScenePath", " " } },
            new object[] { new[] { "-railShooterScenePath", "Assets/A.unity", "-railShooterScenePath", "Assets/B.unity" } },
            new object[] { new[] { "-railShooterScenePath", "RailShooter.unity" } },
        };

        [TestCaseSource(nameof(_malformedArgs))]
        public void RefusesAMalformedScenePathArgument(string[] args)
        {
            Assert.Throws<ArgumentException>(() => SceneBuilder.ResolveScenePath(args));
        }

        [Test]
        public void TheSceneKindNamesTheRailShooterInTheMessages()
        {
            Assert.That(SceneBuilder.SceneKind, Is.EqualTo("rail shooter"));
        }

        [TestCase("RailShooter.unity")]
        [TestCase("Assets/../RailShooter.unity")]
        public void BuildingRefusesAScenePathOutsideAssets(string path)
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
            var view = SceneBuilder.LoadView(ResourcePaths.NewFiles());

            Assert.That(content.Paths, Is.Not.SameAs(PathCatalog.Default), "the Resources files were found and read");
            Assert.That(content.Stages.Contains(StageCatalog.OpeningId), Is.True);
            Assert.That(view, Is.Not.SameAs(ViewSpec.Default), "the Resources view file was found and read");
        }

        [Test]
        public void ThePopulatedSceneHoldsTheLightTheCameraAndTheBootstrap()
        {
            var content = Content.Default;

            var bootstrap = SceneBuilder.PopulateScene(_scene, content);

            var roots = _scene.GetRootGameObjects();
            Assert.That(roots.Select(r => r.name), Is.EqualTo(new[] { SceneBuilder.LightName, SceneBuilder.CameraName, SceneBuilder.BootstrapName }));
            Assert.That(roots[0].GetComponent<Light>().type, Is.EqualTo(LightType.Directional));
            Assert.That(roots[1].CompareTag(SceneBuilder.MainCameraTag), Is.True);
            Assert.That(roots[2].GetComponent<Bootstrap>(), Is.SameAs(bootstrap));
            Assert.That(roots[2].GetComponent<GameKit.Runtime.KitHost>(), Is.Not.Null, "the sounds, feedback and pause are set up next to the bootstrap");
            Assert.That(roots[2].GetComponent<GameKit.Runtime.KitHost>().IsPrepared, Is.False, "the bootstrap prepares it in Play");
            var camera = roots[1].GetComponent<Camera>();
            Assert.That(bootstrap.Camera, Is.SameAs(camera));
            Assert.That(bootstrap.Stage, Is.Null, "the stage is made from the content read in Play");
            Assert.That(bootstrap.StageId, Is.EqualTo(StageCatalog.OpeningId));
        }

        [Test]
        public void TheCameraStartsBehindTheShipLookingAlongThePath()
        {
            var content = Content.Default;

            var bootstrap = SceneBuilder.PopulateScene(_scene, content);

            var camera = bootstrap.Camera.transform;
            var game = content.NewGame(StageCatalog.OpeningId);
            var toShip = game.ShipPosition.ToUnity() - camera.position;
            Assert.That(Vector3.Dot(toShip, camera.forward), Is.GreaterThan(0f), "the ship is in front of the camera");
            Assert.That(Vector3.Dot(camera.forward, game.Pose.Forward.ToUnity()), Is.GreaterThan(0f), "the camera faces the way the path goes");
        }

        [Test]
        public void TheBuilderReadsTheGivenFilesAndTheKitJsonForTheRest()
        {
            var paths = new TextAsset(ShortPaths) { name = "short-paths" };
            var stages = new TextAsset(OneSpawn) { name = "one-spawn" };
            try
            {
                var content = SceneBuilder.LoadContent(ResourcePaths.NewFiles().Set(ResourcePaths.PathsFile, paths).Set(ResourcePaths.StagesFile, stages));

                Assert.That(content.Paths.Find(StageCatalog.OpeningId).Points, Has.Count.EqualTo(2));
                Assert.That(content.Spec.MoveSpeed, Is.EqualTo(SceneBuilder.LoadContent().Spec.MoveSpeed), "the tuning still comes from the kit");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(paths);
                UnityEngine.Object.DestroyImmediate(stages);
            }
        }

        [Test]
        public void TheGivenFilesAreKeptOnTheBootstrapForPlay()
        {
            var paths = new TextAsset(ShortPaths) { name = "short-paths" };
            var stages = new TextAsset(OneSpawn) { name = "one-spawn" };
            var input = new TextAsset(Resources.Load<TextAsset>(ResourcePaths.InputActionsPath).text) { name = "game-input" };
            try
            {
                var files = ResourcePaths.NewFiles()
                    .Set(ResourcePaths.PathsFile, paths)
                    .Set(ResourcePaths.StagesFile, stages)
                    .Set(ResourcePaths.InputActionsFile, input);

                var bootstrap = SceneBuilder.PopulateScene(_scene, SceneBuilder.LoadContent(files), SceneBuilder.LoadView(files), files);

                Assert.That(bootstrap.Files[ResourcePaths.PathsFile], Is.SameAs(paths));
                Assert.That(bootstrap.Files[ResourcePaths.StagesFile], Is.SameAs(stages));
                Assert.That(bootstrap.Files[ResourcePaths.InputActionsFile], Is.SameAs(input));
                Assert.That(bootstrap.Files[ResourcePaths.TuningFile], Is.Null, "an empty slot reads the kit file in Play");
                Assert.That(bootstrap.ResolveInputActions(), Is.SameAs(input));
                Assert.That(bootstrap.ReadContent(new List<string>()).Stages.Find(StageCatalog.OpeningId).Spawns, Has.Count.EqualTo(1));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(paths);
                UnityEngine.Object.DestroyImmediate(stages);
                UnityEngine.Object.DestroyImmediate(input);
            }
        }

        [Test]
        public void AStageMissingFromTheJsonPlacesTheCameraAtTheFirstStageAndSaysSo()
        {
            var stages = new TextAsset(OneSpawn.Replace("\"id\": \"opening\", \"pathId\"", "\"id\": \"other\", \"pathId\"")) { name = "other-stage" };
            var paths = new TextAsset(ShortPaths) { name = "short-paths" };
            try
            {
                var files = ResourcePaths.NewFiles().Set(ResourcePaths.PathsFile, paths).Set(ResourcePaths.StagesFile, stages);
                var content = SceneBuilder.LoadContent(files);
                LogAssert.Expect(LogType.Error, new Regex(Regex.Escape(Log.Tag) + " no stage '" + StageCatalog.OpeningId + "'"));

                var bootstrap = SceneBuilder.PopulateScene(_scene, content, ViewSpec.Default, files);

                var game = content.NewGame("other");
                var toShip = game.ShipPosition.ToUnity() - bootstrap.Camera.transform.position;
                Assert.That(Vector3.Dot(toShip, bootstrap.Camera.transform.forward), Is.GreaterThan(0f));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(stages);
                UnityEngine.Object.DestroyImmediate(paths);
            }
        }

        [Test]
        public void AGivenStageIdIsKeptOnTheBootstrapAndPlacesTheCameraWithoutComplaint()
        {
            var stages = new TextAsset(OneSpawn.Replace("\"id\": \"opening\", \"pathId\"", "\"id\": \"other\", \"pathId\"")) { name = "other-stage" };
            var paths = new TextAsset(ShortPaths) { name = "short-paths" };
            try
            {
                var files = ResourcePaths.NewFiles().Set(ResourcePaths.PathsFile, paths).Set(ResourcePaths.StagesFile, stages);
                var content = SceneBuilder.LoadContent(files);

                var bootstrap = SceneBuilder.PopulateScene(_scene, content, ViewSpec.Default, files, " other ");

                LogAssert.NoUnexpectedReceived();
                Assert.That(bootstrap.StageId, Is.EqualTo("other"));
                var problems = new List<string>();
                Assert.That(Bootstrap.PickStage(bootstrap.ReadContent(problems), bootstrap.StageId, problems).Id, Is.EqualTo("other"));
                Assert.That(problems, Is.Empty, "Play flies the given stage without saying it is missing");
                var game = content.NewGame("other");
                var toShip = game.ShipPosition.ToUnity() - bootstrap.Camera.transform.position;
                Assert.That(Vector3.Dot(toShip, bootstrap.Camera.transform.forward), Is.GreaterThan(0f));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(stages);
                UnityEngine.Object.DestroyImmediate(paths);
            }
        }

        [Test]
        public void RefusesNoFilesOrNoView()
        {
            Assert.Throws<ArgumentNullException>(() => SceneBuilder.PopulateScene(_scene, Content.Default, ViewSpec.Default, null));
            Assert.Throws<ArgumentNullException>(() => SceneBuilder.PopulateScene(_scene, Content.Default, null, ResourcePaths.NewFiles()));
            Assert.Throws<ArgumentNullException>(() => SceneBuilder.BuildScene("Assets/RailShooter/Scenes/Unused.unity", null));
            Assert.Throws<ArgumentException>(() => SceneBuilder.PopulateScene(_scene, Content.Default, ViewSpec.Default, ResourcePaths.NewFiles(), " "));
            Assert.Throws<ArgumentException>(() => SceneBuilder.BuildScene("Assets/RailShooter/Scenes/Unused.unity", ResourcePaths.NewFiles(), null));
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
