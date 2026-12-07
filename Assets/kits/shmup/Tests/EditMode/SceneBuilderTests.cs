using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shmup.Core;
using Shmup.Editor;
using Shmup.Runtime;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Shmup.Tests
{
    // シーンを保存する Build はプロジェクトのファイルを書き換えるので、-executeMethod Shmup.Editor.SceneBuilder.Build で確かめる。
    public sealed class SceneBuilderTests
    {
        private const string OneSpawn = "{ \"spawns\": [ { \"at\": 0.5, \"enemyId\": \"drone\", \"path\": [[100, 460], [100, 300]] } ], "
            + "\"boss\": { \"at\": 1, \"enemyId\": \"core\", \"path\": [[192, 520], [192, 340]] } }";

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
            Assert.That(SceneBuilder.DefaultScenePath, Does.Not.Contain("kits/shmup"), "the kit may be read-only under Packages");
            Assert.That(
                SceneBuilder.ResolveScenePath(new[] { "Unity", "-batchmode", "-executeMethod", "Shmup.Editor.SceneBuilder.Build" }),
                Is.EqualTo(SceneBuilder.DefaultScenePath));
            Assert.That(SceneBuilder.ResolveScenePath(null), Is.EqualTo(SceneBuilder.DefaultScenePath));
        }

        [Test]
        public void ReadsTheScenePathArgument()
        {
            var args = new[] { "Unity", SceneBuilder.ScenePathArgument, @"Assets\Scenes\Other.unity", "-quit" };

            Assert.That(SceneBuilder.ScenePathArgument, Is.EqualTo("-shmupScenePath"));
            Assert.That(SceneBuilder.ResolveScenePath(args), Is.EqualTo("Assets/Scenes/Other.unity"));
        }

        private static readonly object[] _malformedArgs =
        {
            new object[] { new[] { "-shmupScenePath" } },
            new object[] { new[] { "-shmupScenePath", "-quit" } },
            new object[] { new[] { "-shmupScenePath", " " } },
            new object[] { new[] { "-shmupScenePath", "Assets/A.unity", "-shmupScenePath", "Assets/B.unity" } },
            new object[] { new[] { "-shmupScenePath", "Shmup.unity" } },
        };

        [TestCaseSource(nameof(_malformedArgs))]
        public void RefusesAMalformedScenePathArgument(string[] args)
        {
            Assert.Throws<ArgumentException>(() => SceneBuilder.ResolveScenePath(args));
        }

        [TestCase("")]
        [TestCase("Shmup.unity")]
        [TestCase("/Assets/Shmup.unity")]
        [TestCase("Assets/Shmup.prefab")]
        [TestCase("Assets/../Shmup.unity")]
        [TestCase("Assets/./Shmup.unity")]
        [TestCase("Assets//Shmup.unity")]
        public void RefusesAScenePathOutsideAssets(string path)
        {
            Assert.Throws<ArgumentException>(() => SceneBuilder.BuildScene(path));
            Assert.Throws<ArgumentException>(() => SceneBuilder.BuildScene(path, null), "the path is checked before the files");
        }

        [Test]
        public void TheSceneKindNamesTheShmupScene()
        {
            Assert.That(SceneBuilder.SceneKind, Is.EqualTo("shmup"));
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
            Assert.That(content.Stage.Spawns.Count, Is.EqualTo(11));
        }

        [Test]
        public void ThePopulatedSceneHoldsTheFramedCameraAndTheBootstrap()
        {
            var content = Content.Default;

            var bootstrap = SceneBuilder.PopulateScene(_scene, content);

            var roots = _scene.GetRootGameObjects();
            Assert.That(roots.Select(r => r.name), Is.EqualTo(new[] { SceneBuilder.CameraName, SceneBuilder.BootstrapName }));
            var camera = roots[0].GetComponent<Camera>();
            Assert.That(roots[0].CompareTag(SceneBuilder.MainCameraTag), Is.True);
            Assert.That(camera.orthographic, Is.True);
            Assert.That(camera.clearFlags, Is.EqualTo(CameraClearFlags.SolidColor));
            Assert.That(camera.backgroundColor, Is.EqualTo(Color.black));
            Assert.That(
                camera.transform.position,
                Is.EqualTo(new Vector3(content.Spec.FieldWidth / 2f, content.Spec.FieldHeight / 2f, -Field.CameraDistance)),
                "the camera looks at the middle of the field");
            Assert.That(camera.orthographicSize, Is.GreaterThanOrEqualTo(content.Spec.FieldHeight / 2f));
            Assert.That(roots[1].GetComponent<Bootstrap>(), Is.SameAs(bootstrap));
            Assert.That(bootstrap.Camera, Is.SameAs(camera));
            Assert.That(bootstrap.Field, Is.Null, "the field is made from the content read in Play");
        }

        [Test]
        public void TheBuilderReadsTheGivenFilesAndTheKitJsonForTheRest()
        {
            var stage = new TextAsset(OneSpawn) { name = "one-spawn" };
            try
            {
                var content = SceneBuilder.LoadContent(ResourcePaths.NewFiles().Set(ResourcePaths.StageFile, stage));

                Assert.That(content.Stage.Spawns.Count, Is.EqualTo(1));
                Assert.That(content.Spec.MoveSpeed, Is.EqualTo(SceneBuilder.LoadContent().Spec.MoveSpeed), "the tuning still comes from the kit");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(stage);
            }
        }

        [Test]
        public void TheGivenFilesAreKeptOnTheBootstrapForPlay()
        {
            var stage = new TextAsset(OneSpawn) { name = "one-spawn" };
            var input = new TextAsset(Resources.Load<TextAsset>(ResourcePaths.InputActionsPath).text) { name = "game-input" };
            try
            {
                var files = ResourcePaths.NewFiles()
                    .Set(ResourcePaths.StageFile, stage)
                    .Set(ResourcePaths.InputActionsFile, input);

                var bootstrap = SceneBuilder.PopulateScene(_scene, SceneBuilder.LoadContent(files), files);

                Assert.That(bootstrap.Files[ResourcePaths.StageFile], Is.SameAs(stage));
                Assert.That(bootstrap.Files[ResourcePaths.InputActionsFile], Is.SameAs(input));
                Assert.That(bootstrap.Files[ResourcePaths.TuningFile], Is.Null, "an empty slot reads the kit file in Play");
                Assert.That(bootstrap.ResolveInputActions(), Is.SameAs(input));
                Assert.That(bootstrap.ReadContent(new List<string>()).Stage.Spawns.Count, Is.EqualTo(1));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(stage);
                UnityEngine.Object.DestroyImmediate(input);
            }
        }

        [Test]
        public void RefusesNoFiles()
        {
            Assert.Throws<ArgumentNullException>(() => SceneBuilder.PopulateScene(_scene, Content.Default, null));
            Assert.Throws<ArgumentNullException>(() => SceneBuilder.BuildScene("Assets/Shmup/Scenes/Unused.unity", null));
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
