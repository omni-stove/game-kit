using System;
using System.Collections.Generic;
using System.Linq;
using GameKit.Runtime;
using NUnit.Framework;
using Rts.Editor;
using Rts.Runtime;
using Rts.Samples.Demo.Editor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace Rts.Samples.Demo.Tests
{
    // シーンを保存する BuildScene はプロジェクトのファイルを書き換えるので、-executeMethod Rts.Samples.Demo.Editor.DemoSceneBuilder.Build で確かめる。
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
        public void TheMenuAndTheEntryAreTheSamples()
        {
            Assert.That(DemoSceneBuilder.MenuPath, Is.EqualTo("Tools/Game Kit/Rts Demo/Build Scene").And.Not.EqualTo(SceneBuilder.MenuPath));
            Assert.That(typeof(DemoSceneBuilder).GetMethod(nameof(DemoSceneBuilder.BuildFromMenu), Type.EmptyTypes)
                .GetCustomAttributes(typeof(UnityEditor.MenuItem), false), Is.Not.Empty);
            Assert.That(typeof(DemoSceneBuilder).FullName + "." + nameof(DemoSceneBuilder.Build), Is.EqualTo("Rts.Samples.Demo.Editor.DemoSceneBuilder.Build"));
            Assert.That(typeof(DemoSceneBuilder).GetMethod(nameof(DemoSceneBuilder.Build), Type.EmptyTypes), Is.Not.Null);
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

        [TestCase("Assets/Samples/Real-Time Strategy Kit/0.1.0/Demo/Scripts/Editor/Rts.Samples.Demo.Editor.asmdef", "Assets/Samples/Real-Time Strategy Kit/0.1.0/Demo")]
        [TestCase(@"Assets\Demo\Scripts\Editor\Rts.Samples.Demo.Editor.asmdef", "Assets/Demo")]
        [TestCase("Packages/com.omnistove.game-kit.rts/Samples~/Demo/Scripts/Editor/Rts.Samples.Demo.Editor.asmdef", null)]
        [TestCase("Scripts/Editor/Rts.Samples.Demo.Editor.asmdef", null)]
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
        public void TheBuiltSceneKeepsTheSampleFilesOnTheBootstrap()
        {
            var files = DemoSceneBuilder.LoadFiles();

            var bootstrap = DemoSceneBuilder.PopulateScene(_scene);

            Assert.That(_scene.GetRootGameObjects().Select(r => r.name), Is.EqualTo(new[] { SceneBuilder.LightName, SceneBuilder.CameraName, SceneBuilder.BootstrapName }));
            foreach (var file in DemoSceneBuilder.ReplacedFiles)
            {
                Assert.That(bootstrap.Data[file], Is.SameAs(files[file]), file);
            }

            Assert.That(bootstrap.Data[ResourcePaths.UnitsFile], Is.Null, "an empty slot reads the kit file in Play");
            Assert.That(bootstrap.MapId, Is.Empty, "the first map of the sample is played");
            Assert.That(bootstrap.GetComponent<VoiceControl>(), Is.Not.Null);
            Assert.That(bootstrap.GetComponent<VoiceCommandInput>(), Is.Not.Null);
            Assert.That(bootstrap.GetComponent<WhisperSpeechRecognizer>(), Is.Not.Null);
        }

        [Test]
        public void PlayReadsTheSampleBattlefieldFromTheBuiltScene()
        {
            var bootstrap = DemoSceneBuilder.PopulateScene(_scene);
            var problems = new List<string>();

            var content = Bootstrap.LoadContent(bootstrap.Data.WithResources(ResourcePaths.Folder), problems);

            Assert.That(problems, Is.Empty);
            Assert.That(SceneBuilder.ChooseMap(content, bootstrap.MapId).Id, Is.EqualTo(DemoDataTests.MapId));
        }
    }
}
