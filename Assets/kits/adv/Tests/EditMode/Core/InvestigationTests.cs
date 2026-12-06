using System;
using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;

namespace Adv.Core.Tests
{
    public sealed class InvestigationTests
    {
        private const string _places = "{\"places\": ["
            + "{\"id\": \"cellar\", \"nameKey\": \"place.cellar\"},"
            + "{\"id\": \"study\", \"nameKey\": \"place.study\"}"
            + "]}";

        private const string _characters = "{\"characters\": [{\"id\": \"butler\", \"nameKey\": \"character.butler\"}]}";

        private const string _scripts = "{\"scripts\": ["
            + "{\"id\": \"shelf\", \"commands\": [{\"type\": \"line\", \"lineKey\": \"line.shelf\"}, {\"type\": \"give\", \"itemId\": \"knife\"}]},"
            + "{\"id\": \"shelfAgain\", \"commands\": [{\"type\": \"line\", \"lineKey\": \"line.shelf.again\"}]},"
            + "{\"id\": \"crate\", \"commands\": ["
            + "  {\"type\": \"set\", \"changes\": [{\"flag\": \"foundKey\", \"operation\": \"set\", \"value\": 1}]},"
            + "  {\"type\": \"line\", \"lineKey\": \"line.crate\"}]},"
            + "{\"id\": \"desk\", \"commands\": [{\"type\": \"give\", \"itemId\": \"letter\"}, {\"type\": \"line\", \"lineKey\": \"line.desk\"}]},"
            + "{\"id\": \"alibi\", \"commands\": [{\"type\": \"line\", \"lineKey\": \"line.alibi\"}]},"
            + "{\"id\": \"keyTalk\", \"commands\": ["
            + "  {\"type\": \"set\", \"changes\": [{\"flag\": \"confessed\", \"operation\": \"set\", \"value\": 1}]},"
            + "  {\"type\": \"line\", \"lineKey\": \"line.key\"}]},"
            + "{\"id\": \"epilogue\", \"commands\": [{\"type\": \"line\", \"lineKey\": \"line.epilogue.1\"}]}"
            + "]}";

        // 地下室の木箱を調べると鍵が見つかり、書斎へ移れるようになり、執事に鍵の話を聞けるようになる。
        // 終えるにはナイフと手紙を持ち、執事に鍵の話を聞いていなければならない。
        private const string _chapters = "{\"chapters\": [{\"id\": \"ch1\", \"nameKey\": \"chapter.1\", \"stages\": ["
            + "{\"id\": \"search\", \"type\": \"investigation\", \"places\": ["
            + "  {\"placeId\": \"cellar\","
            + "   \"spots\": ["
            + "    {\"id\": \"shelf\", \"x\": 0, \"y\": 0, \"width\": 0.5, \"height\": 0.5, \"scriptId\": \"shelf\", \"againScriptId\": \"shelfAgain\"},"
            + "    {\"id\": \"crate\", \"x\": 0.25, \"y\": 0.25, \"width\": 0.5, \"height\": 0.5, \"scriptId\": \"crate\"}],"
            + "   \"people\": [{\"characterId\": \"butler\", \"topics\": ["
            + "    {\"id\": \"alibi\", \"nameKey\": \"topic.alibi\", \"scriptId\": \"alibi\"},"
            + "    {\"id\": \"key\", \"nameKey\": \"topic.key\", \"scriptId\": \"keyTalk\", \"conditions\": [{\"flag\": \"foundKey\"}]}]}]},"
            + "  {\"placeId\": \"study\", \"conditions\": [{\"flag\": \"foundKey\"}],"
            + "   \"spots\": [{\"id\": \"desk\", \"x\": 0, \"y\": 0, \"width\": 1, \"height\": 1, \"scriptId\": \"desk\"}]}],"
            + " \"requiredEvidence\": [\"knife\", \"letter\"],"
            + " \"requiredFlags\": [{\"flag\": \"confessed\"}],"
            + " \"evidenceRevisions\": [{\"evidenceId\": \"knife\", \"descriptionKey\": \"evidence.knife.butler\", \"conditions\": [{\"flag\": \"confessed\"}]}]},"
            + "{\"id\": \"epilogue\", \"type\": \"novel\", \"scriptId\": \"epilogue\"}"
            + "]}]}";

        private static readonly string[] _cellar = { "cellar" };
        private static readonly string[] _cellarAndStudy = { "cellar", "study" };
        private static readonly string[] _alibi = { "alibi" };
        private static readonly string[] _alibiAndKey = { "alibi", "key" };
        private static readonly string[] _letter = { "letter" };
        private static readonly string[] _knifeAndLetter = { "knife", "letter" };
        private static readonly string[] _search = { "search" };

        [Test]
        public void FlagsOpenNewPlacesAndTopics()
        {
            var (progress, run) = Started();

            Assert.That(PlaceIds(run.OpenPlaces), Is.EqualTo(_cellar));
            Assert.That(TopicIds(run.TopicsOf("butler")), Is.EqualTo(_alibi));
            Assert.That(run.MoveTo("study"), Is.EqualTo(InvestigationRefusal.Closed));
            Assert.That(run.Ask("butler", "key"), Is.EqualTo(InvestigationRefusal.UnknownTopic), "a hidden topic cannot be asked");

            Assert.That(run.Examine("crate"), Is.EqualTo(InvestigationRefusal.None));
            Play(run);

            Assert.That(progress.Flags.Get("foundKey"), Is.EqualTo(1));
            Assert.That(PlaceIds(run.OpenPlaces), Is.EqualTo(_cellarAndStudy));
            Assert.That(TopicIds(run.TopicsOf("butler")), Is.EqualTo(_alibiAndKey));
            Assert.That(run.MoveTo("study"), Is.EqualTo(InvestigationRefusal.None));
            Assert.That(run.Place.PlaceId, Is.EqualTo("study"));
            Assert.That(run.Position, Is.EqualTo(1));
            Assert.That(run.MoveTo("study"), Is.EqualTo(InvestigationRefusal.AlreadyThere));
            Assert.That(run.MoveTo("attic"), Is.EqualTo(InvestigationRefusal.UnknownPlace));
            Assert.That(run.People, Is.Empty, "the butler stays in the cellar");
            Assert.That(run.Ask("butler", "alibi"), Is.EqualTo(InvestigationRefusal.Absent));
        }

        [Test]
        public void ASpotRunsItsFirstScriptOnceAndItsLaterScriptAfterwards()
        {
            var (progress, run) = Started();
            var started = new List<string>();
            run.ScriptStarted += runner =>
            {
                // 表示をつなぐ前に台詞が出てしまわないよう、知らせの時点ではまだ流し始めていない。
                Assert.That(runner.State, Is.EqualTo(StoryRunnerState.NotStarted));
                started.Add(runner.Script.Id);
            };

            Assert.That(run.Examine("shelf"), Is.EqualTo(InvestigationRefusal.None));
            Assert.That(run.Runner.Line.LineKey, Is.EqualTo("line.shelf"));
            Assert.That(run.TimesExamined("shelf"), Is.EqualTo(0), "the spot counts once its script has finished");
            Play(run);

            Assert.That(progress.Evidence.Has("knife"), Is.True);
            Assert.That(run.TimesExamined("shelf"), Is.EqualTo(1));

            run.Examine("shelf");
            Assert.That(run.Runner.Line.LineKey, Is.EqualTo("line.shelf.again"));
            Play(run);

            Assert.That(run.TimesExamined("shelf"), Is.EqualTo(2));
            Assert.That(started, Is.EqualTo(new List<string> { "shelf", "shelfAgain" }));
            Assert.That(run.Examine("cupboard"), Is.EqualTo(InvestigationRefusal.UnknownSpot));
        }

        [Test]
        public void PointingAtThePictureExaminesTheTopmostSpotThere()
        {
            var (_, run) = Started();

            Assert.That(run.ExamineAt(0.3f, 0.3f), Is.EqualTo(InvestigationRefusal.None));
            Assert.That(run.Runner.Script.Id, Is.EqualTo("crate"), "the spot written later lies on top");
            Play(run);

            Assert.That(run.ExamineAt(0.1f, 0.1f), Is.EqualTo(InvestigationRefusal.None));
            Assert.That(run.Runner.Script.Id, Is.EqualTo("shelf"));
            Play(run);

            Assert.That(run.ExamineAt(0.9f, 0.1f), Is.EqualTo(InvestigationRefusal.NothingThere));
            Assert.That(run.Runner, Is.Null);
        }

        [Test]
        public void NothingElseCanBeDoneWhileAScriptIsRunning()
        {
            var (_, run) = Started();

            run.Examine("crate");

            Assert.That(run.IsBusy, Is.True);
            Assert.That(run.Examine("shelf"), Is.EqualTo(InvestigationRefusal.Busy));
            Assert.That(run.Ask("butler", "alibi"), Is.EqualTo(InvestigationRefusal.Busy));
            Assert.That(run.MoveTo("study"), Is.EqualTo(InvestigationRefusal.Busy), "the key is found but the script has not finished");

            Play(run);

            Assert.That(run.MoveTo("study"), Is.EqualTo(InvestigationRefusal.None));
        }

        [Test]
        public void TheTopicsAskedAreRemembered()
        {
            var (progress, run) = Started();

            Assert.That(run.HasHeard("butler", "alibi"), Is.False);
            Assert.That(run.Ask("butler", "alibi"), Is.EqualTo(InvestigationRefusal.None));
            Assert.That(run.Runner.Line.LineKey, Is.EqualTo("line.alibi"));
            Play(run);

            Assert.That(run.HasHeard("butler", "alibi"), Is.True);
            Assert.That(run.HasHeard("butler", "key"), Is.False);
            Assert.That(progress.Flags.Get(InvestigationStage.HeardFlag("ch1.search", "butler", "alibi")), Is.EqualTo(1));
            Assert.That(run.Ask("ghost", "alibi"), Is.EqualTo(InvestigationRefusal.Absent));
        }

        [Test]
        public void TheInvestigationDoesNotFinishUntilTheRequiredEvidenceIsHeld()
        {
            var (progress, run) = Started();
            var finished = new List<string>();
            progress.StageFinished += stage => finished.Add(stage.Id);

            run.Examine("shelf");
            Play(run);
            run.Examine("crate");
            Play(run);
            run.Ask("butler", "key");
            Play(run);

            Assert.That(progress.Flags.Get("confessed"), Is.EqualTo(1));
            Assert.That(run.MissingEvidence, Is.EqualTo(_letter));
            Assert.That(run.CanComplete, Is.False);
            Assert.That(run.CompleteIfReady(), Is.False);
            Assert.That(progress.Stage.Id, Is.EqualTo("search"), "the letter is still missing");
            Assert.That(finished, Is.Empty);

            run.MoveTo("study");
            run.Examine("desk");
            Assert.That(progress.Evidence.Has("letter"), Is.True);
            Assert.That(progress.Stage.Id, Is.EqualTo("search"), "the investigation waits for the script to finish");
            Play(run);

            Assert.That(finished, Is.EqualTo(_search));
            Assert.That(progress.Stage.Id, Is.EqualTo("epilogue"));
            Assert.That(TestCase.Runner(progress).Line.LineKey, Is.EqualTo("line.epilogue.1"));
            Assert.That(run.IsPlaying, Is.False);
            Assert.That(run.Examine("desk"), Is.EqualTo(InvestigationRefusal.NotPlaying));
        }

        [Test]
        public void TheRequiredFlagsAlsoHoldTheInvestigation()
        {
            var (progress, run) = Started();
            progress.Evidence.Add("knife");
            progress.Evidence.Add("letter");

            Assert.That(run.MissingEvidence, Is.Empty);
            Assert.That(run.CanComplete, Is.False, "the butler has not confessed");
            Assert.That(run.CompleteIfReady(), Is.False);

            progress.Flags.Set("confessed", 1);

            Assert.That(run.CompleteIfReady(), Is.True, "evidence and flags changed outside a script are checked when the game asks");
            Assert.That(progress.Stage.Id, Is.EqualTo("epilogue"));
        }

        [Test]
        public void FlagsReviseTheEvidence()
        {
            var (progress, run) = Started();

            Assert.That(run.NameKeyOf("knife"), Is.EqualTo("evidence.knife"));
            Assert.That(run.DescriptionKeyOf("knife"), Is.EqualTo("evidence.knife.description"));
            Assert.That(run.DescriptionKeyOf("letter"), Is.Empty);

            progress.Flags.Set("confessed", 1);

            Assert.That(run.NameKeyOf("knife"), Is.EqualTo("evidence.knife"), "the revision changes only the description");
            Assert.That(run.DescriptionKeyOf("knife"), Is.EqualTo("evidence.knife.butler"));
            Assert.Throws<ArgumentException>(() => run.DescriptionKeyOf("gun"));
        }

        [Test]
        public void TheCaseCannotBeSavedWhileAScriptIsRunning()
        {
            var (progress, run) = Started();
            run.Examine("shelf");

            Assert.Throws<InvalidOperationException>(() => progress.Save());
            Play(run);
            Assert.DoesNotThrow(() => progress.Save());
        }

        [Test]
        public void TheInvestigationIsSavedWithTheCaseAndRestored()
        {
            var (progress, run) = Started();
            run.Examine("shelf");
            Play(run);
            run.Examine("crate");
            Play(run);
            run.MoveTo("study");

            var state = progress.Save();

            Assert.That(state.StageId, Is.EqualTo("search"));
            Assert.That(state.Position, Is.EqualTo(1), "the position is the place being investigated");
            Assert.That(state.Flags[InvestigationStage.ExaminedFlag("ch1.search", "cellar", "crate")], Is.EqualTo(1));

            var restored = new CaseProgress(Content());
            restored.Restore(CaseStateJson.FromJson(CaseStateJson.ToJson(state)));
            var again = (InvestigationRun)restored.Current;

            Assert.That(again, Is.Not.SameAs(run));
            Assert.That(again.Place.PlaceId, Is.EqualTo("study"));
            Assert.That(again.MoveTo("cellar"), Is.EqualTo(InvestigationRefusal.None));
            Assert.That(again.TimesExamined("shelf"), Is.EqualTo(1));
            Assert.That(TopicIds(again.TopicsOf("butler")), Is.EqualTo(_alibiAndKey));

            again.Examine("shelf");
            Assert.That(again.Runner.Script.Id, Is.EqualTo("shelfAgain"), "the restored investigation remembers the shelf was examined");
        }

        [Test]
        public void ARestoredInvestigationWhoseRequirementsAreMetMovesOn()
        {
            var progress = new CaseProgress(Content());
            var flags = new Dictionary<string, int> { ["confessed"] = 1 };

            progress.Restore(new CaseState("ch1", "search", 0, flags, _knifeAndLetter));

            Assert.That(progress.Stage.Id, Is.EqualTo("epilogue"));
        }

        [Test]
        public void ASavedPlaceOutsideTheInvestigationIsRefused()
        {
            var progress = new CaseProgress(Content());

            Assert.Throws<ArgumentOutOfRangeException>(() => progress.Restore(new CaseState("ch1", "search", 2)));
            Assert.That(progress.IsStarted, Is.False);
        }

        [Test]
        public void AStoppedInvestigationDoesNotCountTheScriptOrMoveOn()
        {
            var (progress, run) = Started();
            run.Examine("crate");
            var crate = run.Runner;

            progress.Start();
            crate.Advance();

            Assert.That(run.Runner, Is.Null);
            Assert.That(run.IsPlaying, Is.False);
            Assert.That(progress.Flags.Get(InvestigationStage.ExaminedFlag("ch1.search", "cellar", "crate")), Is.EqualTo(0));
            Assert.That(progress.Current, Is.Not.SameAs(run));
        }

        [Test]
        public void TheFlagPrefixSeparatesTheCountsOfEachInvestigation()
        {
            var chapters = _chapters.Replace("\"requiredEvidence\"", "\"flagPrefix\": \"day1\", \"requiredEvidence\"", StringComparison.Ordinal);
            var progress = new CaseProgress(Content(chapters));
            progress.Start();
            var run = (InvestigationRun)progress.Current;

            run.Examine("crate");
            Play(run);

            Assert.That(run.FlagPrefix, Is.EqualTo("day1"));
            Assert.That(progress.Flags.Get("day1.examined.cellar.crate"), Is.EqualTo(1));
            Assert.That(progress.Flags.Get("ch1.search.examined.cellar.crate"), Is.EqualTo(0));
        }

        [Test]
        public void TheDefaultStageTypesDoNotKnowTheInvestigation()
        {
            Assert.Throws<TuningJsonException>(() => TestCase.Read(Files(_chapters)));
        }

        [TestCase("\"scriptId\": \"desk\"", "\"scriptId\": \"drawer\"", "chapters[0].stages[0].places")]
        [TestCase("\"characterId\": \"butler\"", "\"characterId\": \"maid\"", "chapters[0].stages[0].places")]
        [TestCase("{\"placeId\": \"study\"", "{\"placeId\": \"attic\"", "chapters[0].stages[0].places")]
        [TestCase("\"requiredEvidence\": [\"knife\"", "\"requiredEvidence\": [\"gun\"", "chapters[0].stages[0].requiredEvidence")]
        [TestCase("{\"evidenceId\": \"knife\"", "{\"evidenceId\": \"gun\"", "chapters[0].stages[0].evidenceRevisions")]
        [TestCase("\"width\": 1,", "\"width\": 0,", "chapters[0].stages[0].places[1].spots[0].width")]
        [TestCase("{\"id\": \"crate\"", "{\"id\": \"shelf\"", "chapters[0].stages[0].places[0].spots")]
        [TestCase("{\"id\": \"alibi\"", "{\"id\": \"key\"", "chapters[0].stages[0].places[0].people[0].topics")]
        [TestCase("{\"placeId\": \"study\"", "{\"placeId\": \"cellar\"", "chapters[0].stages[0].places")]
        [TestCase("\"againScriptId\": \"shelfAgain\"", "\"againScriptId\": \"shelfAgain\", \"depth\": 1", "chapters[0].stages[0].places[0].spots[0].depth")]
        public void MistakesInTheInvestigationPointAtTheItem(string from, string to, string item)
        {
            var chapters = _chapters.Replace(from, to, StringComparison.Ordinal);
            Assert.That(chapters, Is.Not.EqualTo(_chapters), "the test replaces something");

            var e = Assert.Throws<TuningJsonException>(() => Content(chapters));

            Assert.That(e.Item, Is.EqualTo(item));
        }

        [Test]
        public void AnInvestigationNeedsAPlace()
        {
            Assert.Throws<ArgumentException>(() => new InvestigationStage(Array.Empty<InvestigationPlace>()));
            Assert.Throws<ArgumentException>(() => new EvidenceRevision("knife"), "a revision must change something");
        }

        [Test]
        public void AnAreaHoldsItsLeftAndTopEdgesButNotItsRightAndBottomEdges()
        {
            var area = new InvestigationArea(1, 2, 3, 4);

            Assert.That(area.Contains(1, 2), Is.True);
            Assert.That(area.Contains(3.9f, 5.9f), Is.True);
            Assert.That(area.Contains(4, 3), Is.False);
            Assert.That(area.Contains(2, 6), Is.False);
            Assert.That(area.Contains(0.9f, 3), Is.False);
        }

        private static (CaseProgress Progress, InvestigationRun Run) Started()
        {
            var progress = new CaseProgress(Content());
            progress.Start();
            var run = (InvestigationRun)progress.Current;
            Assert.That(run.IsPlaying, Is.True);
            Assert.That(run.Place.PlaceId, Is.EqualTo("cellar"), "the investigation starts at its first place");
            return (progress, run);
        }

        private static CaseContent Content(string chapters = _chapters)
        {
            return TestCase.Read(Files(chapters), StageTypeSet.Default.With(new InvestigationStageType()));
        }

        private static Dictionary<string, string> Files(string chapters)
        {
            var files = TestCase.Files();
            files[TestCase.PathOf(CaseFiles.PlacesFile)] = _places;
            files[TestCase.PathOf(CaseFiles.CharactersFile)] = _characters;
            files[TestCase.PathOf(CaseFiles.ScriptsFile)] = _scripts;
            files[TestCase.PathOf(CaseFiles.ChaptersFile)] = chapters;
            return files;
        }

        // 台詞を送り切って今のスクリプトを終える。
        private static void Play(InvestigationRun run)
        {
            Assert.That(run.Runner, Is.Not.Null);
            while (run.Runner != null)
            {
                Assert.That(run.Runner.Advance(), Is.EqualTo(StoryRefusal.None));
            }
        }

        private static List<string> PlaceIds(IReadOnlyList<InvestigationPlace> places)
        {
            var ids = new List<string>();
            foreach (var place in places)
            {
                ids.Add(place.PlaceId);
            }

            return ids;
        }

        private static List<string> TopicIds(IReadOnlyList<InvestigationTopic> topics)
        {
            var ids = new List<string>();
            foreach (var topic in topics)
            {
                ids.Add(topic.Id);
            }

            return ids;
        }
    }
}
