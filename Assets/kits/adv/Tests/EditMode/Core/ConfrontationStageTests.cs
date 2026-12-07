using System;
using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;

namespace Adv.Core.Tests
{
    public sealed class ConfrontationStageTests
    {
        // 定数配列を直接渡すと CA1861 になるので、欄に置く
        private static readonly string[] _knife = { "knife" };
        private static readonly string[] _homeAndTime = { "home", "time" };
        private static readonly string[] _homeTimeAndCellar = { "home", "time", "cellar" };
        private static readonly string[] _culprit = { "culprit" };
        private static readonly string[] _alibi = { "alibi" };
        private static readonly int[] _rightAnswers = { 1, 0 };
        private static readonly int[] _wrongCulprit = { 0, 0 };
        private static readonly int[] _oneBlankLeft = { 1, -1 };
        private static readonly int[] _tooFew = { 1 };
        private static readonly int[] _noSuchCandidate = { 1, 3 };

        [Test]
        public void PresentingTheRightEvidenceAtTheRightStatementMovesOn()
        {
            var progress = ConfrontationCase.Started();
            var run = ConfrontationCase.Run(progress);
            var parts = new List<string>();
            run.PartStarted += part => parts.Add(part.Id);

            Assert.That(run.Part.Id, Is.EqualTo("alibi"));
            Assert.That(run.Part.Kind, Is.EqualTo(ConfrontationPartKind.Testimony));
            Assert.That(run.Gauge, Is.EqualTo(3));
            Assert.That(Ids(run.Statements), Is.EqualTo(_homeAndTime));
            Assert.That(run.Present("cellar", "knife"), Is.EqualTo(ConfrontationRefusal.UnknownStatement), "the statement appears only after shaking");

            Assert.That(run.Shake("home"), Is.EqualTo(ConfrontationRefusal.None));
            Assert.That(run.Script.Line.LineKey, Is.EqualTo("line.shake.alibi"));
            Assert.That(run.Present("home", "knife"), Is.EqualTo(ConfrontationRefusal.Busy), "nothing can be presented while the shaking plays");

            run.Script.Advance();

            Assert.That(run.Script, Is.Null);
            Assert.That(progress.Flags.Get("pressedAlibi"), Is.EqualTo(1));
            Assert.That(Ids(run.Statements), Is.EqualTo(_homeTimeAndCellar));
            Assert.That(run.Present("cellar", "letter"), Is.EqualTo(ConfrontationRefusal.NotHeld));

            Assert.That(run.Present("cellar", "knife"), Is.EqualTo(ConfrontationRefusal.None));

            Assert.That(run.Script.Line.LineKey, Is.EqualTo("line.clear"));
            Assert.That(run.PartIndex, Is.EqualTo(0), "the part changes after the clear script");

            run.Script.Advance();

            Assert.That(parts, Is.EqualTo(_culprit));
            Assert.That(run.Part.Kind, Is.EqualTo(ConfrontationPartKind.Deduction));
            Assert.That(run.Statements, Is.Empty);
            Assert.That(run.Gauge, Is.EqualTo(3), "a right answer costs nothing");
            Assert.That(progress.Stage.Id, Is.EqualTo("trial"));
        }

        [Test]
        public void WrongAnswersEmptyTheGaugeAndTheGameIsOverAtZero()
        {
            var progress = ConfrontationCase.Started();
            var run = ConfrontationCase.Run(progress);
            var missed = 0;
            var over = 0;
            run.Missed += part => missed++;
            run.GameOver += () => over++;

            Assert.That(run.Present("time", "knife"), Is.EqualTo(ConfrontationRefusal.None));

            Assert.That(run.Gauge, Is.EqualTo(2));
            Assert.That(run.Damage, Is.EqualTo(1));
            Assert.That(progress.Flags.Get("trial.damage"), Is.EqualTo(1));
            Assert.That(run.Script.Line.LineKey, Is.EqualTo("line.miss"));

            run.Script.Advance();
            run.Present("home", "knife");
            run.Script.Advance();

            Assert.That(run.Gauge, Is.EqualTo(1));
            Assert.That(run.IsOver, Is.False);

            run.Present("time", "knife");

            Assert.That(run.Gauge, Is.EqualTo(0));
            Assert.That(run.IsOver, Is.True);
            Assert.That(missed, Is.EqualTo(3));
            Assert.That(over, Is.EqualTo(1));
            Assert.That(run.Script, Is.Null, "the miss script does not play once the game is over");
            Assert.That(run.Present("time", "knife"), Is.EqualTo(ConfrontationRefusal.Over));
            Assert.That(run.Shake("home"), Is.EqualTo(ConfrontationRefusal.Over));
            Assert.That(progress.Stage.Id, Is.EqualTo("trial"));
        }

        [Test]
        public void AGameOverIsRetriedFromTheHeadOfTheStage()
        {
            var progress = new CaseProgress(ConfrontationCase.Read());
            progress.Restore(new CaseState("ch1", "trial", 2, new Dictionary<string, int> { ["trial.damage"] = 1 }, _knife));
            var run = ConfrontationCase.Run(progress);
            var parts = new List<string>();
            run.PartStarted += part => parts.Add(part.Id);

            Assert.That(run.Retry(), Is.EqualTo(ConfrontationRefusal.NotOver));

            run.Deduce(_wrongCulprit);

            Assert.That(run.IsOver, Is.True, "the deduction costs 2 of the 2 left");

            Assert.That(run.Retry(), Is.EqualTo(ConfrontationRefusal.None));

            Assert.That(run.IsOver, Is.False);
            Assert.That(run.Gauge, Is.EqualTo(3));
            Assert.That(run.Damage, Is.EqualTo(0));
            Assert.That(run.Retries, Is.EqualTo(1));
            Assert.That(progress.Flags.Get("trial.damage"), Is.EqualTo(3), "the emptied gauge stays in the damage flag");
            Assert.That(progress.Flags.Get("trial.damage.retries"), Is.EqualTo(1));
            Assert.That(run.PartIndex, Is.EqualTo(0));
            Assert.That(parts, Is.EqualTo(_alibi));
            Assert.That(progress.Current, Is.SameAs(run));
        }

        [Test]
        public void ARetriedGaugeEmptiesAgainAndIsSavedWithTheRetries()
        {
            var content = ConfrontationCase.Read();
            var progress = new CaseProgress(content);
            progress.Restore(new CaseState("ch1", "trial", 1, new Dictionary<string, int> { ["trial.damage"] = 3 }, _knife));
            var run = ConfrontationCase.Run(progress);
            run.Retry();

            run.Present("time", "knife");
            run.Script.Advance();

            Assert.That(run.Gauge, Is.EqualTo(2));
            Assert.That(progress.Flags.Get("trial.damage"), Is.EqualTo(4));

            var second = new CaseProgress(content);
            second.Restore(CaseStateJson.FromJson(CaseStateJson.ToJson(progress.Save())));
            var restored = ConfrontationCase.Run(second);

            Assert.That(restored.Gauge, Is.EqualTo(2));
            Assert.That(restored.Retries, Is.EqualTo(1));

            restored.Present("time", "knife");
            restored.Script.Advance();
            restored.Present("time", "knife");

            Assert.That(restored.IsOver, Is.True);
            Assert.That(second.Flags.Get("trial.damage"), Is.EqualTo(6));
            Assert.That(restored.Retry(), Is.EqualTo(ConfrontationRefusal.None));
            Assert.That(restored.Gauge, Is.EqualTo(3));
            Assert.That(second.Flags.Get("trial.damage.retries"), Is.EqualTo(2));
        }

        [Test]
        public void ANewVisitOfTheStageForgetsTheRetries()
        {
            var progress = ConfrontationCase.Started();
            progress.Flags.Set("trial.damage", 3);
            progress.Flags.Set("trial.damage.retries", 1);
            progress.Start();

            Assert.That(ConfrontationCase.Run(progress).Gauge, Is.EqualTo(3));
            Assert.That(progress.Flags.IsSet("trial.damage"), Is.False);
            Assert.That(progress.Flags.IsSet("trial.damage.retries"), Is.False);
        }

        [Test]
        public void FillingEveryBlankRightMovesOn()
        {
            var progress = new CaseProgress(ConfrontationCase.Read());
            progress.Restore(new CaseState("ch1", "trial", 2, null, _knife));
            var run = ConfrontationCase.Run(progress);
            var blanks = run.Part.Deduction.Blanks;

            Assert.That(run.Part.Id, Is.EqualTo("culprit"));
            Assert.That(blanks[0].PromptKey, Is.EqualTo("deduce.who"));
            Assert.That(blanks[0].Candidates[1].Kind, Is.EqualTo(DeductionCandidateKind.Character));
            Assert.That(blanks[1].Candidates[2].Kind, Is.EqualTo(DeductionCandidateKind.Text));
            Assert.That(blanks[1].Candidates[2].Id, Is.EqualTo("deduce.poison"));
            Assert.That(run.Present("home", "knife"), Is.EqualTo(ConfrontationRefusal.WrongKind));
            Assert.That(run.Deduce(_oneBlankLeft), Is.EqualTo(ConfrontationRefusal.Unfilled));
            Assert.That(run.Deduce(_tooFew), Is.EqualTo(ConfrontationRefusal.Unfilled));
            Assert.That(run.Deduce(_noSuchCandidate), Is.EqualTo(ConfrontationRefusal.UnknownCandidate));
            Assert.That(run.Gauge, Is.EqualTo(3), "a refused deduction costs nothing");

            Assert.That(run.Deduce(_wrongCulprit), Is.EqualTo(ConfrontationRefusal.None));

            Assert.That(run.Gauge, Is.EqualTo(1), "the part's own penalty is used");
            Assert.That(run.Part.Id, Is.EqualTo("culprit"));

            Assert.That(run.Deduce(_rightAnswers), Is.EqualTo(ConfrontationRefusal.None));

            Assert.That(run.IsPlaying, Is.False);
            Assert.That(progress.Stage.Id, Is.EqualTo("verdict"));
        }

        [Test]
        public void TheConfrontationIsSavedWithItsPartAndGauge()
        {
            var content = ConfrontationCase.Read();
            var progress = ConfrontationCase.Started(content);
            var run = ConfrontationCase.Run(progress);
            run.Shake("home");
            run.Script.Advance();
            run.Present("cellar", "knife");
            run.Script.Advance();
            run.Deduce(_wrongCulprit);

            var saved = progress.Save();
            var json = CaseStateJson.ToJson(saved);

            Assert.That(saved.StageId, Is.EqualTo("trial"));
            Assert.That(saved.Position, Is.EqualTo(2));
            Assert.That(saved.Flags["trial.damage"], Is.EqualTo(2));
            Assert.That(saved.Flags["pressedAlibi"], Is.EqualTo(1));

            var second = new CaseProgress(content);
            second.Restore(CaseStateJson.FromJson(json));
            var restored = ConfrontationCase.Run(second);

            Assert.That(restored.Part.Id, Is.EqualTo("culprit"));
            Assert.That(restored.Gauge, Is.EqualTo(1));
            Assert.That(restored.IsOver, Is.False);
        }

        [Test]
        public void ASaveWithAnEmptyGaugeRestoresIntoTheGameOver()
        {
            var progress = new CaseProgress(ConfrontationCase.Read());
            var over = 0;
            progress.StageStarted += run => ((ConfrontationStageRun)run).GameOver += () => over++;

            progress.Restore(new CaseState("ch1", "trial", 1, new Dictionary<string, int> { ["trial.damage"] = 3 }, _knife));
            var restored = ConfrontationCase.Run(progress);

            Assert.That(restored.IsOver, Is.True);
            Assert.That(over, Is.EqualTo(1));
            Assert.That(restored.Shake("home"), Is.EqualTo(ConfrontationRefusal.Over));
            Assert.That(restored.Retry(), Is.EqualTo(ConfrontationRefusal.None));
            Assert.That(restored.Gauge, Is.EqualTo(3));
        }

        [Test]
        public void MovingToAnotherStageStopsTheConfrontation()
        {
            var progress = ConfrontationCase.Started();
            var run = ConfrontationCase.Run(progress);
            run.Shake("home");
            var shaking = run.Script;

            progress.Start();
            shaking.Advance();

            Assert.That(run.IsPlaying, Is.False);
            Assert.That(run.Script, Is.Null);
            Assert.That(run.Shake("home"), Is.EqualTo(ConfrontationRefusal.NotPlaying));
            Assert.That(ConfrontationCase.Run(progress), Is.Not.SameAs(run));
            Assert.That(ConfrontationCase.Run(progress).Script, Is.Null, "the stopped shaking does not reach the new run");
        }

        [Test]
        public void TheStageTypeSetWithoutConfrontationsRefusesTheConfrontationStage()
        {
            Assert.Throws<TuningJsonException>(() => TestCase.Read(ConfrontationCase.Files()));
        }

        [Test]
        public void ConfrontationDataIsRefusedOnConstruction()
        {
            var statement = new StatementSpec("s", "line.s", "shake");
            var testimony = new TestimonySpec(new[] { statement }, "s", "knife");
            var blank = new DeductionBlank("b", new[] { new DeductionCandidate(DeductionCandidateKind.Text, "t", true) });

            Assert.Throws<ArgumentException>(() => new TestimonySpec(new[] { statement }, "other", "knife"));
            Assert.Throws<ArgumentException>(() => new ConfrontationPart("p"));
            Assert.Throws<ArgumentException>(() => new ConfrontationPart("p", testimony, new DeductionSpec(new[] { blank })));
            Assert.Throws<ArgumentException>(() => new ConfrontationStage("flag", Array.Empty<ConfrontationPart>()));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ConfrontationStage("flag", new[] { new ConfrontationPart("p", testimony) }, 0));
            Assert.Throws<ArgumentException>(() => new ConfrontationStage("flag", new[] { new ConfrontationPart("p", testimony) }, retryFlag: "flag"));
            Assert.Throws<ArgumentException>(() => new DeductionBlank("b", new[] { new DeductionCandidate(DeductionCandidateKind.Text, "t") }));
            Assert.Throws<ArgumentException>(() => new DeductionBlank(
                "b", new[] { new DeductionCandidate(DeductionCandidateKind.Text, "t", true), new DeductionCandidate(DeductionCandidateKind.Text, "u", true) }));
            Assert.Throws<ArgumentException>(() => new DeductionBlank(
                "b", new[] { new DeductionCandidate(DeductionCandidateKind.Text, "t", true), new DeductionCandidate(DeductionCandidateKind.Text, "t") }));

            var stage = new ConfrontationStage("flag", new[] { new ConfrontationPart("p", testimony), new ConfrontationPart("q", testimony, penalty: 3) });
            Assert.That(stage.GaugeMax, Is.EqualTo(ConfrontationStage.DefaultGaugeMax));
            Assert.That(stage.RetryFlag, Is.EqualTo("flag.retries"));
            Assert.That(new ConfrontationStage("flag", stage.Parts, retryFlag: "tries").RetryFlag, Is.EqualTo("tries"));
            Assert.That(stage.PenaltyOf(stage.Parts[0]), Is.EqualTo(ConfrontationStage.DefaultPenalty));
            Assert.That(stage.PenaltyOf(stage.Parts[1]), Is.EqualTo(3));
        }

        private static List<string> Ids(IReadOnlyList<StatementSpec> statements)
        {
            var ids = new List<string>(statements.Count);
            foreach (var statement in statements)
            {
                ids.Add(statement.Id);
            }

            return ids;
        }
    }
}
