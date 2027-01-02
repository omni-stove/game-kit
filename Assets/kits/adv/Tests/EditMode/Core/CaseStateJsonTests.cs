using System;
using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;

namespace Adv.Core.Tests
{
    public sealed class CaseStateJsonTests
    {
        // 定数配列を直接渡すと CA1861 になるので、欄に置く
        private static readonly string[] _knife = { "knife" };
        private static readonly string[] _knifeAndLetter = { "knife", "letter" };
        private static readonly string[] _letterAndKnife = { "letter", "knife" };
        private static readonly string[] _gun = { "gun" };

        [Test]
        public void TheStateIsWrittenAsOneLineInAFixedOrder()
        {
            var flags = new Dictionary<string, int> { ["zeta"] = 2, ["alpha"] = -1, ["unset"] = 0 };
            var state = new CaseState("ch1", "opening", 3, flags, _letterAndKnife);

            Assert.That(
                CaseStateJson.ToJson(state),
                Is.EqualTo("{\"version\":1,\"chapterId\":\"ch1\",\"stageId\":\"opening\",\"position\":3,"
                    + "\"flags\":{\"alpha\":-1,\"zeta\":2},\"evidence\":[\"letter\",\"knife\"]}"));
        }

        [Test]
        public void AStateOfTheCurrentVersionIsWrittenBackToTheSameText()
        {
            const string saved = "{\"version\":1,\"chapterId\":\"ch1\",\"stageId\":\"opening\",\"position\":3,"
                + "\"flags\":{\"alpha\":-1,\"zeta\":2},\"evidence\":[\"letter\",\"knife\"]}";

            Assert.That(CaseStateJson.ToJson(CaseStateJson.FromJson(saved)), Is.EqualTo(saved));
        }

        [Test]
        public void ANewerVersionIsRefusedWithTheVersionInTheMessage()
        {
            var e = Assert.Throws<FormatException>(() => CaseStateJson.FromJson(
                "{\"version\":2,\"chapterId\":\"ch1\",\"stageId\":\"opening\",\"position\":0,\"flags\":{},\"evidence\":[]}"));

            Assert.That(e.Message, Is.EqualTo("unsupported case state version: version 2 is newer than the current version 1"));
        }

        [Test]
        public void WritingTheStateAndReadingItBackGivesTheSameState()
        {
            var progress = new CaseProgress(TestCase.Read());
            progress.Start();
            TestCase.Runner(progress).Advance();
            progress.Evidence.Add("letter");
            progress.Flags.Set("suspicion", 7);
            var saved = progress.Save();

            var json = CaseStateJson.ToJson(saved);
            var read = CaseStateJson.FromJson(json);

            Assert.That(read.ChapterId, Is.EqualTo("ch1"));
            Assert.That(read.StageId, Is.EqualTo("opening"));
            Assert.That(read.Position, Is.EqualTo(3), "the runner stopped at the second line");
            Assert.That(read.Flags, Is.EqualTo(saved.Flags));
            Assert.That(read.Flags["metWitness"], Is.EqualTo(1));
            Assert.That(read.Flags["suspicion"], Is.EqualTo(7));
            Assert.That(read.EvidenceIds, Is.EqualTo(_knifeAndLetter));
            Assert.That(read.IsFinished, Is.False);
            Assert.That(CaseStateJson.ToJson(read), Is.EqualTo(json));
        }

        [Test]
        public void RestoringTheReadStateResumesAtTheSavedLine()
        {
            var content = TestCase.Read();
            var first = new CaseProgress(content);
            first.Start();
            TestCase.Runner(first).Advance();
            var json = CaseStateJson.ToJson(first.Save());

            var second = new CaseProgress(content);
            var added = new List<string>();
            second.Evidence.Added += added.Add;
            second.Restore(CaseStateJson.FromJson(json));

            Assert.That(second.Stage.Id, Is.EqualTo("opening"));
            Assert.That(TestCase.Runner(second).Line.LineKey, Is.EqualTo("line.opening.2"));
            Assert.That(second.Flags.Get("metWitness"), Is.EqualTo(1));
            Assert.That(second.Evidence.Ids, Is.EqualTo(_knife));
            Assert.That(added, Is.Empty, "restoring does not announce the evidence again");
            Assert.That(CaseStateJson.ToJson(second.Save()), Is.EqualTo(json));

            TestCase.Runner(second).Advance();
            Assert.That(second.Stage.Id, Is.EqualTo("interlude"), "the restored stage still moves on when it finishes");
        }

        [Test]
        public void AFinishedCaseIsWrittenAndRestoredAsFinished()
        {
            var content = TestCase.Read();
            var first = new CaseProgress(content);
            first.Start("ch2");
            TestCase.Runner(first).Advance();
            var json = CaseStateJson.ToJson(first.Save());

            var read = CaseStateJson.FromJson(json);
            var second = new CaseProgress(content);
            var finished = 0;
            second.Finished += () => finished++;
            second.Restore(read);

            Assert.That(read.IsFinished, Is.True);
            Assert.That(read.ChapterId, Is.Empty);
            Assert.That(second.IsStarted, Is.True);
            Assert.That(second.IsFinished, Is.True);
            Assert.That(second.Current, Is.Null);
            Assert.That(finished, Is.EqualTo(0));
            Assert.That(CaseStateJson.ToJson(second.Save()), Is.EqualTo(json));
        }

        [Test]
        public void AStateThatDoesNotFitTheCaseIsRefusedWithoutChangingTheProgress()
        {
            var progress = new CaseProgress(TestCase.Read());
            progress.Start();
            var before = CaseStateJson.ToJson(progress.Save());

            Assert.Throws<ArgumentException>(() => progress.Restore(new CaseState("ch9", "opening")));
            Assert.Throws<ArgumentException>(() => progress.Restore(new CaseState("ch1", "epilogue")));
            Assert.Catch<ArgumentException>(() => progress.Restore(new CaseState("ch1", "opening", 5)), "the opening has 4 commands");
            Assert.Throws<ArgumentException>(() => progress.Restore(new CaseState("ch1", "opening", 0, null, _gun)));

            Assert.That(CaseStateJson.ToJson(progress.Save()), Is.EqualTo(before));
            Assert.That(TestCase.Runner(progress).Line.LineKey, Is.EqualTo("line.opening.1"));
        }

        [Test]
        public void CheckingAStateRefusesWhatRestoreRefusesAndStartsNothing()
        {
            var progress = new CaseProgress(TestCase.Read());
            var started = 0;
            progress.StageStarted += run => started++;

            Assert.Throws<ArgumentException>(() => progress.Check(new CaseState("ch9", "opening")));
            Assert.Throws<ArgumentException>(() => progress.Check(new CaseState("ch1", "epilogue")));
            Assert.Catch<ArgumentException>(() => progress.Check(new CaseState("ch1", "opening", 5)), "the opening has 4 commands");
            Assert.Throws<ArgumentException>(() => progress.Check(new CaseState("ch1", "opening", 0, null, _gun)));

            progress.Check(new CaseState("ch1", "opening", 2, new Dictionary<string, int> { ["met"] = 1 }, _knife));
            progress.Check(CaseState.Finished());

            Assert.That(started, Is.EqualTo(0));
            Assert.That(progress.IsStarted, Is.False);
            Assert.That(progress.Current, Is.Null);
            Assert.That(progress.Flags.IsSet("met"), Is.False);
            Assert.That(progress.Evidence.Ids, Is.Empty);
        }

        [Test]
        public void CheckingAConfrontationDoesNotResetItsGauge()
        {
            var progress = ConfrontationCase.Started();
            progress.Flags.Set("trial.damage", 2);

            progress.Check(new CaseState("ch1", "trial"));

            Assert.That(progress.Flags.Get("trial.damage"), Is.EqualTo(2), "a fresh confrontation empties its damage only when it starts");
            Assert.That(ConfrontationCase.Run(progress).Gauge, Is.EqualTo(1));
        }

        [TestCase("{")]
        [TestCase("[]")]
        [TestCase("{\"version\":2,\"chapterId\":\"ch1\",\"stageId\":\"opening\",\"position\":0,\"flags\":{},\"evidence\":[]}")]
        [TestCase("{\"version\":1,\"chapterId\":\"ch1\",\"stageId\":\"opening\",\"position\":0,\"flags\":{},\"evidence\":[],\"extra\":1}")]
        [TestCase("{\"version\":1,\"chapterId\":\"ch1\",\"stageId\":\"opening\",\"position\":0,\"flags\":{}}")]
        [TestCase("{\"version\":1,\"chapterId\":\"ch1\",\"stageId\":\"opening\",\"position\":-1,\"flags\":{},\"evidence\":[]}")]
        [TestCase("{\"version\":1,\"chapterId\":\"ch1\",\"stageId\":\"\",\"position\":0,\"flags\":{},\"evidence\":[]}")]
        [TestCase("{\"version\":1,\"chapterId\":\"\",\"stageId\":\"opening\",\"position\":0,\"flags\":{},\"evidence\":[]}")]
        [TestCase("{\"version\":1,\"chapterId\":\"ch1\",\"stageId\":\"opening\",\"position\":0,\"flags\":1,\"evidence\":[]}")]
        [TestCase("{\"version\":1,\"chapterId\":\"ch1\",\"stageId\":\"opening\",\"position\":0,\"flags\":[{\"key\":\"a\"}],\"evidence\":[]}")]
        [TestCase("{\"version\":1,\"chapterId\":\"ch1\",\"stageId\":\"opening\",\"position\":0,\"flags\":{\"a\":1,\" a \":2},\"evidence\":[]}")]
        [TestCase("{\"version\":1,\"chapterId\":\"ch1\",\"stageId\":\"opening\",\"position\":0,\"flags\":{\"a\":\"1\"},\"evidence\":[]}")]
        [TestCase("{\"version\":1,\"chapterId\":\"ch1\",\"stageId\":\"opening\",\"position\":0,\"flags\":{\"a\":4294967296},\"evidence\":[]}")]
        [TestCase("{\"version\":1,\"chapterId\":\"ch1\",\"stageId\":\"opening\",\"position\":0,\"flags\":{},\"evidence\":[\"knife\",\"knife\"]}")]
        [TestCase("{\"version\":1,\"chapterId\":\"ch1\",\"stageId\":\"opening\",\"position\":0,\"flags\":{},\"evidence\":[1]}")]
        public void BrokenSaveDataIsRefused(string json)
        {
            Assert.Throws<FormatException>(() => CaseStateJson.FromJson(json));
        }

        [Test]
        public void TheFlagsAreWrittenInTheSameShapeAsStoryFlagsJson()
        {
            var flags = new Dictionary<string, int> { ["zeta"] = 2, ["alpha"] = -1 };
            var json = CaseStateJson.ToJson(new CaseState("ch1", "opening", 0, flags));

            Assert.That(json, Does.Contain("\"flags\":" + StoryFlagsJson.ToJson(flags) + ","));
        }

        [Test]
        public void ASaveWrittenBeforeTheFlagsMovedToCoreIsStillRead()
        {
            const string before = "{\"version\":1,\"chapterId\":\"ch1\",\"stageId\":\"opening\",\"position\":3,"
                + "\"flags\":{\"alpha\":-1,\"zeta\":2},\"evidence\":[\"letter\",\"knife\"]}";

            var read = CaseStateJson.FromJson(before);

            Assert.That(read.Flags["alpha"], Is.EqualTo(-1));
            Assert.That(read.Flags["zeta"], Is.EqualTo(2));
            Assert.That(CaseStateJson.ToJson(read), Is.EqualTo(before));
        }

        [Test]
        public void FlagsWrittenAsKeyAndValuePairsAreReadToo()
        {
            var read = CaseStateJson.FromJson(
                "{\"version\":1,\"chapterId\":\"ch1\",\"stageId\":\"opening\",\"position\":0,"
                + "\"flags\":[{\"key\":\"zeta\",\"value\":2},{\"key\":\"alpha\",\"value\":-1}],\"evidence\":[]}");

            Assert.That(read.Flags["alpha"], Is.EqualTo(-1));
            Assert.That(read.Flags["zeta"], Is.EqualTo(2));
        }

        [Test]
        public void NoTextIsTheCallersMistake()
        {
            Assert.Throws<ArgumentNullException>(() => CaseStateJson.FromJson(null));
            Assert.Throws<ArgumentNullException>(() => CaseStateJson.ToJson(null));
        }
    }
}
