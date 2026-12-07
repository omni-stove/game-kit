using System;
using System.Collections.Generic;
using GameKit.Runtime;
using NUnit.Framework;
using RailShooter.Core;
using RailShooter.Editor;
using RailShooter.Runtime;
using RailShooter.Samples.Demo.Editor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RailShooter.Samples.Demo.Tests
{
    // シーンを保存する BuildScene はプロジェクトのファイルを書き換えるので、-executeMethod RailShooter.Samples.Demo.Editor.DemoSceneBuilder.Build で確かめる。
    public sealed class DemoSceneBuilderTests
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
        public void TheSceneIsSavedInsideTheImportedSample()
        {
            Assert.That(DemoSceneBuilder.SampleRoot, Does.StartWith("Assets/"));
            Assert.That(
                DemoSceneBuilder.DefaultScenePath,
                Is.EqualTo(DemoSceneBuilder.SampleRoot + "/" + DemoSceneBuilder.ScenesFolderName + "/" + DemoSceneBuilder.SceneFileName));
            Assert.That(DemoSceneBuilder.DefaultScenePath, Is.Not.EqualTo(SceneBuilder.DefaultScenePath), "the kit scene is not overwritten");
        }

        [TestCase("Assets/Samples/Rail Shooter Kit/0.1.0/Demo/Scripts/Editor/RailShooter.Samples.Demo.Editor.asmdef", "Assets/Samples/Rail Shooter Kit/0.1.0/Demo")]
        [TestCase(@"Assets\Demo\Scripts\Editor\RailShooter.Samples.Demo.Editor.asmdef", "Assets/Demo")]
        [TestCase("Packages/com.omnistove.game-kit.railshooter/Samples~/Demo/Scripts/Editor/RailShooter.Samples.Demo.Editor.asmdef", null)]
        [TestCase("Scripts/Editor/RailShooter.Samples.Demo.Editor.asmdef", null)]
        [TestCase("", null)]
        [TestCase(null, null)]
        public void TheSampleRootIsTheFolderAboveScriptsUnderAssets(string asmdefPath, string root)
        {
            Assert.That(DemoSceneBuilder.RootOf(asmdefPath), Is.EqualTo(root));
        }

        [Test]
        public void ReadsItsOwnScenePathArgument()
        {
            var args = new[] { "Unity", SceneBuilder.ScenePathArgument, "Assets/Kit.unity", DemoSceneBuilder.ScenePathArgument, @"Assets\Demo\Other.unity" };

            Assert.That(DemoSceneBuilder.ResolveScenePath(args), Is.EqualTo("Assets/Demo/Other.unity"));
            Assert.That(DemoSceneBuilder.ResolveScenePath(new[] { "Unity", "-batchmode" }), Is.EqualTo(DemoSceneBuilder.DefaultScenePath));
            Assert.Throws<ArgumentException>(() => DemoSceneBuilder.ResolveScenePath(new[] { DemoSceneBuilder.ScenePathArgument, "Demo.unity" }));
        }

        [Test]
        public void TheBuiltSceneKeepsTheSampleFilesOnTheBootstrap()
        {
            var files = DemoSceneBuilder.LoadFiles();

            var bootstrap = DemoSceneBuilder.PopulateScene(_scene);

            Assert.That(bootstrap.Files.Tuning, Is.SameAs(files.Tuning));
            Assert.That(bootstrap.Files.Paths, Is.SameAs(files.Paths));
            Assert.That(bootstrap.Files.Enemies, Is.SameAs(files.Enemies));
            Assert.That(bootstrap.Files.Stages, Is.SameAs(files.Stages));
            Assert.That(bootstrap.Files.View, Is.SameAs(files.View));
            Assert.That(bootstrap.Files.InputActions, Is.SameAs(files.InputActions));
            Assert.That(bootstrap.ResolveInputActions(), Is.SameAs(files.InputActions));
        }

        [Test]
        public void TheBuiltSceneFliesTheSampleStageWithoutComplaint()
        {
            var bootstrap = DemoSceneBuilder.PopulateScene(_scene);

            LogAssert.NoUnexpectedReceived();
            Assert.That(bootstrap.StageId, Is.EqualTo(DemoDataTests.StageId).And.Not.EqualTo(StageCatalog.OpeningId));
        }

        [Test]
        public void PlayReadsTheSampleValuesFromTheBuiltScene()
        {
            var bootstrap = DemoSceneBuilder.PopulateScene(_scene);
            var problems = new List<string>();

            var ready = bootstrap.Prepare(problems);

            Assert.That(ready, Is.True);
            Assert.That(problems, Is.Empty, "Play finds the sample stage, so it does not fall back to another one");
            Assert.That(bootstrap.StageId, Is.EqualTo(DemoDataTests.StageId));
            Assert.That(bootstrap.Content.Paths.Contains(DemoDataTests.PathId), Is.True);
            Assert.That(bootstrap.Content.Enemies.ContainsBoss(DemoDataTests.BossId), Is.True);
            Assert.That(bootstrap.Content.Spec.MoveSpeed, Is.EqualTo(DemoDataTests.MoveSpeed));
            Assert.That(bootstrap.View.CameraDistance, Is.EqualTo(DemoDataTests.CameraDistance));
        }

        [Test]
        public void TheCameraStartsBehindTheShipOnTheSamplePath()
        {
            var content = DemoSceneBuilder.LoadContent();

            var bootstrap = DemoSceneBuilder.PopulateScene(_scene);

            var camera = bootstrap.Camera.transform;
            var game = content.NewGame(DemoDataTests.StageId);
            var toShip = game.ShipPosition.ToUnity() - camera.position;
            Assert.That(Vector3.Dot(toShip, camera.forward), Is.GreaterThan(0f), "the ship is in front of the camera");
            Assert.That(Vector3.Dot(camera.forward, game.Pose.Forward.ToUnity()), Is.GreaterThan(0f), "the camera faces the way the path goes");
            Assert.That(toShip.magnitude, Is.GreaterThan(ViewSpec.DefaultCameraDistance), "the camera keeps the sample's longer distance");
        }

        [Test]
        public void AContentWithoutStagesIsRefused()
        {
            var empty = new Content(Spec.Default, PathCatalog.Default, EnemyCatalog.Default, new StageCatalog(Array.Empty<StageSpec>()));

            Assert.Throws<InvalidOperationException>(() => DemoSceneBuilder.FirstStageId(empty));
            Assert.Throws<ArgumentNullException>(() => DemoSceneBuilder.FirstStageId(null));
        }
    }
}
