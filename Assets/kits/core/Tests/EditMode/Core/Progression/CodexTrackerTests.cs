using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    // 段階は seen < defeated < obtained。魔物は defeated で、道具は最後の obtained で埋まる。
    public sealed class CodexTrackerTests
    {
        private const string _seen = "seen";
        private const string _defeated = "defeated";
        private const string _obtained = "obtained";
        private const string _monsters = "monsters";
        private const string _items = "items";

        private static readonly CodexSpec _spec = new CodexSpec(
            new[]
            {
                new CodexEntryDefinition("slime", _monsters, "codex.slime", "codex.slime.text", "icon-slime", _defeated),
                new CodexEntryDefinition("bat", _monsters, "codex.bat", "codex.bat.text", "icon-bat", _defeated),
                new CodexEntryDefinition("dragon", _monsters, "codex.dragon", "codex.dragon.text", "icon-dragon", _defeated),
                new CodexEntryDefinition("potion", _items, "codex.potion", "codex.potion.text", "icon-potion"),
                new CodexEntryDefinition("sword", _items, "codex.sword", "codex.sword.text", "icon-sword"),
            },
            new[] { _seen, _defeated, _obtained });

        private readonly CodexTracker _tracker = new CodexTracker(_spec);

        [Test]
        public void RecordingTheSameStageTwiceTellsOnce()
        {
            var raised = new List<CodexDiscovery>();

            var once = _tracker.Record(CodexRecord.Empty, "slime", _seen, raised);
            var twice = _tracker.Record(once, "slime", _seen, raised);

            Assert.That(raised.Count, Is.EqualTo(1));
            Assert.That(raised[0].Entry, Is.SameAs(_spec.Find("slime")));
            Assert.That(raised[0].PreviousStage, Is.Null);
            Assert.That(raised[0].IsFirst, Is.True);
            Assert.That(raised[0].Stage, Is.EqualTo(_seen));
            Assert.That(raised[0].Completed, Is.False);
            Assert.That(twice, Is.SameAs(once));
            Assert.That(once.StageOf("slime"), Is.EqualTo(_seen));
        }

        [Test]
        public void OnlyARaisedStageTells()
        {
            var raised = new List<CodexDiscovery>();

            var seen = _tracker.Record(CodexRecord.Empty, "slime", _seen, raised);
            var defeated = _tracker.Record(seen, "slime", _defeated, raised);
            var lower = _tracker.Record(defeated, "slime", _seen, raised);
            var beyond = _tracker.Record(defeated, "slime", _obtained, raised);

            Assert.That(raised.Count, Is.EqualTo(3));
            Assert.That(raised[1].PreviousStage, Is.EqualTo(_seen));
            Assert.That(raised[1].Stage, Is.EqualTo(_defeated));
            Assert.That(raised[1].IsFirst, Is.False);
            Assert.That(raised[1].Completed, Is.True, "the slime completes when defeated");
            Assert.That(lower, Is.SameAs(defeated), "a lower stage keeps the record");
            Assert.That(raised[2].Stage, Is.EqualTo(_obtained));
            Assert.That(raised[2].Completed, Is.False, "an entry completes only once");
            Assert.That(beyond.StageOf("slime"), Is.EqualTo(_obtained));
        }

        [Test]
        public void SkippingAStageRaisesStraightToIt()
        {
            var raised = new List<CodexDiscovery>();

            var record = _tracker.Record(CodexRecord.Empty, "potion", _obtained, raised);

            Assert.That(raised.Count, Is.EqualTo(1));
            Assert.That(raised[0].IsFirst, Is.True);
            Assert.That(raised[0].Completed, Is.True);
            Assert.That(_tracker.StageIndexOf(record, "potion"), Is.EqualTo(2));
            Assert.That(_tracker.IsComplete(record, _spec.Find("potion")), Is.True);
            Assert.That(_tracker.IsComplete(record, _spec.Find("sword")), Is.False);
        }

        [Test]
        public void AnEntryNotInTheCodexIsNotRecorded()
        {
            var raised = new List<CodexDiscovery>();

            var record = _tracker.Record(CodexRecord.Empty, "ghost", _seen, raised);

            Assert.That(record, Is.SameAs(CodexRecord.Empty));
            Assert.That(raised, Is.Empty);
        }

        [Test]
        public void BadArgumentsAreRefused()
        {
            var raised = new List<CodexDiscovery>();

            Assert.Throws<ArgumentException>(() => _tracker.Record(CodexRecord.Empty, "slime", "caught", raised));
            Assert.Throws<ArgumentException>(() => _tracker.Record(CodexRecord.Empty, "ghost", "caught", raised));
            Assert.Throws<ArgumentException>(() => _tracker.Record(CodexRecord.Empty, " ", _seen, raised));
            Assert.Throws<ArgumentException>(() => _tracker.Record(CodexRecord.Empty, "slime", null, raised));
            Assert.Throws<ArgumentNullException>(() => _tracker.Record(null, "slime", _seen, raised));
            Assert.Throws<ArgumentNullException>(() => _tracker.Record(CodexRecord.Empty, "slime", _seen, null));
            Assert.Throws<ArgumentNullException>(() => _tracker.Progress(null));
            Assert.Throws<ArgumentNullException>(() => new CodexTracker(null));
            Assert.That(raised, Is.Empty);
        }

        [Test]
        public void EachCategoryReportsItsCompletionRate()
        {
            var raised = new List<CodexDiscovery>();
            var record = CodexRecord.Empty;
            record = _tracker.Record(record, "slime", _defeated, raised);
            record = _tracker.Record(record, "bat", _seen, raised);
            record = _tracker.Record(record, "potion", _obtained, raised);
            record = _tracker.Record(record, "sword", _seen, raised);

            var progress = _tracker.Progress(record);

            Assert.That(progress.Count, Is.EqualTo(2));
            Assert.That(progress[0], Is.EqualTo(new CodexProgress(_monsters, 3, 2, 1)));
            Assert.That(progress[0].Fraction, Is.EqualTo(1f / 3f).Within(1e-6f));
            Assert.That(progress[1], Is.EqualTo(new CodexProgress(_items, 2, 2, 1)));
            Assert.That(progress[1].Fraction, Is.EqualTo(0.5f));
            Assert.That(progress[1].ToString(), Is.EqualTo("items 1/2 discovered=2"));
            Assert.That(_tracker.ProgressOf(record, "quests"), Is.EqualTo(new CodexProgress("quests", 0, 0, 0)));
            Assert.That(_tracker.ProgressOf(record, "quests").Fraction, Is.Zero);
            Assert.That(_tracker.ProgressOf(CodexRecord.Empty, _monsters).Fraction, Is.Zero);
        }

        [Test]
        public void ACompletedCategoryIsWhole()
        {
            var raised = new List<CodexDiscovery>();
            var record = CodexRecord.Empty;
            record = _tracker.Record(record, "potion", _obtained, raised);
            record = _tracker.Record(record, "sword", _obtained, raised);

            Assert.That(_tracker.ProgressOf(record, _items).Fraction, Is.EqualTo(1f));
        }

        [Test]
        public void RecordsOutsideTheDefinitionsStayButDoNotCount()
        {
            var saved = new CodexRecord(new[]
            {
                new CodexMark("removed", _seen),
                new CodexMark("slime", "renamed-stage"),
            });
            var raised = new List<CodexDiscovery>();

            Assert.That(_tracker.Progress(saved)[0], Is.EqualTo(new CodexProgress(_monsters, 3, 0, 0)));
            Assert.That(_tracker.StageIndexOf(saved, "slime"), Is.EqualTo(-1));

            var rewritten = _tracker.Record(saved, "slime", _seen, raised);

            Assert.That(raised.Count, Is.EqualTo(1));
            Assert.That(raised[0].PreviousStage, Is.EqualTo("renamed-stage"));
            Assert.That(rewritten.StageOf("slime"), Is.EqualTo(_seen));
            Assert.That(rewritten.StageOf("removed"), Is.EqualTo(_seen));
        }

        [Test]
        public void TheRecordReadsBackToTheSameProgress()
        {
            var raised = new List<CodexDiscovery>();
            var record = CodexRecord.Empty;
            record = _tracker.Record(record, "slime", _defeated, raised);
            record = _tracker.Record(record, "potion", _seen, raised);

            var read = CodexRecord.FromJson(record.ToJson());

            Assert.That(read, Is.EqualTo(record));
            Assert.That(_tracker.Progress(read), Is.EqualTo(_tracker.Progress(record)));
            Assert.That(_tracker.Record(read, "slime", _defeated, raised), Is.SameAs(read), "a restored stage does not tell again");
            Assert.That(raised.Count, Is.EqualTo(2));
        }
    }
}
