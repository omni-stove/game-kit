using System;
using System.Collections.Generic;
using System.Linq;
using GameKit.Runtime;
using NUnit.Framework;
using Rhythm.Editor;
using Rhythm.Runtime;
using Rhythm.Samples.Demo.Editor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Rhythm.Samples.Demo.Tests
{
    // シーンを保存する BuildScene はプロジェクトのファイルを書き換えるので、-executeMethod Rhythm.Samples.Demo.Editor.DemoSceneBuilder.Build で確かめる。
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

        [TestCase("Assets/Samples/Rhythm Kit/0.1.0/Demo/Scripts/Editor/Rhythm.Samples.Demo.Editor.asmdef", "Assets/Samples/Rhythm Kit/0.1.0/Demo")]
        [TestCase(@"Assets\Demo\Scripts\Editor\Rhythm.Samples.Demo.Editor.asmdef", "Assets/Demo")]
        [TestCase("Packages/com.omnistove.game-kit.rhythm/Samples~/Demo/Scripts/Editor/Rhythm.Samples.Demo.Editor.asmdef", null)]
        [TestCase("Scripts/Editor/Rhythm.Samples.Demo.Editor.asmdef", null)]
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

            Assert.That(DemoSceneBuilder.ScenePathArgument, Is.Not.EqualTo(SceneBuilder.ScenePathArgument));
            Assert.That(DemoSceneBuilder.ResolveScenePath(args), Is.EqualTo("Assets/Demo/Other.unity"));
            Assert.That(DemoSceneBuilder.ResolveScenePath(new[] { "Unity", "-batchmode" }), Is.EqualTo(DemoSceneBuilder.DefaultScenePath));
            Assert.Throws<ArgumentException>(() => DemoSceneBuilder.ResolveScenePath(new[] { DemoSceneBuilder.ScenePathArgument, "Demo.unity" }));
        }

        [Test]
        public void TheBuiltSceneKeepsTheSampleFilesAndChartsOnTheBootstrap()
        {
            var files = DemoSceneBuilder.LoadFiles();

            var bootstrap = DemoSceneBuilder.PopulateScene(_scene);

            foreach (var name in ResourcePaths.DataFiles)
            {
                Assert.That(bootstrap.Files[name], Is.SameAs(files[name]), name);
            }

            Assert.That(bootstrap.ResolveInputActions(), Is.SameAs(files[ResourcePaths.InputActionsFile]));
            Assert.That(bootstrap.Charts.Select(c => c.Id), Is.EqualTo(DemoDataTests.ChartIds));
            foreach (var chartId in DemoDataTests.ChartIds)
            {
                Assert.That(
                    ChartFiles.Find(bootstrap.Charts, chartId),
                    Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.ChartPathIn(DemoSceneBuilder.ResourcesFolder, chartId))),
                    chartId);
            }
        }

        [Test]
        public void PlayReadsTheSampleValuesFromTheBuiltScene()
        {
            var bootstrap = DemoSceneBuilder.PopulateScene(_scene);
            var problems = new List<string>();

            var content = bootstrap.ReadContent(problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content.Songs.Songs.Select(s => s.Id), Is.EqualTo(DemoDataTests.SongIds));
            Assert.That(content.Spec.ScrollSpeed, Is.EqualTo(DemoDataTests.ScrollSpeed));
            foreach (var song in content.Songs.Songs)
            {
                Assert.That(ChartFiles.NewGame(content.Spec, song, bootstrap.Charts, problems), Is.Not.Null, song.Id);
            }

            Assert.That(problems, Is.Empty, "every sample chart is set on the bootstrap, not read from the kit");
        }

        [Test]
        public void RefusesASceneThatIsNotEmpty()
        {
            var stray = new GameObject("Stray");
            SceneManager.MoveGameObjectToScene(stray, _scene);

            Assert.Throws<InvalidOperationException>(() => DemoSceneBuilder.PopulateScene(_scene));
            Assert.That(_scene.rootCount, Is.EqualTo(1));
        }

        [Test]
        public void RefusesNoContentWhenCollectingCharts()
        {
            Assert.Throws<ArgumentNullException>(() => DemoSceneBuilder.LoadCharts(null));
        }
    }
}
