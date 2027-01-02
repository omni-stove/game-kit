using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GameKit.Runtime;
using NUnit.Framework;
using Rhythm.Core;
using Rhythm.Editor;
using Rhythm.Runtime;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Rhythm.Tests
{
    // シーンを保存する Build はプロジェクトのファイルを書き換えるので、-executeMethod Rhythm.Editor.SceneBuilder.Build で確かめる。
    public sealed class SceneBuilderTests
    {
        // このリポジトリではキットが Assets の下にあり、パッケージとして入れたプロジェクトでは Packages の下にあるので、両方を探す。
        private const string RepositoryKit = "Assets/kits/rhythm";

        private const string OneSong = "{ \"songs\": [ { \"id\": \"solo\", \"audioId\": \"song.solo\", \"chartId\": \"chart.solo\" } ] }";

        private const string TwoNotes = "{ \"version\": 1, \"laneCount\": 4, \"tempo\": { \"changes\": [ { \"beat\": 0, \"bpm\": 120 } ] }, "
            + "\"notes\": [ { \"id\": \"x\", \"lane\": 0, \"beat\": 2 }, { \"id\": \"y\", \"lane\": 3, \"beat\": 3 } ] }";

        private readonly List<UnityEngine.Object> _made = new List<UnityEngine.Object>();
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
                    UnityEngine.Object.DestroyImmediate(made);
                }
            }

            _made.Clear();
        }

        [Test]
        public void TheMenuAndTheEntryExist()
        {
            Assert.That(SceneBuilder.MenuPath, Is.EqualTo("Tools/Game Kit/Rhythm/Build Scene"));
            Assert.That(typeof(SceneBuilder).GetMethod(nameof(SceneBuilder.Build), Type.EmptyTypes), Is.Not.Null);
        }

        [Test]
        public void TheDefaultSceneIsOutsideTheKit()
        {
            Assert.That(SceneBuilder.DefaultScenePath, Is.EqualTo("Assets/Rhythm/Scenes/Rhythm.unity"));
            Assert.That(SceneBuilder.DefaultScenePath, Does.Not.Contain("kits/rhythm"), "the kit may be read-only under Packages");
            Assert.That(
                SceneBuilder.ResolveScenePath(new[] { "Unity", "-batchmode", "-executeMethod", "Rhythm.Editor.SceneBuilder.Build" }),
                Is.EqualTo(SceneBuilder.DefaultScenePath));
            Assert.That(SceneBuilder.ResolveScenePath(null), Is.EqualTo(SceneBuilder.DefaultScenePath));
        }

        [Test]
        public void ReadsTheScenePathArgument()
        {
            var args = new[] { "Unity", SceneBuilder.ScenePathArgument, @"Assets\Scenes\Other.unity", "-quit" };

            Assert.That(SceneBuilder.ScenePathArgument, Is.EqualTo("-rhythmScenePath"));
            Assert.That(SceneBuilder.ResolveScenePath(args), Is.EqualTo("Assets/Scenes/Other.unity"));
        }

        private static readonly object[] _malformedArgs =
        {
            new object[] { new[] { "-rhythmScenePath" } },
            new object[] { new[] { "-rhythmScenePath", "-quit" } },
            new object[] { new[] { "-rhythmScenePath", " " } },
            new object[] { new[] { "-rhythmScenePath", "Assets/A.unity", "-rhythmScenePath", "Assets/B.unity" } },
            new object[] { new[] { "-rhythmScenePath", "Rhythm.unity" } },
        };

        [TestCaseSource(nameof(_malformedArgs))]
        public void RefusesAMalformedScenePathArgument(string[] args)
        {
            Assert.Throws<ArgumentException>(() => SceneBuilder.ResolveScenePath(args));
        }

        [TestCase("")]
        [TestCase("Rhythm.unity")]
        [TestCase("/Assets/Rhythm.unity")]
        [TestCase("Assets/Rhythm.prefab")]
        [TestCase("Assets/../Rhythm.unity")]
        [TestCase("Assets//Rhythm.unity")]
        public void RefusesAScenePathOutsideAssets(string path)
        {
            Assert.Throws<ArgumentException>(() => SceneBuilder.BuildScene(path));
            Assert.Throws<ArgumentException>(() => SceneBuilder.BuildScene(path, null), "the path is checked before the files");
        }

        [Test]
        public void ReadsAGameBuildersOwnArgumentAndDefault()
        {
            var args = new[] { "Unity", "-otherScenePath", @"Assets\Game\Game.unity", SceneBuilder.ScenePathArgument, "Assets/Kit.unity" };

            Assert.That(SceneBuilder.ResolveScenePath(args, "-otherScenePath", "Assets/Default.unity"), Is.EqualTo("Assets/Game/Game.unity"));
            Assert.That(SceneBuilder.ResolveScenePath(new[] { "Unity" }, "-otherScenePath", "Assets/Default.unity"), Is.EqualTo("Assets/Default.unity"));
        }

        [Test]
        public void TheBuilderReadsTheKitJsonAndEveryChartPlays()
        {
            var content = SceneBuilder.LoadContent();

            Assert.That(content, Is.Not.SameAs(Content.Default), "the Resources files were found and read");
            Assert.That(content.Songs.Songs.Select(s => s.Id), Is.EqualTo(new[] { SongCatalog.DemoId }));
            Assert.That(SceneBuilder.CheckCharts(content, null), Is.Empty);
        }

        [Test]
        public void ASongWithoutAChartIsReportedWhenTheSceneIsBuilt()
        {
            var songs = Text("one-song", OneSong);
            var content = SceneBuilder.LoadContent(ResourcePaths.NewFiles().Set(ResourcePaths.SongsFile, songs));
            var missing = Log.ChartMissing("solo", "chart.solo", ResourcePaths.ChartPath("chart.solo"));

            LogAssert.Expect(LogType.Error, missing);
            Assert.That(SceneBuilder.CheckCharts(content, null), Is.EqualTo(new[] { missing }));

            var charts = new[] { new LookEntry<TextAsset>("chart.solo", Text("solo-chart", TwoNotes)) };
            Assert.That(SceneBuilder.CheckCharts(content, charts), Is.Empty, "a set chart is found by its chart id");
        }

        [Test]
        public void ThePopulatedSceneHoldsTheCameraAndTheBootstrap()
        {
            var bootstrap = SceneBuilder.PopulateScene(_scene, Content.Default);

            var roots = _scene.GetRootGameObjects();
            Assert.That(roots.Select(r => r.name), Is.EqualTo(new[] { SceneBuilder.CameraName, SceneBuilder.BootstrapName }));
            var camera = roots[0].GetComponent<Camera>();
            Assert.That(roots[0].CompareTag(SceneBuilder.MainCameraTag), Is.True);
            Assert.That(camera.orthographic, Is.True);
            Assert.That(camera.clearFlags, Is.EqualTo(CameraClearFlags.SolidColor));
            Assert.That(camera.backgroundColor, Is.EqualTo(Color.black));
            Assert.That(roots[1].GetComponent<Bootstrap>(), Is.SameAs(bootstrap));
            Assert.That(roots[1].GetComponent<KitHost>(), Is.Not.Null, "the kit host is placed so its slots can be changed in the inspector");
            Assert.That(roots[1].GetComponent<KitHost>().IsPrepared, Is.False, "the bootstrap prepares it in Play");
            Assert.That(bootstrap.Camera, Is.SameAs(camera));
            Assert.That(bootstrap.Field, Is.Null, "the lanes are made from the chart chosen in Play");
            Assert.That(bootstrap.Charts, Is.Empty);
        }

        [Test]
        public void TheGivenFilesAndChartsAreKeptOnTheBootstrapForPlay()
        {
            var songs = Text("one-song", OneSong);
            var chart = Text("solo-chart", TwoNotes);
            var files = ResourcePaths.NewFiles().Set(ResourcePaths.SongsFile, songs);
            var charts = new[] { new LookEntry<TextAsset>("chart.solo", chart) };

            var bootstrap = SceneBuilder.PopulateScene(_scene, SceneBuilder.LoadContent(files), files, charts);

            Assert.That(bootstrap.Files[ResourcePaths.SongsFile], Is.SameAs(songs));
            Assert.That(bootstrap.Files[ResourcePaths.TuningFile], Is.Null, "an empty slot reads the kit file in Play");
            Assert.That(bootstrap.ReadContent(new List<string>()).Songs.Songs.Single().Id, Is.EqualTo("solo"));
            Assert.That(ChartFiles.Find(bootstrap.Charts, "chart.solo"), Is.SameAs(chart));
        }

        [Test]
        public void RefusesNoFilesANonEmptySceneOrNoContent()
        {
            Assert.Throws<ArgumentNullException>(() => SceneBuilder.PopulateScene(_scene, Content.Default, null));
            Assert.Throws<ArgumentNullException>(() => SceneBuilder.BuildScene("Assets/Rhythm/Scenes/Unused.unity", null));
            Assert.Throws<ArgumentNullException>(() => SceneBuilder.PopulateScene(_scene, null));
            Assert.Throws<ArgumentException>(() => SceneBuilder.PopulateScene(default, Content.Default));
            Assert.That(_scene.rootCount, Is.Zero);

            var stray = new GameObject("Stray");
            SceneManager.MoveGameObjectToScene(stray, _scene);

            Assert.Throws<InvalidOperationException>(() => SceneBuilder.PopulateScene(_scene, Content.Default));
            Assert.That(_scene.rootCount, Is.EqualTo(1));
        }

        [Test]
        public void TheLaneKeysAreBound()
        {
            var input = Read("Resources/" + ResourcePaths.InputActionsPath + ".json");

            foreach (var key in new[] { "d", "f", "j", "k" })
            {
                Assert.That(input, Does.Contain("\"<Keyboard>/" + key + "\""), key);
            }
        }

        // README の手順が名指しするものが、この名前のまま在ることだけを確かめる。
        [Test]
        public void WhatTheReadmeNamesExists()
        {
            var readme = Read("README.md");

            Assert.That(readme, Does.Contain("`" + SceneBuilder.MenuPath.Replace("/", " > ") + "`"));
            Assert.That(readme, Does.Contain("-executeMethod Rhythm.Editor.SceneBuilder.Build " + SceneBuilder.ScenePathArgument + " " + SceneBuilder.DefaultScenePath));
            Assert.That(readme, Does.Contain("`" + SceneBuilder.BootstrapName + "` の GameObject"));
            Assert.That(
                readme,
                Does.Contain("`" + FileSaveStorage.DefaultDirectoryName + "/" + LatencySettingsStore.DefaultSlot + FileSaveStorage.FileExtension + "`"));
            Assert.That(readme, Does.Contain("`" + ResourcePaths.ChartsFolder + "/chart.demo.json`"));
            Assert.That(readme, Does.Contain("`" + SpecJson.ClearGaugeItem + "`"));
            Assert.That(readme, Does.Contain("`" + SongJson.ChartIdItem + "`").And.Contain("`" + SongJson.AudioIdItem + "`"));
            Assert.That(readme, Does.Contain("`" + ResourcePaths.SoundsFile + ".json`"));
            Assert.That(readme, Does.Contain("`" + ResourcePaths.FeedbackFile + ".json`"));
            Assert.That(readme, Does.Contain("`" + ResourcePaths.TouchControlsFile + ".json`"));
            Assert.That(readme, Does.Contain("`" + SpecJson.ResumeRewindSecondsItem + "`"));
            Assert.That(readme, Does.Contain("`" + InputActions.Pause + "`"));
            foreach (var key in new[] { SoundKeys.Hit, SoundKeys.Miss, SoundKeys.Calibration, SoundKeys.JudgePrefix, SoundKeys.Won, SoundKeys.Lost })
            {
                Assert.That(readme, Does.Contain("`" + key), key);
            }
        }

        [Test]
        public void ThePauseKeysAreBound()
        {
            var input = Read("Resources/" + ResourcePaths.InputActionsPath + ".json");

            Assert.That(input, Does.Contain("\"<Keyboard>/escape\""));
            Assert.That(input, Does.Contain("\"<Gamepad>/start\""));
        }

        private TextAsset Text(string name, string text)
        {
            var asset = new TextAsset(text) { name = name };
            _made.Add(asset);
            return asset;
        }

        private static string Read(string relative)
        {
            var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(Bootstrap).Assembly);
            var folder = package != null ? package.resolvedPath : RepositoryKit;
            var path = Path.Combine(folder, relative);
            if (!File.Exists(path))
            {
                Assert.Ignore("the Rhythm Kit file is not at " + path);
            }

            return File.ReadAllText(path);
        }
    }
}
