using System.Collections.Generic;
using Adv.Runtime;
using GameKit.Runtime;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Adv.Tests
{
    // 調査・対決・結末の段階を、Play と同じく Tick に操作を渡して進める。文の表を渡さないので、画面にはキーがそのまま出る。
    public sealed class CaseScreensTests
    {
        private readonly List<string> _logs = new List<string>();
        private Bootstrap _bootstrap;
        private Camera _camera;

        [SetUp]
        public void SetUp()
        {
            _bootstrap = new GameObject("Adv").AddComponent<Bootstrap>();
            _camera = new GameObject("Camera").AddComponent<Camera>();
            _bootstrap.Wire(null, null, _camera);
            _logs.Clear();
            Application.logMessageReceived += OnLog;
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= OnLog;
            if (_bootstrap != null)
            {
                Object.DestroyImmediate(_bootstrap.gameObject);
            }

            if (_camera != null)
            {
                Object.DestroyImmediate(_camera.gameObject);
            }
        }

        [Test]
        public void TheKitPlaysEveryStageTypeItShows()
        {
            Assert.That(Bootstrap.StageTypes.Ids, Is.EquivalentTo(new[] { "confrontation", "ending", "investigation", "novel" }));
        }

        [Test]
        public void InvestigationPointsAtTheSpotsAndMarksTheExaminedOnes()
        {
            _bootstrap.Begin(TestTrial.Read());

            Assert.That(_logs, Does.Contain("[Adv] chapter 'ch1' stage 'search' (investigation) started"));
            Assert.That(_bootstrap.Investigation, Is.Not.Null);
            Assert.That(_bootstrap.Stage.PlaceId, Is.EqualTo("cellar"), "the investigation shows its place as the background");
            var view = (StandInInvestigationView)_bootstrap.InvestigationView;
            Assert.That(view.IsVisible, Is.True);
            Assert.That(view.Current.PlaceName, Is.EqualTo("place.cellar"));
            Assert.That(view.Current.Spots, Has.Count.EqualTo(2));
            Assert.That(view.Current.Spots[0].Area, Is.EqualTo(new Rect(0f, 0f, 0.4f, 0.4f)));
            Assert.That(view.Current.Spots[0].Examined, Is.False);
            Assert.That(view.Current.Pointed, Is.Zero);

            _bootstrap.Tick(NovelCommand.Right, 0f);
            Assert.That(_bootstrap.PointedSpot, Is.EqualTo(1));
            Assert.That(view.Current.Pointed, Is.EqualTo(1));

            _bootstrap.Tick(NovelCommand.Advance, 0f);

            Assert.That(_logs, Does.Contain("[Adv] stage 'search' examined 'crate' in 'cellar'"));
            Assert.That(_bootstrap.Script, Is.Not.Null);
            Assert.That(_bootstrap.Window.Flow.Line.LineKey, Is.EqualTo("line.crate"));
            Assert.That(view.Current.Busy, Is.True, "the cursor is hidden while the script runs");

            FinishScript();

            Assert.That(_bootstrap.Progress.Evidence.Has("letter"), Is.True);
            Assert.That(_logs, Does.Contain("[Adv] evidence 'letter' obtained"));
            Assert.That(_bootstrap.Script, Is.Null);
            Assert.That(view.Current.Busy, Is.False);
            Assert.That(view.Current.Spots[1].Examined, Is.True, "the examined crate is marked");
            Assert.That(view.Current.Spots[0].Examined, Is.False);
            Assert.That(_bootstrap.Investigation, Is.Not.Null, "the knife is still missing");

            _bootstrap.Tick(NovelCommand.Right, 0f);
            Assert.That(_bootstrap.PointedSpot, Is.Zero, "the cursor wraps past the last spot");
            _bootstrap.Tick(NovelCommand.Advance, 0f);
            FinishScript();

            Assert.That(_logs, Does.Contain("[Adv] stage 'search' finished"));
            Assert.That(_bootstrap.Investigation, Is.Null);
            Assert.That(view.IsVisible, Is.False);
            Assert.That(_bootstrap.Confrontation, Is.Not.Null);
        }

        [Test]
        public void ThePointerPicksTheSpotUnderIt()
        {
            _bootstrap.Begin(TestTrial.Read());

            Assert.That(_bootstrap.PointAt(0.6f, 0.6f), Is.True);
            Assert.That(_bootstrap.PointedSpot, Is.EqualTo(1));
            Assert.That(_bootstrap.PointAt(0.45f, 0.45f), Is.False, "nothing lies between the shelf and the crate");
            Assert.That(_bootstrap.PointedSpot, Is.EqualTo(1));
        }

        [Test]
        public void PressingASpotExaminesThatSpot()
        {
            _bootstrap.Begin(TestTrial.Read());
            Assert.That(_bootstrap.PointedSpot, Is.Zero);

            _bootstrap.TickPressAt(0.6f, 0.6f, 0f);

            Assert.That(_bootstrap.PointedSpot, Is.EqualTo(1));
            Assert.That(_bootstrap.Script, Is.Not.Null);
            Assert.That(_bootstrap.Script.Line.LineKey, Is.EqualTo("line.crate"), "the pressed crate is examined, not the shelf pointed before");

            var line = _bootstrap.Script.Index;
            _bootstrap.TickPressAt(0.45f, 0.45f, 0f);
            _bootstrap.TickPressAt(0.45f, 0.45f, 0f);
            Assert.That(_bootstrap.Script == null || _bootstrap.Script.Index != line, Is.True, "a press during a script sends the line on wherever it lands");
        }

        [Test]
        public void PressingBetweenTheSpotsExaminesNothing()
        {
            _bootstrap.Begin(TestTrial.Read());

            _bootstrap.TickPressAt(0.45f, 0.45f, 0f);

            Assert.That(_bootstrap.Script, Is.Null);
            Assert.That(_bootstrap.PointedSpot, Is.Zero);
            Assert.That(_bootstrap.Investigation.TimesExamined("shelf"), Is.Zero, "the pointed shelf is not examined");
            Assert.That(_bootstrap.Investigation.TimesExamined("crate"), Is.Zero);
        }

        [Test]
        public void TheMenuMovesBetweenPlacesAndAsksAboutATopic()
        {
            _bootstrap.Begin(TestTrial.Read());
            var menu = (StandInListMenuView)_bootstrap.MenuView;

            _bootstrap.Tick(NovelCommand.Menu, 0f);

            Assert.That(_bootstrap.Menu, Is.EqualTo(Bootstrap.MenuKind.Commands));
            Assert.That(menu.IsVisible, Is.True);
            Assert.That(menu.Title, Is.EqualTo("place.cellar"));
            Assert.That(menu.Labels, Is.EqualTo(new[] { ScreenKeys.DefaultMove, ScreenKeys.DefaultTalk }), "no evidence is held yet");

            _bootstrap.Tick(NovelCommand.Advance, 0f);
            Assert.That(_bootstrap.Menu, Is.EqualTo(Bootstrap.MenuKind.Places));
            Assert.That(menu.Title, Is.EqualTo(ScreenKeys.DefaultMove));
            Assert.That(menu.Labels, Is.EqualTo(new[] { "place.hall" }), "the place the detective is in is not offered");

            _bootstrap.Tick(NovelCommand.Cancel, 0f);
            Assert.That(_bootstrap.Menu, Is.EqualTo(Bootstrap.MenuKind.Commands), "cancelling goes back one list");

            _bootstrap.Tick(NovelCommand.Advance, 0f);
            _bootstrap.Tick(NovelCommand.Advance, 0f);

            Assert.That(_logs, Does.Contain("[Adv] stage 'search' moved to 'hall'"));
            Assert.That(_bootstrap.Stage.PlaceId, Is.EqualTo("hall"));
            Assert.That(_bootstrap.IsMenuOpen, Is.False);
            Assert.That(menu.IsVisible, Is.False);
            var view = (StandInInvestigationView)_bootstrap.InvestigationView;
            Assert.That(view.Current.PlaceName, Is.EqualTo("place.hall"));
            Assert.That(view.Current.Spots, Is.Empty);
            Assert.That(view.Current.Pointed, Is.EqualTo(-1));

            _bootstrap.Tick(NovelCommand.Advance, 0f);
            Assert.That(_bootstrap.Script, Is.Null, "there is nothing to examine in the hall");

            _bootstrap.Tick(NovelCommand.Menu, 0f);
            Assert.That(menu.Labels, Is.EqualTo(new[] { ScreenKeys.DefaultMove }), "nobody is in the hall");
            _bootstrap.Tick(NovelCommand.Advance, 0f);
            _bootstrap.Tick(NovelCommand.Advance, 0f);
            Assert.That(_bootstrap.Stage.PlaceId, Is.EqualTo("cellar"));

            _bootstrap.Tick(NovelCommand.Menu, 0f);
            _bootstrap.Tick(NovelCommand.Down, 0f);
            _bootstrap.Tick(NovelCommand.Advance, 0f);
            Assert.That(_bootstrap.Menu, Is.EqualTo(Bootstrap.MenuKind.People));
            Assert.That(menu.Labels, Is.EqualTo(new[] { "character.witness" }));
            _bootstrap.Tick(NovelCommand.Advance, 0f);
            Assert.That(_bootstrap.Menu, Is.EqualTo(Bootstrap.MenuKind.Topics));
            Assert.That(menu.Title, Is.EqualTo("character.witness"));
            Assert.That(menu.Labels, Is.EqualTo(new[] { "topic.alibi" }));

            _bootstrap.Tick(NovelCommand.Advance, 0f);

            Assert.That(_logs, Does.Contain("[Adv] stage 'search' asked 'witness' about 'alibi'"));
            Assert.That(_bootstrap.IsMenuOpen, Is.False);
            Assert.That(_bootstrap.Window.Flow.Line.LineKey, Is.EqualTo("line.alibi"));
            Assert.That(_bootstrap.Stage.CharacterId, Is.EqualTo("witness"), "the speaker's portrait comes out");

            FinishScript();
            Assert.That(_bootstrap.Script, Is.Null);
            Assert.That(_bootstrap.Investigation, Is.Not.Null);
        }

        [Test]
        public void TheEvidenceListShowsTheNamesAndTheDescriptions()
        {
            _bootstrap.Begin(TestTrial.Read());

            _bootstrap.Tick(NovelCommand.Present, 0f);
            Assert.That(_bootstrap.IsMenuOpen, Is.False, "an empty list does not open");

            Examine(1);
            _bootstrap.Tick(NovelCommand.Present, 0f);

            var menu = (StandInListMenuView)_bootstrap.MenuView;
            Assert.That(_bootstrap.Menu, Is.EqualTo(Bootstrap.MenuKind.Evidence));
            Assert.That(menu.Title, Is.EqualTo(ScreenKeys.DefaultEvidence));
            Assert.That(menu.Labels, Is.EqualTo(new[] { "evidence.letter" }));
            Assert.That(menu.Detail, Is.EqualTo("evidence.letter.description"));

            _bootstrap.Tick(NovelCommand.Advance, 0f);
            Assert.That(_bootstrap.Menu, Is.EqualTo(Bootstrap.MenuKind.Evidence), "the evidence list is only for looking");
            _bootstrap.Tick(NovelCommand.Cancel, 0f);
            Assert.That(_bootstrap.IsMenuOpen, Is.False);
        }

        [Test]
        public void ScreenKeysAreReadFromTheGivenKeys()
        {
            _bootstrap.Begin(TestTrial.Read());
            _bootstrap.Use(new ScreenKeys(move: "game.move", talk: string.Empty));

            _bootstrap.Tick(NovelCommand.Menu, 0f);

            Assert.That(((StandInListMenuView)_bootstrap.MenuView).Labels, Is.EqualTo(new[] { "game.move", ScreenKeys.DefaultTalk }), "an empty key falls back to the default");
        }

        [Test]
        public void AnInvestigationThatEndsOnAScriptHandsTheWindowToTheNextNovel()
        {
            _bootstrap.Begin(TestTrial.Read(TestTrial.SearchThenNovel));

            Examine(0);

            Assert.That(_logs, Does.Contain("[Adv] stage 'search' finished"));
            Assert.That(_bootstrap.Novel, Is.Not.Null);
            Assert.That(_bootstrap.Script, Is.SameAs(_bootstrap.Novel.Runner));
            Assert.That(_bootstrap.Window.Runner, Is.SameAs(_bootstrap.Novel.Runner));
            Assert.That(_bootstrap.Window.Flow.HasLine, Is.True, "the finished investigation script does not close the next stage's line");
            Assert.That(_bootstrap.Window.Flow.Line.LineKey, Is.EqualTo("line.after"));

            FinishScript();
            Assert.That(_logs, Does.Contain("[Adv] the case is finished"));
        }

        [Test]
        public void AStatementCarriesItsRubyApartFromItsText()
        {
            var screen = new ConfrontationScreen(3, 3, false, false, null, "｜水城《みずき》", "｜書庫《しょこ》には入っていません。", 0, 1, null, null, 0);

            Assert.That(screen.Statement, Is.EqualTo("書庫には入っていません。"));
            Assert.That(screen.RubyStatement.Spans[0].Reading, Is.EqualTo("しょこ"));
            Assert.That(screen.Speaker, Is.EqualTo("水城"));
            Assert.That(screen.RubySpeaker.Spans[0].Reading, Is.EqualTo("みずき"));
        }

        [Test]
        public void PlacesAndDeductionAnswersShowNamesWithoutTheirRuby()
        {
            Assert.That(new InvestigationScreen("｜書庫《しょこ》", null, -1, false).PlaceName, Is.EqualTo("書庫"));
            Assert.That(new DeductionRow("｜犯人《はんにん》は", "｜水城《みずき》", true).Prompt, Is.EqualTo("犯人は"));
            Assert.That(new DeductionRow(null, "｜水城《みずき》", true).Answer, Is.EqualTo("水城"));
        }

        [Test]
        public void TestimonyStepsThroughTheStatementsAndShakingRevealsAnother()
        {
            StartTrial();

            Assert.That(_logs, Does.Contain("[Adv] chapter 'ch1' stage 'trial' (confrontation) started"));
            var view = (StandInConfrontationView)_bootstrap.ConfrontationView;
            Assert.That(view.IsVisible, Is.True);
            Assert.That(view.Current.IsDeduction, Is.False);
            Assert.That(view.Current.Statement, Is.EqualTo("statement.home"));
            Assert.That(view.Current.Speaker, Is.EqualTo("character.witness"));
            Assert.That(view.Current.StatementIndex, Is.Zero);
            Assert.That(view.Current.StatementCount, Is.EqualTo(2));
            Assert.That(view.Current.Gauge, Is.EqualTo(2));
            Assert.That(view.Current.GaugeMax, Is.EqualTo(2));

            _bootstrap.Tick(NovelCommand.Right, 0f);
            Assert.That(view.Current.Statement, Is.EqualTo("statement.time"));
            Assert.That(view.Current.Speaker, Is.Empty);
            _bootstrap.Tick(NovelCommand.Advance, 0f);
            Assert.That(view.Current.Statement, Is.EqualTo("statement.home"), "the testimony goes round");
            _bootstrap.Tick(NovelCommand.Left, 0f);
            Assert.That(view.Current.Statement, Is.EqualTo("statement.time"));
            _bootstrap.Tick(NovelCommand.Left, 0f);

            _bootstrap.Tick(NovelCommand.Shake, 0f);

            Assert.That(_logs, Does.Contain("[Adv] stage 'trial' shook 'home'"));
            Assert.That(_bootstrap.Window.Flow.Line.LineKey, Is.EqualTo("line.shake.home"));
            Assert.That(view.Current.Busy, Is.True);

            FinishScript();

            Assert.That(view.Current.Busy, Is.False);
            Assert.That(view.Current.StatementCount, Is.EqualTo(3));
            Assert.That(view.Current.Statement, Is.EqualTo("statement.home"), "shaking keeps the statement it shook");
            _bootstrap.Tick(NovelCommand.Right, 0f);
            _bootstrap.Tick(NovelCommand.Right, 0f);
            Assert.That(view.Current.Statement, Is.EqualTo("statement.cellar"));
        }

        [Test]
        public void TheWrongEvidenceCostsTheGaugeAndTheRightEvidenceMovesOn()
        {
            StartTrial();
            var view = (StandInConfrontationView)_bootstrap.ConfrontationView;
            var menu = (StandInListMenuView)_bootstrap.MenuView;

            _bootstrap.Tick(NovelCommand.Present, 0f);

            Assert.That(_bootstrap.Menu, Is.EqualTo(Bootstrap.MenuKind.Present));
            Assert.That(menu.Title, Is.EqualTo(ScreenKeys.DefaultPresent));
            Assert.That(menu.Labels, Is.EqualTo(new[] { "evidence.letter", "evidence.knife" }), "the evidence is listed in the order it was found");

            _bootstrap.Tick(NovelCommand.Advance, 0f);

            Assert.That(_logs, Does.Contain("[Adv] stage 'trial' presented 'letter' at 'home': wrong (gauge 1/2)"));
            Assert.That(_bootstrap.Confrontation.Gauge, Is.EqualTo(1));
            Assert.That(view.Current.Gauge, Is.EqualTo(1));
            Assert.That(_bootstrap.Window.Flow.Line.LineKey, Is.EqualTo("line.miss"));
            FinishScript();

            _bootstrap.Tick(NovelCommand.Right, 0f);
            _bootstrap.Tick(NovelCommand.Present, 0f);
            _bootstrap.Tick(NovelCommand.Down, 0f);
            _bootstrap.Tick(NovelCommand.Advance, 0f);

            Assert.That(_logs, Does.Contain("[Adv] stage 'trial' presented 'knife' at 'time': correct (gauge 1/2)"));
            Assert.That(_bootstrap.Window.Flow.Line.LineKey, Is.EqualTo("line.clear"));
            FinishScript();

            Assert.That(_bootstrap.Confrontation.Part.Id, Is.EqualTo("culprit"));
            Assert.That(view.Current.IsDeduction, Is.True);
            Assert.That(view.Current.Blanks, Has.Count.EqualTo(2));
            Assert.That(view.Current.Blanks[0].Prompt, Is.EqualTo("deduce.who"));
            Assert.That(view.Current.Blanks[0].Answer, Is.EqualTo(ScreenKeys.DefaultUnfilled));
            Assert.That(view.Current.Blanks[0].Filled, Is.False);
            Assert.That(view.Current.Blanks[1].Prompt, Is.Empty);
            Assert.That(view.Current.Submit, Is.EqualTo(ScreenKeys.DefaultSubmit));
            Assert.That(view.Current.SelectedRow, Is.Zero);
        }

        [Test]
        public void RunningOutOfTheGaugeIsGameOverAndAdvancingRetries()
        {
            StartTrial();
            var view = (StandInConfrontationView)_bootstrap.ConfrontationView;

            _bootstrap.Tick(NovelCommand.Present, 0f);
            _bootstrap.Tick(NovelCommand.Advance, 0f);
            FinishScript();
            _bootstrap.Tick(NovelCommand.Present, 0f);
            _bootstrap.Tick(NovelCommand.Advance, 0f);

            Assert.That(_logs, Does.Contain("[Adv] stage 'trial' presented 'letter' at 'home': wrong (gauge 0/2)"));
            Assert.That(_logs, Does.Contain("[Adv] stage 'trial' game over"));
            Assert.That(_bootstrap.Confrontation.IsOver, Is.True);
            Assert.That(_bootstrap.Script, Is.Null, "the miss script does not play once the game is over");
            Assert.That(view.Current.IsOver, Is.True);
            Assert.That(view.Current.GameOver, Is.EqualTo(ScreenKeys.DefaultGameOver));
            Assert.That(view.Current.Gauge, Is.Zero);

            _bootstrap.Tick(NovelCommand.Present, 0f);
            Assert.That(_bootstrap.IsMenuOpen, Is.False, "nothing can be presented after the game is over");

            _bootstrap.Tick(NovelCommand.Advance, 0f);

            Assert.That(_logs, Does.Contain("[Adv] stage 'trial' retried from the first part"));
            Assert.That(_bootstrap.Confrontation.IsOver, Is.False);
            Assert.That(view.Current.IsOver, Is.False);
            Assert.That(view.Current.Gauge, Is.EqualTo(2));
            Assert.That(view.Current.Statement, Is.EqualTo("statement.home"));
        }

        [Test]
        public void FillingTheBlanksAndDeducingFinishesTheTrialIntoTheEnding()
        {
            StartTrial();
            _bootstrap.Tick(NovelCommand.Right, 0f);
            _bootstrap.Tick(NovelCommand.Present, 0f);
            _bootstrap.Tick(NovelCommand.Down, 0f);
            _bootstrap.Tick(NovelCommand.Advance, 0f);
            FinishScript();
            var view = (StandInConfrontationView)_bootstrap.ConfrontationView;
            var menu = (StandInListMenuView)_bootstrap.MenuView;

            _bootstrap.Tick(NovelCommand.Advance, 0f);

            Assert.That(_bootstrap.Menu, Is.EqualTo(Bootstrap.MenuKind.Candidates));
            Assert.That(menu.Title, Is.EqualTo("deduce.who"));
            Assert.That(menu.Labels, Is.EqualTo(new[] { "character.witness", "character.detective" }));

            _bootstrap.Tick(NovelCommand.Down, 0f);
            _bootstrap.Tick(NovelCommand.Advance, 0f);

            Assert.That(_bootstrap.IsMenuOpen, Is.False);
            Assert.That(_bootstrap.Deduction, Is.EqualTo(new[] { 1, -1 }));
            Assert.That(view.Current.Blanks[0].Answer, Is.EqualTo("character.detective"));
            Assert.That(view.Current.Blanks[0].Filled, Is.True);

            _bootstrap.Tick(NovelCommand.Down, 0f);
            _bootstrap.Tick(NovelCommand.Down, 0f);
            Assert.That(view.Current.SelectedRow, Is.EqualTo(2), "the row after the blanks submits");
            _bootstrap.Tick(NovelCommand.Advance, 0f);
            Assert.That(view.Current.SelectedRow, Is.EqualTo(1), "submitting with a blank left points at that blank");
            Assert.That(_logs.Exists(line => line.Contains("deduced")), Is.False, "nothing is deduced while a blank is empty");

            _bootstrap.Tick(NovelCommand.Advance, 0f);
            Assert.That(menu.Labels, Is.EqualTo(new[] { "evidence.knife", "deduce.poison" }), "text candidates show their key");
            _bootstrap.Tick(NovelCommand.Advance, 0f);
            _bootstrap.Tick(NovelCommand.Down, 0f);
            _bootstrap.Tick(NovelCommand.Advance, 0f);

            Assert.That(_logs, Does.Contain("[Adv] stage 'trial' deduced 'culprit': wrong (gauge 1/2)"));
            Assert.That(view.Current.Gauge, Is.EqualTo(1));

            _bootstrap.Tick(NovelCommand.Up, 0f);
            _bootstrap.Tick(NovelCommand.Up, 0f);
            _bootstrap.Tick(NovelCommand.Advance, 0f);
            _bootstrap.Tick(NovelCommand.Advance, 0f);
            Assert.That(_bootstrap.Deduction, Is.EqualTo(new[] { 0, 0 }));
            _bootstrap.Tick(NovelCommand.Down, 0f);
            _bootstrap.Tick(NovelCommand.Down, 0f);
            _bootstrap.Tick(NovelCommand.Advance, 0f);

            Assert.That(_logs, Does.Contain("[Adv] stage 'trial' deduced 'culprit': correct (gauge 1/2)"));
            Assert.That(_logs, Does.Contain("[Adv] stage 'trial' finished"));
            Assert.That(_logs, Does.Contain("[Adv] chapter 'ch1' stage 'verdict' (ending) started"));
            Assert.That(_bootstrap.Confrontation, Is.Null);
            Assert.That(view.IsVisible, Is.False);
            Assert.That(_bootstrap.Window.Flow.Line.LineKey, Is.EqualTo("line.plain"), "a damaged gauge leads to the plain ending");

            FinishScript();
            Assert.That(_logs, Does.Contain("[Adv] the case is finished"));
        }

        // 調査で木箱と棚を調べ、手紙とナイフを持って対決に入る。
        private void StartTrial()
        {
            _bootstrap.Begin(TestTrial.Read());
            Examine(1);
            Examine(0);
            Assert.That(_bootstrap.Confrontation, Is.Not.Null);
        }

        private void Examine(int spot)
        {
            for (var i = 0; i < 10 && _bootstrap.PointedSpot != spot; i++)
            {
                _bootstrap.Tick(NovelCommand.Right, 0f);
            }

            Assert.That(_bootstrap.PointedSpot, Is.EqualTo(spot));
            _bootstrap.Tick(NovelCommand.Advance, 0f);
            FinishScript();
        }

        // 文字送りの途中なら全文を見せる押下が要るので、流しているスクリプトが替わるまで送る。
        private void FinishScript()
        {
            var script = _bootstrap.Script;
            for (var i = 0; i < 20 && script != null && ReferenceEquals(_bootstrap.Script, script); i++)
            {
                _bootstrap.Tick(NovelCommand.Advance, 0f);
            }

            Assert.That(_bootstrap.Script, Is.Not.SameAs(script), "the script finishes");
        }

        private void OnLog(string condition, string stackTrace, LogType type)
        {
            _logs.Add(condition);
        }
    }
}
