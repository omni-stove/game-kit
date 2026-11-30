using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Tactics.Core;
using Tactics.Editor;
using Tactics.Runtime;
using Tactics.Samples.Demo.Editor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Tactics.Samples.Demo.Tests
{
    // シーンを保存する Build はプロジェクトのファイルを書き換えるので、-executeMethod Tactics.Samples.Demo.Editor.DemoSceneBuilder.Build で確かめる。
    public sealed class DemoSceneBuilderTests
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
        public void TheSampleRootIsThreeFoldersAboveTheEditorAsmdef()
        {
            Assert.That(
                DemoSceneBuilder.RootOf("Assets/Samples/Turn-Based Tactics Kit/0.1.0/Demo/Scripts/Editor/Tactics.Samples.Demo.Editor.asmdef"),
                Is.EqualTo("Assets/Samples/Turn-Based Tactics Kit/0.1.0/Demo"));
            Assert.That(
                DemoSceneBuilder.RootOf(@"Assets\Samples\Demo\Scripts\Editor\Tactics.Samples.Demo.Editor.asmdef"),
                Is.EqualTo("Assets/Samples/Demo"));
            Assert.That(DemoSceneBuilder.RootOf("Packages/com.omnistove.game-kit.tactics/Samples~/Demo/Scripts/Editor/A.asmdef"), Is.Null);
            Assert.That(DemoSceneBuilder.RootOf("Scripts/Editor/A.asmdef"), Is.Null);
            Assert.That(DemoSceneBuilder.RootOf(null), Is.Null);
        }

        [Test]
        public void TheDefaultSceneIsInTheSampleScenesFolder()
        {
            var root = DemoSceneBuilder.SampleRoot;
            Assume.That(root, Is.Not.Null, "the sample is imported under Assets");

            Assert.That(DemoSceneBuilder.DefaultScenePath, Is.EqualTo(root + "/Scenes/TacticsDemo.unity"));
            Assert.That(DemoSceneBuilder.DefaultScenePath, Is.Not.EqualTo(SceneBuilder.DefaultScenePath), "the kit's scene is left alone");
            Assert.That(
                DemoSceneBuilder.ResolveScenePath(new[] { "Unity", "-batchmode", "-executeMethod", "Tactics.Samples.Demo.Editor.DemoSceneBuilder.Build" }),
                Is.EqualTo(DemoSceneBuilder.DefaultScenePath));
            Assert.That(DemoSceneBuilder.ResolveScenePath(null), Is.EqualTo(DemoSceneBuilder.DefaultScenePath));
        }

        [Test]
        public void ReadsTheScenePathArgument()
        {
            Assume.That(DemoSceneBuilder.SampleRoot, Is.Not.Null, "the sample is imported under Assets");
            var args = new[] { "Unity", DemoSceneBuilder.ScenePathArgument, @"Assets\Scenes\Other.unity", "-quit" };

            Assert.That(DemoSceneBuilder.ScenePathArgument, Is.EqualTo("-tacticsDemoScenePath"));
            Assert.That(DemoSceneBuilder.ResolveScenePath(args), Is.EqualTo("Assets/Scenes/Other.unity"));
            Assert.Throws<ArgumentException>(() => DemoSceneBuilder.ResolveScenePath(new[] { DemoSceneBuilder.ScenePathArgument, "Other.unity" }));
        }

        [Test]
        public void TheBootstrapHoldsTheSampleFiles()
        {
            var data = DemoSceneBuilder.LoadData();

            var bootstrap = DemoSceneBuilder.PopulateScene(_scene);

            var wired = bootstrap.Data;
            Assert.That(wired.Rules, Is.SameAs(data.Rules));
            Assert.That(wired.Terrain, Is.SameAs(data.Terrain));
            Assert.That(wired.Units, Is.SameAs(data.Units));
            Assert.That(wired.Ai, Is.SameAs(data.Ai));
            Assert.That(wired.Map, Is.SameAs(data.Map));
            Assert.That(wired.InputActions, Is.SameAs(data.InputActions));
        }

        [Test]
        public void TheBuiltStageIsTheSampleBoard()
        {
            var bootstrap = DemoSceneBuilder.PopulateScene(_scene);

            var roots = _scene.GetRootGameObjects();
            Assert.That(
                roots.Select(r => r.name),
                Is.EqualTo(new[] { SceneBuilder.LightName, SceneBuilder.CameraName, SceneBuilder.BootstrapName, BoardStage.StageName }));

            var stage = bootstrap.Stage;
            Assert.That(stage.Width, Is.EqualTo(14));
            Assert.That(stage.Height, Is.EqualTo(8));
            Assert.That(stage.Tiles, Has.Count.EqualTo(14 * 8));
            Assert.That(stage.Units, Has.Count.EqualTo(12));
            Assert.That(stage.Fits(new Game(DemoSceneBuilder.LoadContent(), new UtilityAi())), Is.True);
            Assert.That(stage.Fits(new Game(Content.Default, new UtilityAi())), Is.False, "not the kit's board");

            // サンプルの cameraOffset は (0, 12, -9)。キットの (0, 11, -8) ではない。
            var camera = bootstrap.Camera;
            var expected = stage.transform.position + new Vector3(0f, 12f, -9f);
            Assert.That(Vector3.Distance(camera.transform.position, expected), Is.LessThan(Tolerance));
        }

        // Awake は EditMode で呼ばれないので、Awake と同じ埋め方で欄から読み、Begin で始めて Play と同じ盤になるかを見る。
        [Test]
        public void PlayReadsTheSampleFilesFromTheBootstrap()
        {
            var bootstrap = DemoSceneBuilder.PopulateScene(_scene);
            var problems = new List<string>();

            var content = Bootstrap.LoadContent(bootstrap.Data.WithKitFiles(), problems);
            bootstrap.Begin(content);

            Assert.That(problems, Is.Empty);
            Assert.That(bootstrap.Game.Board.Width, Is.EqualTo(14));
            Assert.That(bootstrap.Game.Board.Height, Is.EqualTo(8));
            Assert.That(bootstrap.Game.Rules.TurnLimit, Is.EqualTo(15));
            Assert.That(bootstrap.Game.Units.Select(u => u.Kind.Id).Distinct(), Is.EquivalentTo(new[] { "knight", "spearman", "crossbow", "mage", "brute" }));
            Assert.That(bootstrap.Game.Units.Single(u => u.Index == 0).Kind.MaxHealth, Is.EqualTo(26));
        }
    }
}
