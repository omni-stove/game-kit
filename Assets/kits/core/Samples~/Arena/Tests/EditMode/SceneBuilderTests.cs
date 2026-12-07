using System;
using System.Collections.Generic;
using System.Linq;
using GameKit.Samples.Arena.Core;
using GameKit.Samples.Arena.Editor;
using GameKit.Samples.Arena.Runtime;
using GameKit.Runtime;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using CameraRig = GameKit.Runtime.CameraRig;

namespace GameKit.Samples.Arena.Tests
{
    // シーンを保存する Build はプロジェクトのファイルを書き換えるので、-executeMethod GameKit.Samples.Arena.Editor.SceneBuilder.Build で確かめる。
    public sealed class SceneBuilderTests
    {
        private const string OneStage = "{ \"stages\": [ { \"id\": \"stage.small\", \"nameKey\": \"game.stage.small\", \"width\": 20, \"depth\": 20, "
            + "\"spawns\": [[0, -5], [0, 5]], \"obstacles\": [ { \"center\": [0, 1, 0], \"size\": [2, 2, 2] } ] } ] }";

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
        public void TheMenuAndTheDefaultSceneAreInsideTheImportedSample()
        {
            Assert.That(SceneBuilder.MenuPath, Is.EqualTo("Tools/Game Kit/Arena Sample/Build Scene"));
            Assert.That(SceneBuilder.SampleRoot, Does.StartWith("Assets/"));
            Assert.That(
                SceneBuilder.DefaultScenePath,
                Is.EqualTo(SceneBuilder.SampleRoot + "/" + SceneBuilder.ScenesFolderName + "/" + SceneBuilder.SceneFileName));
            Assert.That(SceneBuilder.DefaultScenePath, Does.Not.Contain("Samples~"), "the sample may be read-only inside the package");
            Assert.That(
                SceneBuilder.ResolveScenePath(new[] { "Unity", "-batchmode", "-executeMethod", "GameKit.Samples.Arena.Editor.SceneBuilder.Build" }),
                Is.EqualTo(SceneBuilder.DefaultScenePath));
            Assert.That(SceneBuilder.ResolveScenePath(null), Is.EqualTo(SceneBuilder.DefaultScenePath));
            Assert.That(typeof(SceneBuilder).FullName, Is.EqualTo("GameKit.Samples.Arena.Editor.SceneBuilder"), "-executeMethod names this type");
            Assert.That(typeof(SceneBuilder).Assembly.GetName().Name, Is.EqualTo(SceneBuilder.AssemblyName));
            Assert.That(typeof(SceneBuilder).GetMethod(nameof(SceneBuilder.Build), Type.EmptyTypes), Is.Not.Null);
            Assert.That(SceneBuilder.SceneKind, Is.EqualTo("arena"), "the errors name the arena scene as before");
        }

        [TestCase("Assets/Samples/Game Kit/0.2.0/Arena/Scripts/Editor/GameKit.Samples.Arena.Editor.asmdef", "Assets/Samples/Game Kit/0.2.0/Arena")]
        [TestCase(@"Assets\Arena\Scripts\Editor\GameKit.Samples.Arena.Editor.asmdef", "Assets/Arena")]
        [TestCase("Packages/com.omnistove.game-kit/Samples~/Arena/Scripts/Editor/GameKit.Samples.Arena.Editor.asmdef", null)]
        [TestCase("Scripts/Editor/GameKit.Samples.Arena.Editor.asmdef", null)]
        [TestCase("", null)]
        [TestCase(null, null)]
        public void TheSampleRootIsTheFolderAboveScriptsUnderAssets(string asmdefPath, string root)
        {
            Assert.That(SceneBuilder.RootOf(asmdefPath), Is.EqualTo(root));
        }

        [Test]
        public void ReadsTheScenePathArgument()
        {
            var args = new[] { "Unity", SceneBuilder.ScenePathArgument, @"Assets\Scenes\Other.unity", "-quit" };

            Assert.That(SceneBuilder.ResolveScenePath(args), Is.EqualTo("Assets/Scenes/Other.unity"));
        }

        private static readonly object[] _malformedArgs =
        {
            new object[] { new[] { "-arenaScenePath" } },
            new object[] { new[] { "-arenaScenePath", "-quit" } },
            new object[] { new[] { "-arenaScenePath", " " } },
            new object[] { new[] { "-arenaScenePath", "Assets/A.unity", "-arenaScenePath", "Assets/B.unity" } },
            new object[] { new[] { "-arenaScenePath", "Arena.unity" } },
        };

        [TestCaseSource(nameof(_malformedArgs))]
        public void RefusesAMalformedScenePathArgument(string[] args)
        {
            Assert.Throws<ArgumentException>(() => SceneBuilder.ResolveScenePath(args));
        }

        [TestCase("")]
        [TestCase("Arena.unity")]
        [TestCase("/Assets/Arena.unity")]
        [TestCase("Assets/Arena.prefab")]
        [TestCase("Assets/../Arena.unity")]
        [TestCase("Assets/./Arena.unity")]
        [TestCase("Assets//Arena.unity")]
        public void RefusesAScenePathOutsideAssets(string path)
        {
            var open = SceneManager.sceneCount;

            Assert.Throws<ArgumentException>(() => SceneBuilder.BuildScene(path));
            Assert.Throws<ArgumentException>(() => SceneBuilder.BuildScene(path, null), "the path is checked before the files");
            Assert.That(SceneManager.sceneCount, Is.EqualTo(open), "no scene is opened for a bad path");
            Assert.That(_scene.IsValid(), Is.True);
        }

        [Test]
        public void ReadsAGameBuildersOwnArgumentAndDefault()
        {
            var args = new[] { "Unity", "-otherScenePath", @"Assets\Game\Game.unity", SceneBuilder.ScenePathArgument, "Assets/Kit.unity" };

            Assert.That(SceneBuilder.ResolveScenePath(args, "-otherScenePath", "Assets/Default.unity"), Is.EqualTo("Assets/Game/Game.unity"));
            Assert.That(SceneBuilder.ResolveScenePath(new[] { "Unity" }, "-otherScenePath", "Assets/Default.unity"), Is.EqualTo("Assets/Default.unity"));
            Assert.Throws<ArgumentException>(() => SceneBuilder.ResolveScenePath(new[] { "-otherScenePath", "Other.unity" }, "-otherScenePath", "Assets/Default.unity"));
            Assert.Throws<ArgumentException>(() => SceneBuilder.ResolveScenePath(args, " ", "Assets/Default.unity"));
        }

        [Test]
        public void TheBuilderReadsTheKitJson()
        {
            var content = SceneBuilder.LoadContent();

            Assert.That(content, Is.Not.SameAs(Content.Default), "the Resources files were found and read");
            Assert.That(content.Stages.Select(s => s.Id), Is.EqualTo(StageSpec.Defaults.Select(s => s.Id)));
        }

        [Test]
        public void ThePopulatedSceneHoldsTheLightTheCameraTheBootstrapTheLoadoutScreenAndTheStage()
        {
            var content = Content.Default;

            var bootstrap = SceneBuilder.PopulateScene(_scene, content);

            var roots = _scene.GetRootGameObjects();
            Assert.That(
                roots.Select(r => r.name),
                Is.EqualTo(new[] { SceneBuilder.LightName, SceneBuilder.CameraName, SceneBuilder.BootstrapName, SceneBuilder.LoadoutName, ArenaStage.StageName }));
            Assert.That(roots[0].GetComponent<Light>().type, Is.EqualTo(LightType.Directional));
            Assert.That(roots[1].CompareTag(SceneBuilder.MainCameraTag), Is.True);
            Assert.That(roots[2].GetComponent<Bootstrap>(), Is.SameAs(bootstrap));
            Assert.That(roots[3].GetComponent<LoadoutScreen>(), Is.Not.Null);

            var stage = roots[4].GetComponent<ArenaStage>();
            Assert.That(bootstrap.Stage, Is.SameAs(stage));
            Assert.That(bootstrap.Camera, Is.SameAs(roots[1].GetComponent<Camera>()));
            var problems = new List<string>();
            var round = bootstrap.ReadTournament(content, problems).Rounds[0];
            var game = bootstrap.CreateGame(content, round, problems);
            Assert.That(game.Stage.Spec.Id, Is.EqualTo(ArenaTournament.Default.Rounds[0].StageId), "the stage of the first round");
            Assert.That(stage.Fits(game), Is.True);
            Assert.That(stage.Fits(new Career(content, ArenaTournament.Default, Holdings.Starter).StartRound(bootstrap.FirstRobotId)), Is.True,
                "the first match of a new save fits the stage in the scene");
            Assert.That(stage.Robots[0].localPosition, Is.EqualTo(game.First().Position.ToUnity()));
            Assert.That(stage.Robots[1].localPosition, Is.EqualTo(game.Second().Position.ToUnity()));

            var camera = roots[1].GetComponent<Camera>();
            var pose = MatchFraming.Frame(game, Career.PlayerRobotId, camera.fieldOfView, MatchFraming.DefaultAspect);
            Assert.That(Vector3.Distance(camera.transform.position, pose.position), Is.LessThan(1e-4f), "the camera starts behind the first robot");
            Assert.That(camera.transform.position.y, Is.GreaterThan(0f), "the camera looks down on the floor");
            var rig = camera.GetComponent<CameraRig>();
            Assert.That(rig, Is.Not.Null, "the core rig moves the camera in Play");
            Assert.That(rig.TargetCamera, Is.SameAs(camera));
            Assert.That(rig.HasTarget, Is.False, "it starts following once a match starts");
        }

        [Test]
        public void TheGivenFilesAreKeptOnTheBootstrapForPlay()
        {
            var stages = new TextAsset(OneStage) { name = "one-stage" };
            var input = new TextAsset(Resources.Load<TextAsset>(ResourcePaths.InputActionsPath).text) { name = "game-input" };
            try
            {
                var files = ResourcePaths.NewFiles().Set(ResourcePaths.StagesFile, stages).Set(ResourcePaths.InputActionsFile, input);

                var bootstrap = SceneBuilder.PopulateScene(_scene, SceneBuilder.LoadContent(files), files);

                Assert.That(bootstrap.Files[ResourcePaths.StagesFile], Is.SameAs(stages));
                Assert.That(bootstrap.Files[ResourcePaths.InputActionsFile], Is.SameAs(input));
                Assert.That(bootstrap.Files[ResourcePaths.TuningFile], Is.Null, "an empty slot reads the kit file in Play");
                Assert.That(bootstrap.ResolveInputActions(), Is.SameAs(input));
                Assert.That(bootstrap.ReadContent(new List<string>()).Stages[0].Id, Is.EqualTo("stage.small"));
                Assert.That(bootstrap.Stage.Obstacles, Has.Count.EqualTo(1), "the stage is built from the given stages, the missing kit stage falls back");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(stages);
                UnityEngine.Object.DestroyImmediate(input);
            }
        }

        [Test]
        public void RefusesNoFiles()
        {
            Assert.Throws<ArgumentNullException>(() => SceneBuilder.PopulateScene(_scene, Content.Default, null));
            Assert.Throws<ArgumentNullException>(() => SceneBuilder.BuildScene("Assets/Arena/Scenes/Unused.unity", null));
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
