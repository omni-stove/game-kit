using System;
using System.Linq;
using Adv.Editor;
using Adv.Runtime;
using GameKit.Runtime;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Adv.Tests
{
    // シーンを保存する Build はプロジェクトのファイルを書き換えるので、-executeMethod Adv.Editor.SceneBuilder.Build で確かめる。
    public sealed class SceneBuilderTests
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
        public void TheMenuAndTheArgumentAreTheDocumentedOnes()
        {
            Assert.That(SceneBuilder.MenuPath, Is.EqualTo("Tools/Game Kit/Adv/Build Scene"));
            Assert.That(SceneBuilder.ScenePathArgument, Is.EqualTo("-advScenePath"));
            Assert.That(typeof(SceneBuilder).GetMethod(nameof(SceneBuilder.Build), Type.EmptyTypes), Is.Not.Null, "-executeMethod Adv.Editor.SceneBuilder.Build");
        }

        [Test]
        public void ReadsTheScenePathArgument()
        {
            Assert.That(SceneBuilder.ResolveScenePath(new[] { "Unity", "-batchmode" }), Is.EqualTo(SceneBuilder.DefaultScenePath));
            Assert.That(SceneBuilder.ResolveScenePath(null), Is.EqualTo(SceneBuilder.DefaultScenePath));
            Assert.That(
                SceneBuilder.ResolveScenePath(new[] { "Unity", SceneBuilder.ScenePathArgument, @"Assets\Scenes\Case.unity", "-quit" }),
                Is.EqualTo("Assets/Scenes/Case.unity"));
            Assert.Throws<ArgumentException>(() => SceneBuilder.ResolveScenePath(new[] { SceneBuilder.ScenePathArgument }));
            Assert.Throws<ArgumentException>(() => SceneBuilder.ResolveScenePath(new[] { SceneBuilder.ScenePathArgument, "-quit" }));
            Assert.Throws<ArgumentException>(() => SceneBuilder.ResolveScenePath(new[] { SceneBuilder.ScenePathArgument, "Case.unity" }));
            Assert.Throws<ArgumentException>(() => SceneBuilder.ResolveScenePath(new[] { SceneBuilder.ScenePathArgument, "Assets/../Case.unity" }));
            Assert.Throws<ArgumentException>(() => SceneBuilder.ResolveScenePath(
                new[] { SceneBuilder.ScenePathArgument, "Assets/A.unity", SceneBuilder.ScenePathArgument, "Assets/B.unity" }));
        }

        [Test]
        public void TheDefaultScenePathIsCheckedBeforeTheArguments()
        {
            Assert.Throws<ArgumentException>(() => SceneBuilder.ResolveScenePath(new[] { "Unity" }, SceneBuilder.ScenePathArgument, "Case.unity"));
            Assert.Throws<ArgumentException>(
                () => SceneBuilder.ResolveScenePath(new[] { SceneBuilder.ScenePathArgument, "Assets/Case.unity" }, SceneBuilder.ScenePathArgument, "Assets/../Case.unity"));
            Assert.That(SceneBuilder.Kind, Is.EqualTo("adv"));
        }

        [Test]
        public void TheBootstrapFieldsHoldTheGivenDataFilesAndNullLeavesThemEmpty()
        {
            var kit = ResourcePaths.DataFilesIn(ResourcePaths.Folder);

            var bootstrap = SceneBuilder.PopulateScene(_scene, SceneBuilder.LoadContent(kit), kit);

            Assert.That(bootstrap.Data.Names, Is.EqualTo(ResourcePaths.DataFileNames));
            foreach (var name in ResourcePaths.DataFileNames)
            {
                Assert.That(bootstrap.Data[name], Is.SameAs(kit[name]), name);
            }

            bootstrap.UseData(null);
            foreach (var name in ResourcePaths.DataFileNames)
            {
                Assert.That(bootstrap.Data.IsSet(name), Is.False, name);
            }

            Assert.That(ResourcePaths.CaseSourceName(Adv.Core.CaseFiles.ChaptersFile), Is.EqualTo("Adv/chapters.json"));
        }

        [Test]
        public void TheSceneHoldsTheCameraAndTheBootstrapWithItsWindowAndStage()
        {
            var bootstrap = SceneBuilder.PopulateScene(_scene, SceneBuilder.LoadContent());

            var roots = _scene.GetRootGameObjects();
            Assert.That(roots.Select(r => r.name), Is.EqualTo(new[] { SceneBuilder.CameraName, SceneBuilder.BootstrapName }));
            Assert.That(roots[0].CompareTag(SceneBuilder.MainCameraTag), Is.True);
            Assert.That(bootstrap.Camera, Is.SameAs(roots[0].GetComponent<Camera>()));
            Assert.That(bootstrap.Window, Is.Not.Null);
            Assert.That(bootstrap.Window.name, Is.EqualTo(SceneBuilder.WindowName));
            Assert.That(bootstrap.Window.transform.parent, Is.SameAs(bootstrap.transform));
            Assert.That(bootstrap.Stage, Is.Not.Null);
            Assert.That(bootstrap.Stage.transform.parent, Is.SameAs(bootstrap.transform));
            Assert.That(bootstrap.Window.gameObject.scene, Is.EqualTo(_scene));
        }

        // Awake は EditMode で呼ばれないので、Awake と同じ埋め方で欄から読み、Begin で始めて Play と同じ事件になるかを見る。
        [Test]
        public void PlayReadsTheKitCaseFromResources()
        {
            var bootstrap = SceneBuilder.PopulateScene(_scene, SceneBuilder.LoadContent());

            var data = ResourcePaths.WithKitFiles(bootstrap.Data);
            bootstrap.Begin(Bootstrap.LoadContent(data));

            Assert.That(data.IsSet(ResourcePaths.StringsFile), Is.True);
            Assert.That(data.IsSet(ResourcePaths.SaveSlotsFile), Is.True);
            Assert.That(data.IsSet(ResourcePaths.InputActionsFile), Is.True);
            Assert.That(bootstrap.Progress.Chapter.Id, Is.EqualTo("watch"));
            Assert.That(bootstrap.Novel.Stage.Id, Is.EqualTo("opening"));
            Assert.That(bootstrap.Window, Is.InstanceOf<MessageWindow>());
        }
    }
}
