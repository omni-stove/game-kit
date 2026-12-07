using System.Collections.Generic;
using System.Text.RegularExpressions;
using Adv.Core;
using Adv.Runtime;
using GameKit.Core;
using GameKit.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Adv.Tests
{
    // タイトル・セーブ・ロードを、Play と同じく Tick に操作を渡して進める。保存はメモリに置き、ディスクのセーブに触れない。
    public sealed class SaveTests
    {
        private const string Prefix = "test-slot-";

        private readonly List<string> _logs = new List<string>();
        private readonly List<Bootstrap> _bootstraps = new List<Bootstrap>();
        private MemoryStorage _storage;
        private Camera _camera;

        [SetUp]
        public void SetUp()
        {
            _storage = new MemoryStorage();
            _camera = new GameObject("Camera").AddComponent<Camera>();
            _logs.Clear();
            Application.logMessageReceived += OnLog;
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= OnLog;
            foreach (var bootstrap in _bootstraps)
            {
                if (bootstrap != null)
                {
                    Object.DestroyImmediate(bootstrap.gameObject);
                }
            }

            _bootstraps.Clear();
            if (_camera != null)
            {
                Object.DestroyImmediate(_camera.gameObject);
            }
        }

        [Test]
        public void WithoutSavesTheTitleOffersOnlyANewGameAndCannotBeClosed()
        {
            var bootstrap = Create();

            bootstrap.Open(TestNovel.Read());

            Assert.That(bootstrap.IsAtTitle, Is.True);
            Assert.That(bootstrap.Menu, Is.EqualTo(Bootstrap.MenuKind.Title));
            Assert.That(bootstrap.MenuIds, Is.EqualTo(new[] { "newGame" }));
            Assert.That(bootstrap.Progress, Is.Null, "no case is played at the title");
            Assert.That(_logs, Does.Contain("[Adv] back at the title"));
            var menu = (StandInListMenuView)bootstrap.MenuView;
            Assert.That(menu.IsVisible, Is.True);
            Assert.That(menu.Title, Is.EqualTo(ScreenKeys.DefaultTitle));
            Assert.That(menu.Labels, Is.EqualTo(new[] { ScreenKeys.DefaultNewGame }));
            Assert.That(menu.Selected, Is.EqualTo(0));
            Assert.That(menu.Covers, Is.False, "the adventure's lists are drawn over the stage, not over a shade");

            bootstrap.Tick(NovelCommand.Cancel, 0f);
            bootstrap.Tick(NovelCommand.Menu, 0f);
            bootstrap.Tick(NovelCommand.System, 0f);
            bootstrap.Tick(NovelCommand.Backlog, 0f);
            Assert.That(bootstrap.IsAtTitle, Is.True, "the title stays until something is chosen");

            bootstrap.Tick(NovelCommand.Advance, 0f);

            Assert.That(bootstrap.IsAtTitle, Is.False);
            Assert.That(bootstrap.IsMenuOpen, Is.False);
            Assert.That(bootstrap.Novel.Stage.Id, Is.EqualTo("opening"));
            Assert.That(bootstrap.Window.Flow.Line.LineKey, Is.EqualTo("line.1"));
        }

        [Test]
        public void SavingMidLineAndContinuingFromTheTitleResumesAtThatLine()
        {
            var first = Create();
            first.Begin(TestNovel.Read());
            NextLine(first);
            Assert.That(first.Window.Flow.Line.LineKey, Is.EqualTo("line.2"));

            first.Tick(NovelCommand.System, 0f);

            Assert.That(first.Menu, Is.EqualTo(Bootstrap.MenuKind.System));
            Assert.That(first.MenuIds, Is.EqualTo(new[] { "save", "toTitle" }), "nothing to load yet");
            Assert.That(first.Window.enabled, Is.False, "the line waits while the list is open");

            first.Tick(NovelCommand.Advance, 0f);
            Assert.That(first.Menu, Is.EqualTo(Bootstrap.MenuKind.SaveSlots));
            Assert.That(first.MenuIds, Is.EqualTo(new[] { "1", "2", "3" }));
            first.Tick(NovelCommand.Advance, 0f);

            Assert.That(_logs, Does.Contain("[Adv] saved to slot 1 at chapter 'ch1' stage 'opening'"));
            Assert.That(_storage.Files.ContainsKey(Prefix + "1"), Is.True);
            Assert.That(first.IsMenuOpen, Is.False);
            Assert.That(first.Window.enabled, Is.True);

            var second = Create();
            second.Open(TestNovel.Read());
            Assert.That(second.MenuIds, Is.EqualTo(new[] { "continue", "load", "newGame" }));

            second.Tick(NovelCommand.Advance, 0f);

            Assert.That(_logs, Does.Contain("[Adv] loaded slot 1 at chapter 'ch1' stage 'opening'"));
            Assert.That(second.IsAtTitle, Is.False);
            Assert.That(second.Novel.Stage.Id, Is.EqualTo("opening"));
            Assert.That(second.Window.Flow.Line.LineKey, Is.EqualTo("line.2"));
            Assert.That(second.Window.Flow.WasRead, Is.True, "the read lines come back with the save");
            Assert.That(second.Progress.Evidence.Has("knife"), Is.True);
            Assert.That(second.Stage.PlaceId, Is.EqualTo("cellar"));
        }

        [Test]
        public void TheSlotRowsShowTheChapterNameFromTheTable()
        {
            var bootstrap = Create();
            var table = new StringTable(new Dictionary<string, string>
            {
                [ScreenKeys.DefaultSlot] = "{0}: {1}",
                [ScreenKeys.DefaultEmptySlot] = "{0}: -",
                [ScreenKeys.DefaultBrokenSlot] = "{0}: ?",
                ["chapter.1"] = "One",
            });
            bootstrap.Use(new TextLookup(() => table));
            _storage.Files[Prefix + "3"] = "not a save";
            bootstrap.Begin(TestNovel.Read());
            Assert.That(bootstrap.Save(2), Is.True);

            bootstrap.Tick(NovelCommand.System, 0f);
            bootstrap.Tick(NovelCommand.Advance, 0f);

            Assert.That(((StandInListMenuView)bootstrap.MenuView).Labels, Is.EqualTo(new[] { "1: -", "2: One", "3: ?" }));

            bootstrap.Tick(NovelCommand.Cancel, 0f);
            Assert.That(bootstrap.Menu, Is.EqualTo(Bootstrap.MenuKind.System), "cancelling goes back one list");
            Assert.That(bootstrap.MenuIds, Is.EqualTo(new[] { "save", "load", "toTitle" }));
            bootstrap.Tick(NovelCommand.Down, 0f);
            bootstrap.Tick(NovelCommand.Advance, 0f);
            Assert.That(bootstrap.Menu, Is.EqualTo(Bootstrap.MenuKind.LoadSlots));
            Assert.That(bootstrap.MenuIds, Is.EqualTo(new[] { "2" }), "only the slots with a save can be loaded");

            bootstrap.Tick(NovelCommand.System, 0f);
            Assert.That(bootstrap.IsMenuOpen, Is.False, "the system key closes every list it opened");
        }

        [Test]
        public void NothingIsSavedWhileAnInvestigationScriptRuns()
        {
            var bootstrap = Create();
            bootstrap.Begin(TestTrial.Read());
            bootstrap.Tick(NovelCommand.Advance, 0f);
            Assert.That(bootstrap.Script, Is.Not.Null);

            Assert.That(bootstrap.CanSave, Is.False);
            bootstrap.Tick(NovelCommand.System, 0f);
            Assert.That(bootstrap.MenuIds, Is.EqualTo(new[] { "toTitle" }));
            Assert.That(bootstrap.Save(1), Is.False);
            Assert.That(_logs, Has.Some.StartsWith("[Adv] could not save to slot 1"));
            Assert.That(_storage.Files, Is.Empty);

            bootstrap.Tick(NovelCommand.System, 0f);
            FinishScript(bootstrap);
            Assert.That(bootstrap.CanSave, Is.True, "the investigation can be saved between scripts");
        }

        [Test]
        public void GoingBackToTheTitleLeavesTheCase()
        {
            var bootstrap = Create();
            bootstrap.Begin(TestNovel.Read());
            bootstrap.Save(1);

            bootstrap.Tick(NovelCommand.System, 0f);
            bootstrap.Tick(NovelCommand.Up, 0f);
            Assert.That(bootstrap.MenuIds[bootstrap.MenuSelected], Is.EqualTo("toTitle"));
            bootstrap.Tick(NovelCommand.Advance, 0f);

            Assert.That(bootstrap.IsAtTitle, Is.True);
            Assert.That(bootstrap.Novel, Is.Null);
            Assert.That(bootstrap.Script, Is.Null);
            Assert.That(bootstrap.Window.Runner, Is.Null);
            Assert.That(bootstrap.CanSave, Is.False);

            bootstrap.Tick(NovelCommand.Down, 0f);
            bootstrap.Tick(NovelCommand.Advance, 0f);
            Assert.That(bootstrap.Menu, Is.EqualTo(Bootstrap.MenuKind.LoadSlots));
            bootstrap.Tick(NovelCommand.Cancel, 0f);
            Assert.That(bootstrap.Menu, Is.EqualTo(Bootstrap.MenuKind.Title));
        }

        [Test]
        public void ABrokenOrForeignSaveIsRefusedAndTheCaseGoesOn()
        {
            var bootstrap = Create();
            bootstrap.Begin(TestNovel.Read());
            var progress = bootstrap.Progress;
            _storage.Files[Prefix + "1"] = "not a save";
            bootstrap.Saves.Save(2, "ch1", "{\"version\":1}", System.DateTime.UtcNow);
            bootstrap.Saves.Save(3, "ch9", CaseSaveJson.ToJson(new CaseState("ch9", "opening"), new StoryReadLog()), System.DateTime.UtcNow);
            LogAssert.Expect(LogType.Error, new Regex(@"^\[Adv\] could not load slot 2: "));
            LogAssert.Expect(LogType.Error, new Regex(@"^\[Adv\] could not load slot 3: .*ch9"));

            Assert.That(bootstrap.Load(1), Is.False);
            Assert.That(bootstrap.Load(2), Is.False);
            Assert.That(bootstrap.Load(3), Is.False);

            Assert.That(_logs, Has.Some.StartsWith("[Adv] could not load slot 1: "));
            Assert.That(bootstrap.Progress, Is.SameAs(progress), "the case being played is kept");
            Assert.That(bootstrap.Novel.Stage.Id, Is.EqualTo("opening"));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => bootstrap.Load(4));
        }

        [Test]
        public void FinishingTheCaseGoesBackToTheTitle()
        {
            var bootstrap = Create();
            bootstrap.Begin(TestTrial.Read(TestTrial.SearchThenNovel));
            bootstrap.Tick(NovelCommand.Advance, 0f);
            FinishScript(bootstrap);
            FinishScript(bootstrap);

            Assert.That(_logs, Does.Contain("[Adv] the case is finished"));
            Assert.That(bootstrap.Progress.IsFinished, Is.True);
            Assert.That(bootstrap.IsAtTitle, Is.True);
            Assert.That(bootstrap.MenuIds, Is.EqualTo(new[] { "newGame" }));
        }

        private Bootstrap Create()
        {
            var bootstrap = new GameObject("Adv").AddComponent<Bootstrap>();
            bootstrap.Wire(null, null, _camera);
            bootstrap.UseSaves(new StorySaveSlots(_storage, new StorySaveSlotSpec(3, Prefix)));
            _bootstraps.Add(bootstrap);
            return bootstrap;
        }

        private static void NextLine(Bootstrap bootstrap)
        {
            var runner = bootstrap.Novel.Runner;
            var index = runner.Index;
            for (var i = 0; i < 3 && bootstrap.Novel != null && ReferenceEquals(bootstrap.Novel.Runner, runner) && runner.Index == index; i++)
            {
                bootstrap.Tick(NovelCommand.Advance, 0f);
            }
        }

        private static void FinishScript(Bootstrap bootstrap)
        {
            var script = bootstrap.Script;
            for (var i = 0; i < 20 && script != null && ReferenceEquals(bootstrap.Script, script); i++)
            {
                bootstrap.Tick(NovelCommand.Advance, 0f);
            }
        }

        private void OnLog(string condition, string stackTrace, LogType type)
        {
            _logs.Add(condition);
        }
    }
}
