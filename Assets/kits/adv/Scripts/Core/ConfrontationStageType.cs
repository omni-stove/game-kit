using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Adv.Core
{
    // 証言と推理を書いた順に解かせる段階。間違えるとゲージが減り、0 になるとゲームオーバーになる。
    public sealed class ConfrontationStageType : IStageType
    {
        public const string ConfrontationId = "confrontation";

        public const string DamageFlagItem = "damageFlag";
        public const string RetryFlagItem = "retryFlag";
        public const string GaugeMaxItem = "gaugeMax";
        public const string PenaltyItem = "penalty";
        public const string PartsItem = "parts";

        public const string IdItem = SpecJsonReader.IdItem;
        public const string TestimonyItem = "testimony";
        public const string DeductionItem = "deduction";
        public const string ClearScriptIdItem = "clearScriptId";
        public const string MissScriptIdItem = "missScriptId";

        public const string StatementsItem = "statements";
        public const string AnswerItem = "answer";

        public const string StatementIdItem = "statementId";
        public const string EvidenceIdItem = "evidenceId";

        public const string LineKeyItem = "lineKey";
        public const string SpeakerKeyItem = "speakerKey";
        public const string ShakeScriptIdItem = "shakeScriptId";
        public const string ConditionsItem = "conditions";

        public const string BlanksItem = "blanks";
        public const string PromptKeyItem = "promptKey";
        public const string CandidatesItem = "candidates";

        public const string CharacterIdItem = "characterId";
        public const string TextKeyItem = "textKey";
        public const string CorrectItem = "correct";

        private static readonly string[] _itemNames = { DamageFlagItem, RetryFlagItem, GaugeMaxItem, PenaltyItem, PartsItem };

        private static readonly (string Item, DeductionCandidateKind Kind)[] _candidateKinds =
        {
            (EvidenceIdItem, DeductionCandidateKind.Evidence),
            (CharacterIdItem, DeductionCandidateKind.Character),
            (TextKeyItem, DeductionCandidateKind.Text),
        };

        public static IReadOnlyList<string> PartItemNames { get; } = new[] { IdItem, TestimonyItem, DeductionItem, PenaltyItem, ClearScriptIdItem, MissScriptIdItem };

        public static IReadOnlyList<string> TestimonyItemNames { get; } = new[] { StatementsItem, AnswerItem };

        public static IReadOnlyList<string> AnswerItemNames { get; } = new[] { StatementIdItem, EvidenceIdItem };

        public static IReadOnlyList<string> StatementItemNames { get; } = new[] { IdItem, LineKeyItem, SpeakerKeyItem, ShakeScriptIdItem, ConditionsItem };

        public static IReadOnlyList<string> DeductionItemNames { get; } = new[] { BlanksItem };

        public static IReadOnlyList<string> BlankItemNames { get; } = new[] { IdItem, PromptKeyItem, CandidatesItem };

        public static IReadOnlyList<string> CandidateItemNames { get; } = new[] { EvidenceIdItem, CharacterIdItem, TextKeyItem, CorrectItem };

        public string Id => ConfrontationId;

        public IReadOnlyList<string> ItemNames => _itemNames;

        public object Read(ServerDataJson.Fields fields)
        {
            if (fields == null)
            {
                throw new ArgumentNullException(nameof(fields));
            }

            var damageFlag = SpecJsonReader.RequireText(fields, DamageFlagItem);
            var retryFlag = fields.ReadString(RetryFlagItem, null);
            var gaugeMax = fields.ReadInt(GaugeMaxItem, ConfrontationStage.DefaultGaugeMax);
            var penalty = fields.ReadInt(PenaltyItem, ConfrontationStage.DefaultPenalty);
            var parts = SpecJsonReader.ReadUniqueList(fields, PartsItem, PartItemNames, ReadPart, p => p.Id, "part", MissingList.Required);
            return new ConfrontationStage(damageFlag, parts, gaugeMax, penalty, retryFlag);
        }

        public void Check(StageCheck check)
        {
            if (check == null)
            {
                throw new ArgumentNullException(nameof(check));
            }

            var data = check.Data<ConfrontationStage>();
            var catalog = check.Catalog;
            foreach (var part in data.Parts)
            {
                CheckScript(check, part, part.ClearScriptId, "when cleared");
                CheckScript(check, part, part.MissScriptId, "on a miss");
                if (part.Testimony != null)
                {
                    CheckTestimony(check, part);
                    continue;
                }

                foreach (var blank in part.Deduction.Blanks)
                {
                    foreach (var candidate in blank.Candidates)
                    {
                        if (candidate.Kind == DeductionCandidateKind.Evidence && !catalog.HasEvidence(candidate.Id))
                        {
                            throw check.Fail(PartsItem, "part '" + part.Id + "' blank '" + blank.Id + "' offers the unknown evidence '" + candidate.Id + "'");
                        }

                        if (candidate.Kind == DeductionCandidateKind.Character && catalog.FindCharacter(candidate.Id) == null)
                        {
                            throw check.Fail(PartsItem, "part '" + part.Id + "' blank '" + blank.Id + "' offers the unknown character '" + candidate.Id + "'");
                        }
                    }
                }
            }
        }

        public IStageRun Begin(StageSpec stage, CaseProgress progress, int position)
        {
            if (progress == null)
            {
                throw new ArgumentNullException(nameof(progress));
            }

            var check = new StageCheck(stage, progress.Content.Catalog);
            Check(check);
            var data = check.Data<ConfrontationStage>();
            if (position < 0 || position > data.Parts.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(position), position, "stage '" + stage.Id + "' position must be 0 or point at one of its parts");
            }

            return new ConfrontationStageRun(stage, data, progress, position);
        }

        private static void CheckTestimony(StageCheck check, ConfrontationPart part)
        {
            var catalog = check.Catalog;
            if (!catalog.HasEvidence(part.Testimony.EvidenceId))
            {
                throw check.Fail(PartsItem, "part '" + part.Id + "' is answered with the unknown evidence '" + part.Testimony.EvidenceId + "'");
            }

            foreach (var statement in part.Testimony.Statements)
            {
                if (catalog.Scripts.Find(statement.ShakeScriptId) == null)
                {
                    throw check.Fail(PartsItem, "part '" + part.Id + "' statement '" + statement.Id + "' is shaken with the unknown script '" + statement.ShakeScriptId + "'");
                }

                StageConditionsJson.Check(check, PartsItem, "part '" + part.Id + "' statement '" + statement.Id + "'", statement.Conditions);
            }
        }

        private static void CheckScript(StageCheck check, ConfrontationPart part, string scriptId, string when)
        {
            if (scriptId.Length > 0 && check.Catalog.Scripts.Find(scriptId) == null)
            {
                throw check.Fail(PartsItem, "part '" + part.Id + "' plays the unknown script '" + scriptId + "' " + when);
            }
        }

        private static ConfrontationPart ReadPart(ServerDataJson.Fields fields)
        {
            var id = SpecJsonReader.RequireText(fields, IdItem);
            var testimonyFields = fields.Object(TestimonyItem, TestimonyItemNames);
            var deductionFields = fields.Object(DeductionItem, DeductionItemNames);
            if ((testimonyFields == null) == (deductionFields == null))
            {
                throw fields.Rejected(fields.Path, "a part must have either '" + TestimonyItem + "' or '" + DeductionItem + "', not both or neither");
            }

            var testimony = testimonyFields == null ? null : SpecJsonReader.Build(testimonyFields, TestimonyItemNames, () => ReadTestimony(testimonyFields));
            var deduction = deductionFields == null ? null : SpecJsonReader.Build(deductionFields, DeductionItemNames, () => ReadDeduction(deductionFields));
            var penalty = fields.ReadInt(PenaltyItem, 0);
            var clearScriptId = fields.ReadString(ClearScriptIdItem, null);
            var missScriptId = fields.ReadString(MissScriptIdItem, null);
            return new ConfrontationPart(id, testimony, deduction, penalty, clearScriptId, missScriptId);
        }

        private static TestimonySpec ReadTestimony(ServerDataJson.Fields fields)
        {
            var statements = SpecJsonReader.ReadUniqueList(fields, StatementsItem, StatementItemNames, ReadStatement, s => s.Id, "statement", MissingList.Required);
            fields.Require(AnswerItem);
            var answer = fields.Object(AnswerItem, AnswerItemNames);
            var statementId = SpecJsonReader.RequireText(answer, StatementIdItem);
            var evidenceId = SpecJsonReader.RequireText(answer, EvidenceIdItem);
            return SpecJsonReader.Build(answer, AnswerItemNames, () => new TestimonySpec(statements, statementId, evidenceId));
        }

        private static StatementSpec ReadStatement(ServerDataJson.Fields fields)
        {
            var id = SpecJsonReader.RequireText(fields, IdItem);
            var lineKey = SpecJsonReader.RequireText(fields, LineKeyItem);
            var shakeScriptId = SpecJsonReader.RequireText(fields, ShakeScriptIdItem);
            var speakerKey = fields.ReadString(SpeakerKeyItem, null);
            var conditions = StageConditionsJson.Read(fields, ConditionsItem);
            return new StatementSpec(id, lineKey, shakeScriptId, speakerKey, conditions);
        }

        private static DeductionSpec ReadDeduction(ServerDataJson.Fields fields)
        {
            var blanks = SpecJsonReader.ReadUniqueList(fields, BlanksItem, BlankItemNames, ReadBlank, b => b.Id, "blank", MissingList.Required);
            return new DeductionSpec(blanks);
        }

        private static DeductionBlank ReadBlank(ServerDataJson.Fields fields)
        {
            var id = SpecJsonReader.RequireText(fields, IdItem);
            var promptKey = fields.ReadString(PromptKeyItem, null);
            fields.Require(CandidatesItem);
            var candidates = SpecJsonReader.ReadList(fields, CandidatesItem, CandidateItemNames, ReadCandidate);
            return new DeductionBlank(id, candidates, promptKey);
        }

        private static DeductionCandidate ReadCandidate(ServerDataJson.Fields fields)
        {
            var correct = fields.ReadBool(CorrectItem, false);
            DeductionCandidate candidate = null;
            foreach (var (item, kind) in _candidateKinds)
            {
                if (fields.Find(item) == null)
                {
                    continue;
                }

                if (candidate != null)
                {
                    throw fields.Rejected(fields.ItemPath(item), "a candidate must name only one of '" + EvidenceIdItem + "', '" + CharacterIdItem + "' or '" + TextKeyItem + "'");
                }

                var id = SpecJsonReader.RequireText(fields, item);
                candidate = SpecJsonReader.Build(fields, CandidateItemNames, () => new DeductionCandidate(kind, id, correct));
            }

            return candidate
                ?? throw fields.Rejected(fields.Path, "a candidate must name one of '" + EvidenceIdItem + "', '" + CharacterIdItem + "' or '" + TextKeyItem + "'");
        }
    }
}
