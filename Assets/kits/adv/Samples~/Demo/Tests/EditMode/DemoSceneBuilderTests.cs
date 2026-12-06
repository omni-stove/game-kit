using System;
using System.Collections.Generic;
using Adv.Editor;
using Adv.Runtime;
using Adv.Samples.Demo.Editor;
using GameKit.Core;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Adv.Samples.Demo.Tests
{
    // シーンを保存する Build はプロジェクトのファイルを書き換えるので、-executeMethod Adv.Samples.Demo.Editor.DemoSceneBuilder.Build で確かめる。
    public sealed class DemoSceneBuilderTests
    {
        private readonly List<string> _logs = new List<string>();
        private Scene _scene;

        [SetUp]
        public void SetUp()
        {
            _scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            _logs.Clear();
            Application.logMessageReceived += OnLog;
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= OnLog;
            if (_scene.IsValid())
            {
                EditorSceneManager.CloseScene(_scene, true);
            }
        }

        [Test]
        public void TheSampleRootIsThreeFoldersAboveTheEditorAsmdef()
        {
            Assert.That(
                DemoSceneBuilder.RootOf("Assets/Samples/Adventure Kit/0.1.0/Demo/Scripts/Editor/Adv.Samples.Demo.Editor.asmdef"),
                Is.EqualTo("Assets/Samples/Adventure Kit/0.1.0/Demo"));
            Assert.That(
                DemoSceneBuilder.RootOf(@"Assets\Samples\Demo\Scripts\Editor\Adv.Samples.Demo.Editor.asmdef"),
                Is.EqualTo("Assets/Samples/Demo"));
            Assert.That(DemoSceneBuilder.RootOf("Packages/com.omnistove.game-kit.adv/Samples~/Demo/Scripts/Editor/A.asmdef"), Is.Null);
            Assert.That(DemoSceneBuilder.RootOf("Scripts/Editor/A.asmdef"), Is.Null);
            Assert.That(DemoSceneBuilder.RootOf(null), Is.Null);
        }

        [Test]
        public void TheDefaultSceneIsInTheSampleScenesFolder()
        {
            var root = DemoSceneBuilder.SampleRoot;
            Assume.That(root, Is.Not.Null, "the sample is imported under Assets");

            Assert.That(DemoSceneBuilder.DefaultScenePath, Is.EqualTo(root + "/Scenes/AdvDemo.unity"));
            Assert.That(DemoSceneBuilder.DefaultScenePath, Is.Not.EqualTo(SceneBuilder.DefaultScenePath), "the kit's scene is left alone");
            Assert.That(
                DemoSceneBuilder.ResolveScenePath(new[] { "Unity", "-batchmode", "-executeMethod", "Adv.Samples.Demo.Editor.DemoSceneBuilder.Build" }),
                Is.EqualTo(DemoSceneBuilder.DefaultScenePath));
            Assert.That(DemoSceneBuilder.ResolveScenePath(null), Is.EqualTo(DemoSceneBuilder.DefaultScenePath));
        }

        [Test]
        public void ReadsTheScenePathArgument()
        {
            Assume.That(DemoSceneBuilder.SampleRoot, Is.Not.Null, "the sample is imported under Assets");
            var args = new[] { "Unity", DemoSceneBuilder.ScenePathArgument, @"Assets\Scenes\Other.unity", "-quit" };

            Assert.That(DemoSceneBuilder.ScenePathArgument, Is.EqualTo("-advDemoScenePath"));
            Assert.That(DemoSceneBuilder.ResolveScenePath(args), Is.EqualTo("Assets/Scenes/Other.unity"));
            Assert.Throws<ArgumentException>(() => DemoSceneBuilder.ResolveScenePath(new[] { DemoSceneBuilder.ScenePathArgument, "Other.unity" }));
        }

        [Test]
        public void TheBootstrapHoldsTheSampleFiles()
        {
            var data = DemoSceneBuilder.LoadData();

            var bootstrap = DemoSceneBuilder.PopulateScene(_scene);

            var wired = bootstrap.Data;
            Assert.That(wired.Characters, Is.SameAs(data.Characters));
            Assert.That(wired.Places, Is.SameAs(data.Places));
            Assert.That(wired.Evidence, Is.SameAs(data.Evidence));
            Assert.That(wired.Scripts, Is.SameAs(data.Scripts));
            Assert.That(wired.Chapters, Is.SameAs(data.Chapters));
            Assert.That(wired.InputActions, Is.SameAs(data.InputActions));
            Assert.That(wired.Strings, Is.SameAs(data.Strings));
            Assert.That(wired.SaveSlots, Is.SameAs(data.SaveSlots));
        }

        // Awake は EditMode で呼ばれないので、Awake と同じ埋め方で欄から読み、Tick に操作を渡して Play と同じ手順でサンプルの事件を最後まで遊ぶ。
        [Test]
        public void PlayGoesThroughTheSampleCaseToTheEnd()
        {
            var bootstrap = DemoSceneBuilder.PopulateScene(_scene);
            var data = bootstrap.Data.WithResources();
            var table = Bootstrap.LoadStrings(data.Strings);
            bootstrap.Use(new TextLookup(() => table));
            bootstrap.UseSaves(new StorySaveSlots(new MemoryStorage(), StorySaveSlotJson.Parse(data.SaveSlots.text, data.SaveSlots.name)));
            bootstrap.Open(Bootstrap.LoadContent(data));

            var menu = (StandInMenuView)bootstrap.MenuView;
            Assert.That(menu.Title, Is.EqualTo("図書室の消えた地図"));
            Assert.That(menu.Rows, Is.EqualTo(new[] { "取材をはじめる" }));
            bootstrap.Tick(NovelCommand.Advance, 0f);
            Assert.That(bootstrap.Novel.Stage.Id, Is.EqualTo("intro"));
            FinishScripts(bootstrap);

            Examine(bootstrap, 0);
            Examine(bootstrap, 1);
            bootstrap.Tick(NovelCommand.Menu, 0f);
            bootstrap.Tick(NovelCommand.Advance, 0f);
            bootstrap.Tick(NovelCommand.Advance, 0f);
            Assert.That(bootstrap.MenuIds, Is.EqualTo(new[] { "atlas", "key" }));
            bootstrap.Tick(NovelCommand.Down, 0f);
            bootstrap.Tick(NovelCommand.Advance, 0f);
            FinishScripts(bootstrap);

            Assert.That(bootstrap.Save(1), Is.True);
            Assert.That(_logs, Does.Contain("[Adv] saved to slot 1 at chapter 'atlas' stage 'search'"));

            bootstrap.Tick(NovelCommand.Menu, 0f);
            Assert.That(bootstrap.MenuIds, Is.EqualTo(new[] { "move", "talk", "evidence" }));
            bootstrap.Tick(NovelCommand.Advance, 0f);
            bootstrap.Tick(NovelCommand.Advance, 0f);
            Assert.That(bootstrap.Investigation.Place.PlaceId, Is.EqualTo("archive"));
            Examine(bootstrap, 1);
            Assert.That(bootstrap.Confrontation, Is.Not.Null);

            // 「書庫には入っていない」の文に、鍵の貸出票を見せる。
            bootstrap.Tick(NovelCommand.Right, 0f);
            bootstrap.Tick(NovelCommand.Present, 0f);
            Assert.That(bootstrap.MenuIds, Is.EqualTo(new[] { "slip", "scrap", "cutter" }));
            bootstrap.Tick(NovelCommand.Advance, 0f);
            Assert.That(_logs, Does.Contain("[Adv] stage 'trial' presented 'slip' at 'never': correct (gauge 2/2)"));
            FinishScripts(bootstrap);

            bootstrap.Tick(NovelCommand.Advance, 0f);
            bootstrap.Tick(NovelCommand.Advance, 0f);
            bootstrap.Tick(NovelCommand.Down, 0f);
            bootstrap.Tick(NovelCommand.Advance, 0f);
            bootstrap.Tick(NovelCommand.Down, 0f);
            bootstrap.Tick(NovelCommand.Advance, 0f);
            bootstrap.Tick(NovelCommand.Down, 0f);
            Assert.That(bootstrap.Deduction, Is.EqualTo(new[] { 0, 1 }));
            bootstrap.Tick(NovelCommand.Advance, 0f);
            Assert.That(_logs, Does.Contain("[Adv] stage 'trial' deduced 'culprit': correct (gauge 2/2)"));
            FinishScripts(bootstrap);

            Assert.That(_logs, Does.Contain("[Adv] the case is finished"));
            Assert.That(bootstrap.IsAtTitle, Is.True);
            Assert.That(menu.Rows, Is.EqualTo(new[] { "取材の続き", "メモを開く", "取材をはじめる" }));
        }

        private static void Examine(Bootstrap bootstrap, int spot)
        {
            for (var i = 0; i < 10 && bootstrap.PointedSpot != spot; i++)
            {
                bootstrap.Tick(NovelCommand.Right, 0f);
            }

            Assert.That(bootstrap.PointedSpot, Is.EqualTo(spot));
            bootstrap.Tick(NovelCommand.Advance, 0f);
            FinishScripts(bootstrap);
        }

        private static void FinishScripts(Bootstrap bootstrap)
        {
            for (var i = 0; i < 200 && bootstrap.Script != null; i++)
            {
                bootstrap.Tick(NovelCommand.Advance, 0f);
            }

            Assert.That(bootstrap.Script, Is.Null, "every script was read to the end");
        }

        private void OnLog(string condition, string stackTrace, LogType type)
        {
            _logs.Add(condition);
        }

        private sealed class MemoryStorage : ISaveStorage
        {
            private readonly Dictionary<string, string> _files = new Dictionary<string, string>(StringComparer.Ordinal);

            public bool TryRead(string slot, out string text) => _files.TryGetValue(slot, out text);

            public void Write(string slot, string text) => _files[slot] = text;

            public void Delete(string slot) => _files.Remove(slot);
        }
    }
}
