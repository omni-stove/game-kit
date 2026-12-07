using System;
using System.Collections.Generic;
using System.Linq;
using Brawler.Core;
using Brawler.Editor;
using Brawler.Runtime;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Brawler.Tests
{
    // シーンを保存する Build はプロジェクトのファイルを書き換えるので、-executeMethod Brawler.Editor.SceneBuilder.Build で確かめる。
    public sealed class SceneBuilderTests
    {
        private const string TwoStages = "{ \"lives\": 2, \"items\": [], \"stages\": [ "
            + "{ \"id\": \"alley\", \"sections\": [ { \"id\": \"a\", \"right\": 10, \"waves\": [ { \"enemies\": [ { \"enemy\": \"boss\", \"x\": 8, \"z\": 1, \"boss\": true } ] } ] } ] }, "
            + "{ \"id\": \"pier\", \"sections\": [ { \"id\": \"dock\", \"right\": 10, \"waves\": [ { \"enemies\": [ { \"enemy\": \"boss\", \"x\": 8, \"z\": 1, \"boss\": true } ] } ] } ] } ] }";

        private const string HighView = "{ \"cameraHeight\": 9, \"fieldOfView\": 50 }";

        private readonly List<Object> _made = new List<Object>();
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

            foreach (var made in _made)
            {
                if (made != null)
                {
                    Object.DestroyImmediate(made);
                }
            }

            _made.Clear();
        }

        [Test]
        public void TheDefaultSceneIsOutsideTheKit()
        {
            Assert.That(SceneBuilder.DefaultScenePath, Does.StartWith("Assets/"));
            Assert.That(SceneBuilder.DefaultScenePath, Does.Not.Contain("kits/brawler"), "the kit may be read-only under Packages");
            Assert.That(
                SceneBuilder.ResolveScenePath(new[] { "Unity", "-batchmode", "-executeMethod", "Brawler.Editor.SceneBuilder.Build" }),
                Is.EqualTo(SceneBuilder.DefaultScenePath));
            Assert.That(SceneBuilder.ResolveScenePath(null), Is.EqualTo(SceneBuilder.DefaultScenePath));
        }

        [Test]
        public void ReadsTheScenePathArgument()
        {
            var args = new[] { "Unity", "-brawlerScenePath", @"Assets\Scenes\Other.unity", "-quit" };

            Assert.That(SceneBuilder.ScenePathArgument, Is.EqualTo("-brawlerScenePath"));
            Assert.That(SceneBuilder.ResolveScenePath(args), Is.EqualTo("Assets/Scenes/Other.unity"));
        }

        private static readonly object[] _malformedArgs =
        {
            new object[] { new[] { "-brawlerScenePath" } },
            new object[] { new[] { "-brawlerScenePath", "-quit" } },
            new object[] { new[] { "-brawlerScenePath", " " } },
            new object[] { new[] { "-brawlerScenePath", "Assets/A.unity", "-brawlerScenePath", "Assets/B.unity" } },
            new object[] { new[] { "-brawlerScenePath", "Brawler.unity" } },
        };

        [TestCaseSource(nameof(_malformedArgs))]
        public void RefusesAMalformedScenePathArgument(string[] args)
        {
            Assert.Throws<ArgumentException>(() => SceneBuilder.ResolveScenePath(args));
        }

        [TestCase("")]
        [TestCase("Brawler.unity")]
        [TestCase("/Assets/Brawler.unity")]
        [TestCase("Assets/Brawler.prefab")]
        [TestCase("Assets/../Brawler.unity")]
        [TestCase("Assets/./Brawler.unity")]
        [TestCase("Assets//Brawler.unity")]
        public void RefusesToBuildAtAScenePathOutsideAssets(string path)
        {
            // 保存先は組み始める前に確かめるので、開いているシーンを閉じずに断る。
            Assert.Throws<ArgumentException>(() => SceneBuilder.BuildScene(path, ResourcePaths.NewFiles()));
            Assert.That(_scene.isLoaded, Is.True);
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
            Assert.That(content.Stages.Stages[0].Id, Is.EqualTo("street"));
            Assert.That(SceneBuilder.LoadView(ResourcePaths.NewFiles()).FieldOfView, Is.EqualTo(Bootstrap.LoadView(ResourcePaths.NewFiles(), new List<string>()).FieldOfView));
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
            Assert.That(bootstrap.Camera, Is.SameAs(roots[1].GetComponent<Camera>()));
            Assert.That(bootstrap.Stage, Is.Null, "the stage is made in Play from the JSON read then");
            Assert.That(bootstrap.StageId, Is.Empty, "the first stage is played");
            Assert.That(bootstrap.Files.Names.Select(name => bootstrap.Files[name]), Has.All.Null, "empty slots read the kit files in Play");
        }

        [Test]
        public void TheCameraIsFramedAsTheFirstFrameOfPlay()
        {
            var content = Content.Default;
            var view = ViewSpec.Default;

            var bootstrap = SceneBuilder.PopulateScene(_scene, content, view, ResourcePaths.NewFiles(), null);

            var camera = bootstrap.Camera;
            var x = SceneBuilder.StartCameraX(content, content.Stages.Stages[0].Id, view);
            Assert.That(camera.orthographic, Is.False);
            Assert.That(camera.fieldOfView, Is.EqualTo(view.FieldOfView));
            Assert.That(camera.transform.position.x, Is.EqualTo(x).Within(1e-4f));
            Assert.That(camera.transform.position.y, Is.EqualTo(view.CameraHeight).Within(1e-4f));
            Assert.That(camera.transform.position.z, Is.LessThan(content.Tuning.LaneDepth / 2f), "the camera stands in front of the lane");
            Assert.That(camera.transform.forward.z, Is.GreaterThan(0f), "and looks into it");
        }

        [Test]
        public void TheGivenFilesAndStageAreKeptOnTheBootstrapForPlay()
        {
            var stages = Text("two-stages", TwoStages);
            var view = Text("high-view", HighView);
            var input = Text("game-input", Resources.Load<TextAsset>(ResourcePaths.InputActionsPath).text);
            var files = ResourcePaths.NewFiles()
                .Set(ResourcePaths.StagesFile, stages)
                .Set(ResourcePaths.ViewFile, view)
                .Set(ResourcePaths.InputActionsFile, input);

            var content = SceneBuilder.LoadContent(files);
            var bootstrap = SceneBuilder.PopulateScene(_scene, content, SceneBuilder.LoadView(files), files, " pier ");

            Assert.That(content.Stages.Stages.Select(s => s.Id), Is.EqualTo(new[] { "alley", "pier" }));
            Assert.That(bootstrap.Files[ResourcePaths.StagesFile], Is.SameAs(stages));
            Assert.That(bootstrap.Files[ResourcePaths.ViewFile], Is.SameAs(view));
            Assert.That(bootstrap.Files[ResourcePaths.TuningFile], Is.Null, "an empty slot reads the kit file in Play");
            Assert.That(bootstrap.ResolveInputActions(), Is.SameAs(input));
            Assert.That(bootstrap.StageId, Is.EqualTo("pier"));
            var problems = new List<string>();
            Assert.That(Bootstrap.ChooseStage(bootstrap.ReadContent(problems), bootstrap.StageId, problems).Id, Is.EqualTo("pier"));
            Assert.That(problems, Is.Empty);
            Assert.That(bootstrap.Camera.transform.position.y, Is.EqualTo(9f).Within(1e-4f), "the camera is framed by the given view");
        }

        [Test]
        public void RefusesNoFilesOrNoView()
        {
            Assert.Throws<ArgumentNullException>(() => SceneBuilder.PopulateScene(_scene, Content.Default, ViewSpec.Default, null, null));
            Assert.Throws<ArgumentNullException>(() => SceneBuilder.PopulateScene(_scene, Content.Default, null, ResourcePaths.NewFiles(), null));
            Assert.Throws<ArgumentNullException>(() => SceneBuilder.BuildScene("Assets/Brawler/Scenes/Unused.unity", null));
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

        private TextAsset Text(string name, string text)
        {
            var asset = new TextAsset(text) { name = name };
            _made.Add(asset);
            return asset;
        }
    }
}
