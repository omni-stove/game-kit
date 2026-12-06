using System;
using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;

namespace Adv.Core.Tests
{
    public sealed class CaseProgressTests
    {
        // 定数配列を直接渡すと CA1861 になるので、欄に置く
        private static readonly string[] _knife = { "knife" };
        private static readonly string[] _opening = { "opening" };

        private static readonly string[] _wholeCase =
        {
            "stage opening", "stage interlude", "chapter ch1", "stage epilogue", "chapter ch2", "case",
        };

        [Test]
        public void StartingBeginsTheFirstStageOfTheFirstChapter()
        {
            var progress = new CaseProgress(TestCase.Read());
            var started = new List<string>();
            progress.StageStarted += run =>
            {
                // 表示をつなぐ前に台詞が出てしまわないよう、知らせの時点ではまだ流し始めていない。
                Assert.That(((NovelStageRun)run).Runner.State, Is.EqualTo(StoryRunnerState.NotStarted));
                started.Add(run.Stage.Id);
            };

            progress.Start();

            Assert.That(started, Is.EqualTo(_opening));
            Assert.That(progress.IsStarted, Is.True);
            Assert.That(progress.Chapter.Id, Is.EqualTo("ch1"));
            Assert.That(progress.StageIndex, Is.EqualTo(0));
            Assert.That(progress.Stage.Id, Is.EqualTo("opening"));
            Assert.That(TestCase.Runner(progress).State, Is.EqualTo(StoryRunnerState.Line));
            Assert.That(TestCase.Runner(progress).Line.LineKey, Is.EqualTo("line.opening.1"));
        }

        [Test]
        public void FinishingANovelStageMovesToTheNextStage()
        {
            var progress = new CaseProgress(TestCase.Read());
            var finished = new List<string>();
            progress.StageFinished += stage => finished.Add(stage.Id);
            progress.Start();

            TestCase.Runner(progress).Advance();
            Assert.That(TestCase.Runner(progress).Line.LineKey, Is.EqualTo("line.opening.2"));
            Assert.That(progress.Stage.Id, Is.EqualTo("opening"));

            var opening = TestCase.Runner(progress);
            Assert.That(opening.Advance(), Is.EqualTo(StoryRefusal.None));

            Assert.That(finished, Is.EqualTo(_opening));
            Assert.That(progress.Stage.Id, Is.EqualTo("interlude"));
            Assert.That(progress.StageIndex, Is.EqualTo(1));
            Assert.That(TestCase.Runner(progress), Is.Not.SameAs(opening));
            Assert.That(TestCase.Runner(progress).Line.LineKey, Is.EqualTo("line.interlude.1"));
        }

        [Test]
        public void TheScriptOfANovelStageSetsTheCaseFlagsAndGivesEvidence()
        {
            var progress = new CaseProgress(TestCase.Read());
            var added = new List<string>();
            progress.Evidence.Added += added.Add;
            progress.Start();

            TestCase.Runner(progress).Advance();

            Assert.That(progress.Flags.Get("metWitness"), Is.EqualTo(1));
            Assert.That(progress.Evidence.Has("knife"), Is.True);
            Assert.That(progress.Evidence.Ids, Is.EqualTo(_knife));
            Assert.That(added, Is.EqualTo(_knife));
        }

        [Test]
        public void TheLastStageOfAChapterMovesToTheNextChapterAndTheLastChapterFinishesTheCase()
        {
            var progress = new CaseProgress(TestCase.Read());
            var events = new List<string>();
            progress.StageFinished += stage => events.Add("stage " + stage.Id);
            progress.ChapterFinished += chapter => events.Add("chapter " + chapter.Id);
            progress.Finished += () => events.Add("case");
            progress.Start();

            TestCase.Runner(progress).Advance();
            TestCase.Runner(progress).Advance();
            TestCase.Runner(progress).Advance();

            Assert.That(progress.Chapter.Id, Is.EqualTo("ch2"));
            Assert.That(progress.Stage.Id, Is.EqualTo("epilogue"));

            TestCase.Runner(progress).Advance();

            Assert.That(events, Is.EqualTo(_wholeCase));
            Assert.That(progress.IsFinished, Is.True);
            Assert.That(progress.Chapter, Is.Null);
            Assert.That(progress.Stage, Is.Null);
            Assert.That(progress.Current, Is.Null);
        }

        [Test]
        public void AChapterCanBeStartedByItsId()
        {
            var progress = new CaseProgress(TestCase.Read());

            progress.Start("ch2");

            Assert.That(progress.Stage.Id, Is.EqualTo("epilogue"));
            Assert.Throws<ArgumentException>(() => progress.Start("ch9"));
            Assert.That(progress.Stage.Id, Is.EqualTo("epilogue"), "an unknown chapter does not move the case");
        }

        [Test]
        public void StartingAgainStopsTheStageBeingPlayed()
        {
            var progress = new CaseProgress(TestCase.Read());
            progress.Start();
            var opening = TestCase.Runner(progress);

            progress.Start("ch2");
            opening.Advance();
            opening.Advance();

            Assert.That(progress.Stage.Id, Is.EqualTo("epilogue"), "the stopped stage does not complete the stage that replaced it");
        }

        [Test]
        public void AStageTypeAddedByTheGamePlaysInTheSameOrder()
        {
            var types = StageTypeSet.Default.With(new InvestigationStageType());
            var chapters = "{\"chapters\": [{\"id\": \"ch\", \"nameKey\": \"k\", \"stages\": ["
                + "{\"id\": \"search\", \"type\": \"investigation\", \"placeId\": \"cellar\"},"
                + "{\"id\": \"after\", \"type\": \"novel\", \"scriptId\": \"interlude\"}]}]}";
            var progress = new CaseProgress(TestCase.Read(TestCase.Files(CaseFiles.ChaptersFile, chapters), types));

            progress.Start();
            var search = (InvestigationRun)progress.Current;

            Assert.That(search.Started, Is.True);
            Assert.That(progress.Stage.Id, Is.EqualTo("search"));

            search.Complete();

            Assert.That(progress.Stage.Id, Is.EqualTo("after"));
            Assert.That(TestCase.Runner(progress).Line.LineKey, Is.EqualTo("line.interlude.1"));
            Assert.Throws<InvalidOperationException>(() => search.Complete(), "a stage that already completed cannot complete again");
        }

        [Test]
        public void AHandlerThatMovesTheCaseStopsTheOldMove()
        {
            var progress = new CaseProgress(TestCase.Read());
            progress.StageFinished += stage =>
            {
                if (stage.Id == "opening")
                {
                    progress.Start("ch2");
                }
            };
            progress.Start();

            TestCase.Runner(progress).Advance();
            TestCase.Runner(progress).Advance();

            Assert.That(progress.Stage.Id, Is.EqualTo("epilogue"), "the case does not also move on to the interlude");
        }

        [Test]
        public void EvidenceOutsideTheCaseIsRefused()
        {
            var progress = new CaseProgress(TestCase.Read());

            Assert.Throws<ArgumentException>(() => progress.Evidence.Add("gun"));
            Assert.That(progress.Evidence.Add("letter"), Is.True);
            Assert.That(progress.Evidence.Add("letter"), Is.False, "the same evidence is held once");
            Assert.That(progress.Evidence.Remove("letter"), Is.True);
            Assert.That(progress.Evidence.Count, Is.EqualTo(0));
        }

        [Test]
        public void NothingCanBeSavedBeforeTheCaseStarts()
        {
            var progress = new CaseProgress(TestCase.Read());

            Assert.Throws<InvalidOperationException>(() => progress.Save());
        }
    }
}
