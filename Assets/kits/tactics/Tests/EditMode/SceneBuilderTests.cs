using System;
using System.Linq;
using NUnit.Framework;
using Tactics.Core;
using Tactics.Editor;
using Tactics.Runtime;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Tactics.Tests
{
    // シーンを保存する Build はプロジェクトのファイルを書き換えるので、-executeMethod Tactics.Editor.SceneBuilder.Build で確かめる。
    public sealed class SceneBuilderTests
    {
        private const float Tolerance = 1e-4f;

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
            Assert.That(SceneBuilder.DefaultScenePath, Is.EqualTo("Assets/Tactics/Scenes/Tactics.unity"));
            Assert.That(SceneBuilder.DefaultScenePath, Does.Not.Contain("kits/tactics"), "the kit may be read-only under Packages");
            Assert.That(
                SceneBuilder.ResolveScenePath(new[] { "Unity", "-batchmode", "-executeMethod", "Tactics.Editor.SceneBuilder.Build" }),
                Is.EqualTo(SceneBuilder.DefaultScenePath));
            Assert.That(SceneBuilder.ResolveScenePath(null), Is.EqualTo(SceneBuilder.DefaultScenePath));
        }

        [Test]
        public void ReadsTheScenePathArgument()
        {
            var args = new[] { "Unity", SceneBuilder.ScenePathArgument, @"Assets\Scenes\Other.unity", "-quit" };

            Assert.That(SceneBuilder.ScenePathArgument, Is.EqualTo("-tacticsScenePath"));
            Assert.That(SceneBuilder.ResolveScenePath(args), Is.EqualTo("Assets/Scenes/Other.unity"));
        }

        private static readonly object[] _malformedArgs =
        {
            new object[] { new[] { "-tacticsScenePath" } },
            new object[] { new[] { "-tacticsScenePath", "-quit" } },
            new object[] { new[] { "-tacticsScenePath", " " } },
            new object[] { new[] { "-tacticsScenePath", "Assets/A.unity", "-tacticsScenePath", "Assets/B.unity" } },
            new object[] { new[] { "-tacticsScenePath", "Tactics.unity" } },
        };

        [TestCaseSource(nameof(_malformedArgs))]
        public void RefusesAMalformedScenePathArgument(string[] args)
        {
            Assert.Throws<ArgumentException>(() => SceneBuilder.ResolveScenePath(args));
        }

        [Test]
        public void ReadsAnotherBuildersArgumentAndDefault()
        {
            const string argument = "-myScenePath";
            const string fallback = "Assets/MyGame/Scenes/Board.unity";

            Assert.That(SceneBuilder.ResolveScenePath(null, argument, fallback), Is.EqualTo(fallback));
            Assert.That(SceneBuilder.ResolveScenePath(new[] { "Unity", "-quit" }, argument, fallback), Is.EqualTo(fallback));
            Assert.That(
                SceneBuilder.ResolveScenePath(new[] { "Unity", argument, @"Assets\Other\Board.unity" }, argument, fallback),
                Is.EqualTo("Assets/Other/Board.unity"));
            Assert.That(
                SceneBuilder.ResolveScenePath(new[] { SceneBuilder.ScenePathArgument, "Assets/Kit.unity" }, argument, fallback),
                Is.EqualTo(fallback),
                "the kit's argument is not this builder's");
        }

        [TestCase(null, "Assets/A.unity")]
        [TestCase("", "Assets/A.unity")]
        [TestCase("myScenePath", "Assets/A.unity")]
        [TestCase("-myScenePath", "A.unity")]
        [TestCase("-myScenePath", null)]
        public void RefusesABadArgumentNameOrDefault(string argument, string fallback)
        {
            Assert.Throws<ArgumentException>(() => SceneBuilder.ResolveScenePath(new string[0], argument, fallback));
        }

        [TestCase("")]
        [TestCase("Tactics.unity")]
        [TestCase("/Assets/Tactics.unity")]
        [TestCase("Assets/Tactics.prefab")]
        [TestCase("Assets/../Tactics.unity")]
        [TestCase("Assets/./Tactics.unity")]
        [TestCase("Assets//Tactics.unity")]
        public void RefusesAScenePathOutsideAssets(string path)
        {
            Assert.Throws<ArgumentException>(() => SceneBuilder.ValidateScenePath(path));
        }

        [Test]
        public void TheBuilderReadsTheKitJson()
        {
            var content = SceneBuilder.LoadContent();

            Assert.That(content, Is.Not.SameAs(Content.Default), "the Resources files were found and read");
            Assert.That(content.Map.Units.Count, Is.EqualTo(MapSpec.Default.Units.Count));
        }

        [Test]
        public void ThePopulatedSceneHoldsTheLightTheCameraTheBootstrapAndTheStage()
        {
            var content = Content.Default;

            var bootstrap = SceneBuilder.PopulateScene(_scene, content);

            var roots = _scene.GetRootGameObjects();
            Assert.That(
                roots.Select(r => r.name),
                Is.EqualTo(new[] { SceneBuilder.LightName, SceneBuilder.CameraName, SceneBuilder.BootstrapName, BoardStage.StageName }));
            Assert.That(roots[0].GetComponent<Light>().type, Is.EqualTo(LightType.Directional));
            Assert.That(roots[1].CompareTag(SceneBuilder.MainCameraTag), Is.True);
            Assert.That(roots[2].GetComponent<Bootstrap>(), Is.SameAs(bootstrap));

            var stage = roots[3].GetComponent<BoardStage>();
            var camera = roots[1].GetComponent<Camera>();
            Assert.That(bootstrap.Stage, Is.SameAs(stage));
            Assert.That(bootstrap.Camera, Is.SameAs(camera));

            var game = new Game(content, new UtilityAi());
            Assert.That(stage.Fits(game), Is.True);
            Assert.That(stage.Width, Is.EqualTo(game.Board.Width));
            Assert.That(stage.Height, Is.EqualTo(game.Board.Height));
            Assert.That(stage.Tiles, Has.Count.EqualTo(game.Board.Width * game.Board.Height));
            Assert.That(stage.Units, Has.Count.EqualTo(content.Map.Units.Count));
            Assert.That(stage.Cursor, Is.Not.Null);
            Assert.That(stage.Cursor.gameObject.activeSelf, Is.False, "the cursor shows only while the player commands");

            // 盤の中心は Stage の原点。既定の cameraOffset は (0, 11, -8) なので、上の手前から中心を見下ろす。
            var center = stage.transform.position;
            var expected = center + new Vector3(0f, 11f, -8f);
            Assert.That(Vector3.Distance(camera.transform.position, expected), Is.LessThan(Tolerance));
            Assert.That(Vector3.Angle(camera.transform.forward, (center - camera.transform.position).normalized), Is.LessThan(0.01f));
        }

        [Test]
        public void TheKitSceneLeavesTheDataEmptyForTheKitFiles()
        {
            var bootstrap = SceneBuilder.PopulateScene(_scene, Content.Default);

            var data = bootstrap.Data;
            Assert.That(data.Rules, Is.Null);
            Assert.That(data.Terrain, Is.Null);
            Assert.That(data.Units, Is.Null);
            Assert.That(data.Ai, Is.Null);
            Assert.That(data.Map, Is.Null);
            Assert.That(data.InputActions, Is.Null);
        }

        [Test]
        public void TheGivenDataGoesIntoTheBootstrap()
        {
            var rules = new TextAsset("{}") { name = "rules" };
            var terrain = new TextAsset("{}") { name = "terrain" };
            var units = new TextAsset("{}") { name = "units" };
            var ai = new TextAsset("{}") { name = "ai" };
            var map = new TextAsset("{}") { name = "map" };
            var input = new TextAsset("{}") { name = "input" };
            try
            {
                var bootstrap = SceneBuilder.PopulateScene(
                    _scene, Content.Default, new DataFiles(rules, terrain, units, ai, map, input));

                var data = bootstrap.Data;
                Assert.That(data.Rules, Is.SameAs(rules));
                Assert.That(data.Terrain, Is.SameAs(terrain));
                Assert.That(data.Units, Is.SameAs(units));
                Assert.That(data.Ai, Is.SameAs(ai));
                Assert.That(data.Map, Is.SameAs(map));
                Assert.That(data.InputActions, Is.SameAs(input));
            }
            finally
            {
                foreach (var asset in new[] { rules, terrain, units, ai, map, input })
                {
                    UnityEngine.Object.DestroyImmediate(asset);
                }
            }
        }

        [Test]
        public void LoadingNoDataReadsTheKitFiles()
        {
            var content = SceneBuilder.LoadContent(default);

            Assert.That(content, Is.Not.SameAs(Content.Default), "the empty files were filled from Resources/Tactics");
            Assert.That(content.Map.Rows, Is.EqualTo(MapSpec.Default.Rows));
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
