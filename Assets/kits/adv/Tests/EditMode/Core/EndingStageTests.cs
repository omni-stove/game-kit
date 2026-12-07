using System;
using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;

namespace Adv.Core.Tests
{
    public sealed class EndingStageTests
    {
        // 定数配列を直接渡すと CA1861 になるので、欄に置く
        private static readonly string[] _knife = { "knife" };
        private static readonly int[] _rightAnswers = { 1, 0 };

        [Test]
        public void ClearingWithoutAMissPlaysThePerfectEnding()
        {
            var progress = AtTheDeduction(0);
            var shown = new List<string>();
            progress.StageStarted += run =>
            {
                if (run is EndingStageRun ending)
                {
                    ending.ScriptStarted += runner => runner.LineShown += line => shown.Add(line.LineKey);
                }
            };

            ConfrontationCase.Run(progress).Deduce(_rightAnswers);
            var ending = (EndingStageRun)progress.Current;

            Assert.That(ending.Branch.Id, Is.EqualTo("perfect"));
            Assert.That(ending.Runner.Line.LineKey, Is.EqualTo("line.perfect.1"));
            Assert.That(shown, Has.Count.EqualTo(1), "the game can show the first line of the chosen ending");
            Assert.That(progress.Flags.Get("ch1.ending"), Is.EqualTo(1));
        }

        [Test]
        public void ClearingWithoutAMissAfterARetryDoesNotPlayThePerfectEnding()
        {
            var progress = ConfrontationCase.Started();
            var run = ConfrontationCase.Run(progress);
            run.Present("time", "knife");
            run.Script.Advance();
            run.Present("time", "knife");
            run.Script.Advance();
            run.Present("time", "knife");

            Assert.That(run.IsOver, Is.True);
            Assert.That(run.Retry(), Is.EqualTo(ConfrontationRefusal.None));

            run.Shake("home");
            run.Script.Advance();
            run.Present("cellar", "knife");
            run.Script.Advance();
            Assert.That(run.Gauge, Is.EqualTo(3), "the retried run is cleared without a miss");
            run.Deduce(_rightAnswers);

            Assert.That(((EndingStageRun)progress.Current).Branch.Id, Is.EqualTo("plain"));
        }

        [Test]
        public void ClearingAfterAMissPlaysTheOtherEndingAndFinishesTheChapter()
        {
            var progress = AtTheDeduction(1);
            var chapters = new List<string>();
            progress.ChapterFinished += chapter => chapters.Add(chapter.Id);

            ConfrontationCase.Run(progress).Deduce(_rightAnswers);
            var ending = (EndingStageRun)progress.Current;

            Assert.That(ending.Branch.Id, Is.EqualTo("plain"));
            Assert.That(progress.Flags.Get("ch1.ending"), Is.EqualTo(2));

            ending.Runner.Advance();
            Assert.That(ending.Position, Is.EqualTo(1));
            ending.Runner.Advance();

            Assert.That(chapters, Has.Count.EqualTo(1));
            Assert.That(progress.IsFinished, Is.True);
        }

        [Test]
        public void RestoringInsideAnEndingKeepsTheSavedBranch()
        {
            var flags = new Dictionary<string, int> { ["trial.damage"] = 1, ["ch1.ending"] = 1 };
            var progress = new CaseProgress(ConfrontationCase.Read());

            progress.Restore(new CaseState("ch1", "verdict", 1, flags, _knife));
            var ending = (EndingStageRun)progress.Current;

            Assert.That(ending.Branch.Id, Is.EqualTo("perfect"), "the flags changed after the branch was chosen");
            Assert.That(ending.Runner.Line.LineKey, Is.EqualTo("line.perfect.2"));
            Assert.That(CaseStateJson.ToJson(progress.Save()), Does.Contain("\"position\":1"));
        }

        [Test]
        public void RestoringAtTheHeadOfAnEndingChoosesAgain()
        {
            var flags = new Dictionary<string, int> { ["trial.damage"] = 1, ["ch1.ending"] = 1 };
            var progress = new CaseProgress(ConfrontationCase.Read());

            progress.Restore(new CaseState("ch1", "verdict", 0, flags, _knife));

            Assert.That(((EndingStageRun)progress.Current).Branch.Id, Is.EqualTo("plain"));
            Assert.That(progress.Flags.Get("ch1.ending"), Is.EqualTo(2));
        }

        [Test]
        public void TheLastBranchMustAlwaysBeChosable()
        {
            var conditions = new[] { new StoryFlagCondition("seen") };

            Assert.Throws<ArgumentException>(() => new EndingStage("result", new[] { new EndingBranch("only", "script", conditions) }));
            Assert.Throws<ArgumentException>(() => new EndingStage("result", Array.Empty<EndingBranch>()));
            Assert.That(
                new EndingStage("result", new[] { new EndingBranch("first", "a", conditions), new EndingBranch("last", "b") }).IndexOf("last"),
                Is.EqualTo(1));
        }

        private static CaseProgress AtTheDeduction(int damage)
        {
            var progress = new CaseProgress(ConfrontationCase.Read());
            progress.Restore(new CaseState("ch1", "trial", 2, new Dictionary<string, int> { ["trial.damage"] = damage }, _knife));
            return progress;
        }
    }
}
