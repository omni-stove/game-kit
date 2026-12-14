using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Adv.Core;
using Adv.Runtime;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using Match = System.Text.RegularExpressions.Match;
using Object = UnityEngine.Object;

namespace Adv.Tests
{
    // Resources/Adv の事件を、Play と同じく Tick に操作を渡して最初から最後まで遊ぶ。途中で保存し、別のブートストラップのタイトルから続ける。
    public sealed class ShippedCaseTests
    {
        private static readonly Regex _keyItems = new Regex("\"(?:nameKey|descriptionKey|lineKey|speakerKey|promptKey|textKey)\"\\s*:\\s*\"([^\"]+)\"");

        private static readonly string[] _caseFiles =
        {
            CaseFiles.CharactersFile, CaseFiles.PlacesFile, CaseFiles.EvidenceFile, CaseFiles.ScriptsFile, CaseFiles.ChaptersFile,
        };

        private readonly List<string> _logs = new List<string>();
        private readonly List<Bootstrap> _bootstraps = new List<Bootstrap>();
        private Camera _camera;

        [SetUp]
        public void SetUp()
        {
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
        public void EveryFileIsInResources()
        {
            var data = ResourcePaths.DataFilesIn(ResourcePaths.Folder);

            foreach (var name in ResourcePaths.DataFileNames)
            {
                Assert.That(data.IsSet(name), Is.True, name);
            }
        }

        [Test]
        public void TheCaseGoesFromANovelThroughAnInvestigationToAConfrontationAndAnEnding()
        {
            var content = Bootstrap.LoadContent(ResourcePaths.DataFilesIn(ResourcePaths.Folder));

            Assert.That(content.Chapters, Has.Count.EqualTo(1));
            Assert.That(content.Chapters[0].Stages.Select(s => s.Type), Is.EqualTo(new[] { "novel", "investigation", "novel", "confrontation", "ending" }));
        }

        [Test]
        public void TheStringsHoldEveryKeyTheCaseAndTheScreensName()
        {
            var data = ResourcePaths.DataFilesIn(ResourcePaths.Folder);
            var table = GameKit.Runtime.TextTableLoader.LoadSingle(data[ResourcePaths.StringsFile], Log.Tag);
            Assert.That(table, Is.Not.Null);

            var keys = new HashSet<string>();
            foreach (var file in _caseFiles)
            {
                foreach (Match match in _keyItems.Matches(data[file].text))
                {
                    keys.Add(match.Groups[1].Value);
                }
            }

            var screens = new ScreenKeys();
            foreach (var property in typeof(ScreenKeys).GetProperties().Where(p => p.PropertyType == typeof(string)))
            {
                keys.Add((string)property.GetValue(screens));
            }

            Assert.That(keys, Has.Count.GreaterThan(40));
            Assert.That(keys.Where(key => !table.Contains(key)), Is.Empty);
        }

        [Test]
        public void TheSaveSlotsAreTheKits()
        {
            var spec = StorySaveSlotJson.Parse(ResourcePaths.DataFilesIn(ResourcePaths.Folder)[ResourcePaths.SaveSlotsFile].text, "save-slots");

            Assert.That(spec.SlotCount, Is.EqualTo(3));
            Assert.That(spec.SlotPrefix, Is.EqualTo("adv-slot-"));
        }

        [Test]
        public void TheCaseIsPlayedToTheEndWithASaveInTheMiddle()
        {
            var content = Bootstrap.LoadContent(ResourcePaths.DataFilesIn(ResourcePaths.Folder));
            var storage = new MemoryStorage();
            var first = Create(storage);
            first.Begin(content);

            FinishScripts(first);
            Assert.That(first.Investigation, Is.Not.Null);
            Assert.That(first.Investigation.Place.PlaceId, Is.EqualTo("shop"));

            Examine(first, 1);
            Assert.That(first.Progress.Evidence.Has("ledger"), Is.True);

            first.Tick(NovelCommand.Menu, 0f);
            Assert.That(first.MenuIds, Is.EqualTo(new[] { "talk", "evidence" }), "the storeroom is closed until the owner mentions it");
            first.Tick(NovelCommand.Advance, 0f);
            Assert.That(first.MenuIds, Is.EqualTo(new[] { "owner" }));
            first.Tick(NovelCommand.Advance, 0f);
            Assert.That(first.MenuIds, Is.EqualTo(new[] { "watch", "clerk" }));
            first.Tick(NovelCommand.Down, 0f);
            first.Tick(NovelCommand.Advance, 0f);
            FinishScripts(first);
            Assert.That(first.Progress.Flags.Get("heard.storeroom"), Is.EqualTo(1));

            first.Tick(NovelCommand.System, 0f);
            first.Tick(NovelCommand.Advance, 0f);
            first.Tick(NovelCommand.Advance, 0f);
            Assert.That(_logs, Does.Contain("[Adv] saved to slot 1 at chapter 'watch' stage 'search'"));

            var second = Create(storage);
            second.Open(content);
            second.Tick(NovelCommand.Advance, 0f);
            Assert.That(_logs, Does.Contain("[Adv] loaded slot 1 at chapter 'watch' stage 'search'"));
            Assert.That(second.Investigation, Is.Not.Null);
            Assert.That(second.Progress.Evidence.Has("ledger"), Is.True);

            second.Tick(NovelCommand.Menu, 0f);
            Assert.That(second.MenuIds, Is.EqualTo(new[] { "move", "talk", "evidence" }));
            second.Tick(NovelCommand.Advance, 0f);
            Assert.That(second.MenuIds, Is.EqualTo(new[] { "storeroom" }));
            second.Tick(NovelCommand.Advance, 0f);
            Assert.That(second.Investigation.Place.PlaceId, Is.EqualTo("storeroom"));

            Examine(second, 1);
            FinishScripts(second);
            Assert.That(_logs, Does.Contain("[Adv] stage 'search' finished"));
            Assert.That(_logs, Does.Contain("[Adv] stage 'gather' finished"));
            Assert.That(second.Confrontation, Is.Not.Null);

            // 「今朝 10 時に開けた」の文に、今朝 9 時付けの預かり証を突き付ける。
            second.Tick(NovelCommand.Right, 0f);
            second.Tick(NovelCommand.Present, 0f);
            Assert.That(second.MenuIds, Is.EqualTo(new[] { "ledger", "receipt" }));
            second.Tick(NovelCommand.Down, 0f);
            second.Tick(NovelCommand.Advance, 0f);
            Assert.That(_logs, Does.Contain("[Adv] stage 'trial' presented 'receipt' at 'open': correct (gauge 3/3)"));
            FinishScripts(second);
            Assert.That(second.Confrontation.Part.Kind, Is.EqualTo(ConfrontationPartKind.Deduction));

            // どの空欄も 2 つ目の候補が正しい。
            for (var blank = 0; blank < 3; blank++)
            {
                second.Tick(NovelCommand.Advance, 0f);
                second.Tick(NovelCommand.Down, 0f);
                second.Tick(NovelCommand.Advance, 0f);
                second.Tick(NovelCommand.Down, 0f);
            }

            Assert.That(second.Deduction, Is.EqualTo(new[] { 1, 1, 1 }));
            second.Tick(NovelCommand.Advance, 0f);
            Assert.That(_logs, Does.Contain("[Adv] stage 'trial' deduced 'culprit': correct (gauge 3/3)"));
            FinishScripts(second);

            Assert.That(_logs, Does.Contain("[Adv] chapter 'watch' stage 'verdict' (ending) started"));
            Assert.That(_logs, Does.Contain("[Adv] the case is finished"));
            Assert.That(second.Progress.IsFinished, Is.True);
            Assert.That(second.IsAtTitle, Is.True, "the title comes back after the ending");
            Assert.That(second.MenuIds, Is.EqualTo(new[] { "continue", "load", "newGame" }));
        }

        private Bootstrap Create(MemoryStorage storage)
        {
            var bootstrap = new GameObject("Adv").AddComponent<Bootstrap>();
            bootstrap.Wire(null, null, _camera);
            bootstrap.UseSaves(new StorySaveSlots(storage, new StorySaveSlotSpec(3, "shipped-slot-")));
            _bootstraps.Add(bootstrap);
            return bootstrap;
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

        // 選択肢では最初の項目を選び、段階をまたいで続く台詞もすべて送る。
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
    }
}
