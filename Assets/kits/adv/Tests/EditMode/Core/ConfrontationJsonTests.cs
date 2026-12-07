using System;
using GameKit.Core;
using NUnit.Framework;

namespace Adv.Core.Tests
{
    public sealed class ConfrontationJsonTests
    {
        [Test]
        public void TheConfrontationAndTheEndingAreReadFromTheChapters()
        {
            var stages = ConfrontationCase.Read().Chapters[0].Stages;
            var trial = (ConfrontationStage)stages[0].Data;
            var verdict = (EndingStage)stages[1].Data;

            Assert.That(stages[0].Type, Is.EqualTo(ConfrontationStageType.ConfrontationId));
            Assert.That(trial.DamageFlag, Is.EqualTo("trial.damage"));
            Assert.That(trial.RetryFlag, Is.EqualTo("trial.damage" + ConfrontationStage.DefaultRetryFlagSuffix));
            Assert.That(trial.GaugeMax, Is.EqualTo(3));
            Assert.That(trial.Parts, Has.Count.EqualTo(2));

            var alibi = trial.Parts[0];
            Assert.That(alibi.MissScriptId, Is.EqualTo("miss"));
            Assert.That(alibi.ClearScriptId, Is.EqualTo("clear.testimony"));
            Assert.That(alibi.Testimony.StatementId, Is.EqualTo("cellar"));
            Assert.That(alibi.Testimony.EvidenceId, Is.EqualTo("knife"));
            Assert.That(alibi.Testimony.Statements[0].SpeakerKey, Is.EqualTo("character.narrator"));
            Assert.That(alibi.Testimony.Statements[1].SpeakerKey, Is.Empty);
            Assert.That(alibi.Testimony.Statements[2].Conditions[0].Flag, Is.EqualTo("pressedAlibi"));
            Assert.That(alibi.Testimony.Statements[2].Conditions[0].Comparison, Is.EqualTo(StoryFlagCondition.DefaultComparison));

            var culprit = trial.Parts[1];
            Assert.That(culprit.Testimony, Is.Null);
            Assert.That(trial.PenaltyOf(culprit), Is.EqualTo(2));
            Assert.That(culprit.Deduction.Blanks[0].AnswerIndex, Is.EqualTo(1));
            Assert.That(culprit.Deduction.Blanks[1].AnswerIndex, Is.EqualTo(0));
            Assert.That(culprit.Deduction.Blanks[1].PromptKey, Is.Empty);

            Assert.That(stages[1].Type, Is.EqualTo(EndingStageType.EndingId));
            Assert.That(verdict.ResultFlag, Is.EqualTo("ch1.ending"));
            Assert.That(verdict.Branches[0].Conditions[0].Comparison, Is.EqualTo(StoryFlagRules.EqualKey));
            Assert.That(verdict.Branches[1].Conditions, Is.Empty);
        }

        [Test]
        public void TheGaugeFallsBackToItsDefaults()
        {
            var trial = ConfrontationCase.Trial
                .Replace(" \"gaugeMax\": 3,", string.Empty, StringComparison.Ordinal)
                .Replace(" \"penalty\": 1,", string.Empty, StringComparison.Ordinal);

            var data = (ConfrontationStage)ConfrontationCase.Read(Chapters(trial, ConfrontationCase.Ending)).Chapters[0].Stages[0].Data;

            Assert.That(data.GaugeMax, Is.EqualTo(ConfrontationStage.DefaultGaugeMax));
            Assert.That(data.Penalty, Is.EqualTo(ConfrontationStage.DefaultPenalty));
        }

        [Test]
        public void TheRetryFlagIsReadWhenWritten()
        {
            var trial = ConfrontationCase.Trial.Replace("\"damageFlag\": \"trial.damage\",", "\"damageFlag\": \"trial.damage\", \"retryFlag\": \"trial.tries\",", StringComparison.Ordinal);

            var data = (ConfrontationStage)ConfrontationCase.Read(Chapters(trial, ConfrontationCase.Ending)).Chapters[0].Stages[0].Data;

            Assert.That(data.RetryFlag, Is.EqualTo("trial.tries"));
        }

        [TestCase("\"shake.time\"", "\"shake.none\"", "chapters[0].stages[0].parts")]
        [TestCase("\"missScriptId\": \"miss\"", "\"missScriptId\": \"none\"", "chapters[0].stages[0].parts")]
        [TestCase("\"statementId\": \"cellar\", \"evidenceId\": \"knife\"", "\"statementId\": \"cellar\", \"evidenceId\": \"gun\"", "chapters[0].stages[0].parts")]
        [TestCase("{\"characterId\": \"detective\"}", "{\"characterId\": \"stranger\"}", "chapters[0].stages[0].parts")]
        [TestCase("{\"evidenceId\": \"letter\"}", "{\"evidenceId\": \"gun\"}", "chapters[0].stages[0].parts")]
        [TestCase("\"conditions\": [{\"flag\": \"pressedAlibi\"}]", "\"conditions\": [{\"flag\": \"pressedAlibi\", \"comparison\": \"near\"}]",
            "chapters[0].stages[0].parts")]
        [TestCase("\"gaugeMax\": 3", "\"gaugeMax\": 0", "chapters[0].stages[0].gaugeMax")]
        [TestCase("\"damageFlag\": \"trial.damage\",", "\"damageFlag\": \"trial.damage\", \"retryFlag\": \"trial.damage\",", "chapters[0].stages[0].retryFlag")]
        [TestCase("\"answer\": {\"statementId\": \"cellar\"", "\"answer\": {\"statementId\": \"nowhere\"",
            "chapters[0].stages[0].parts[0].testimony.answer.statementId")]
        [TestCase("{\"characterId\": \"detective\"}", "{\"characterId\": \"detective\", \"textKey\": \"k\"}",
            "chapters[0].stages[0].parts[1].deduction.blanks[0].candidates[0].textKey")]
        [TestCase("{\"characterId\": \"detective\"}", "{\"correct\": false}", "chapters[0].stages[0].parts[1].deduction.blanks[0].candidates[0]")]
        [TestCase("{\"characterId\": \"narrator\", \"correct\": true}", "{\"characterId\": \"narrator\"}",
            "chapters[0].stages[0].parts[1].deduction.blanks[0].candidates")]
        [TestCase("{\"id\": \"culprit\", \"penalty\": 2, ", "{\"id\": \"culprit\", \"penalty\": 2, \"testimony\": {}, ",
            "chapters[0].stages[0].parts[1]")]
        public void AWrongConfrontationIsRefusedWhereItIsWritten(string written, string replaced, string item)
        {
            var trial = ConfrontationCase.Trial;
            Assert.That(trial, Does.Contain(written), "the test replaces text that is in the case");

            var e = Assert.Throws<TuningJsonException>(
                () => ConfrontationCase.Read(Chapters(trial.Replace(written, replaced, StringComparison.Ordinal), ConfrontationCase.Ending)));

            Assert.That(e.SourceName, Is.EqualTo(TestCase.SourceOf(CaseFiles.ChaptersFile)));
            Assert.That(e.Item, Is.EqualTo(item));
        }

        [TestCase("\"ending.plain\"", "\"ending.none\"", "chapters[0].stages[1].branches")]
        [TestCase("{\"id\": \"plain\", \"scriptId\": \"ending.plain\"}", "{\"id\": \"plain\", \"scriptId\": \"ending.plain\", \"conditions\": [{\"flag\": \"x\"}]}",
            "chapters[0].stages[1].branches")]
        [TestCase("\"comparison\": \"equal\"", "\"comparison\": \"near\"", "chapters[0].stages[1].branches")]
        [TestCase("\"resultFlag\": \"ch1.ending\", ", "", "chapters[0].stages[1].resultFlag")]
        public void AWrongEndingIsRefusedWhereItIsWritten(string written, string replaced, string item)
        {
            Assert.That(ConfrontationCase.Ending.Contains(written, StringComparison.Ordinal), Is.True, "the test replaces text that is in the case");

            var e = Assert.Throws<TuningJsonException>(
                () => ConfrontationCase.Read(Chapters(ConfrontationCase.Trial, ConfrontationCase.Ending.Replace(written, replaced, StringComparison.Ordinal))));

            Assert.That(e.SourceName, Is.EqualTo(TestCase.SourceOf(CaseFiles.ChaptersFile)));
            Assert.That(e.Item, Is.EqualTo(item));
        }

        private static string Chapters(string trial, string ending)
        {
            return "{\"chapters\": [{\"id\": \"ch1\", \"nameKey\": \"chapter.1\", \"stages\": [" + trial + ", " + ending + "]}]}";
        }
    }
}
