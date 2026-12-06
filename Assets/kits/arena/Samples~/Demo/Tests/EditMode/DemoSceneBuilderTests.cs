using System;
using System.Collections.Generic;
using Arena.Core;
using Arena.Editor;
using Arena.Runtime;
using Arena.Samples.Demo.Editor;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Arena.Samples.Demo.Tests
{
    // シーンを保存する BuildScene はプロジェクトのファイルを書き換えるので、-executeMethod Arena.Samples.Demo.Editor.DemoSceneBuilder.Build で確かめる。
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

        [TestCase("Assets/Samples/Arena Robot Battle Kit/0.1.0/Demo/Scripts/Editor/Arena.Samples.Demo.Editor.asmdef", "Assets/Samples/Arena Robot Battle Kit/0.1.0/Demo")]
        [TestCase(@"Assets\Demo\Scripts\Editor\Arena.Samples.Demo.Editor.asmdef", "Assets/Demo")]
        [TestCase("Packages/com.omnistove.game-kit.arena/Samples~/Demo/Scripts/Editor/Arena.Samples.Demo.Editor.asmdef", null)]
        [TestCase("Scripts/Editor/Arena.Samples.Demo.Editor.asmdef", null)]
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
        public void TheBuiltSceneKeepsTheSampleFilesAndItsOwnSaveSlotsOnTheBootstrap()
        {
            var files = DemoSceneBuilder.LoadFiles();

            var bootstrap = DemoSceneBuilder.PopulateScene(_scene);

            Assert.That(bootstrap.Files.Tuning, Is.SameAs(files.Tuning));
            Assert.That(bootstrap.Files.Parts, Is.SameAs(files.Parts));
            Assert.That(bootstrap.Files.Robots, Is.SameAs(files.Robots));
            Assert.That(bootstrap.Files.Stages, Is.SameAs(files.Stages));
            Assert.That(bootstrap.Files.Behaviors, Is.SameAs(files.Behaviors));
            Assert.That(bootstrap.Files.Starter, Is.SameAs(files.Starter));
            Assert.That(bootstrap.Files.Tournament, Is.SameAs(files.Tournament));
            Assert.That(bootstrap.Files.InputActions, Is.SameAs(files.InputActions));
            Assert.That(bootstrap.ResolveInputActions(), Is.SameAs(files.InputActions));
            Assert.That(bootstrap.PartsSlot, Is.EqualTo(DemoSceneBuilder.PartsSlot).And.Not.EqualTo(OwnedPartsJson.DefaultSlot));
            Assert.That(bootstrap.ProgressSlot, Is.EqualTo(DemoSceneBuilder.ProgressSlot).And.Not.EqualTo(TournamentJson.DefaultSlot));
            Assert.That(_scene.GetRootGameObjects(), Has.Some.Matches<GameObject>(root => root.GetComponent<LoadoutScreen>() != null));
        }

        [Test]
        public void PlayReadsTheSampleTournamentFromTheBuiltScene()
        {
            var bootstrap = DemoSceneBuilder.PopulateScene(_scene);
            var problems = new List<string>();

            var career = bootstrap.LoadCareer(bootstrap.ReadContent(problems), null, problems);

            Assert.That(problems, Is.Empty);
            Assert.That(career.Tournament.Rounds, Has.Count.EqualTo(DemoDataTests.RoundRobotIds.Length));
            Assert.That(career.Content.Parts.Contains(DemoDataTests.SeekerGunId), Is.True);
            Assert.That(bootstrap.Stage.Fits(career.StartRound(bootstrap.FirstRobotId)), Is.True, "the stage is built for the first round");
        }
    }
}
