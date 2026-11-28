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
