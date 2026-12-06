using System;
using System.Collections.Generic;
using System.Globalization;
using GameKit.Core;

namespace Adv.Core
{
    public sealed class DeductionBlank
    {
        public DeductionBlank(string id, IReadOnlyList<DeductionCandidate> candidates, string promptKey = null)
        {
            Id = SpecLists.Id(id, nameof(id));
            PromptKey = SpecGuard.NameKey(promptKey);
            if (candidates == null)
            {
                throw new ArgumentNullException(nameof(candidates));
            }

            var copy = new DeductionCandidate[candidates.Count];
            var answer = -1;
            for (var i = 0; i < copy.Length; i++)
            {
                var candidate = candidates[i] ?? throw new ArgumentException("candidates must not contain null", nameof(candidates));
                for (var j = 0; j < i; j++)
                {
                    if (copy[j].IsSameAs(candidate))
                    {
                        throw new ArgumentException("blank '" + Id + "' offers the candidate '" + candidate.Id + "' twice", nameof(candidates));
                    }
                }

                if (candidate.Correct)
                {
                    // 正解が 2 つあると、どちらを選んでも正しいのか作り手の書き違いなのか区別できない。
                    if (answer >= 0)
                    {
                        throw new ArgumentException(
                            "blank '" + Id + "' has more than one correct candidate (" + answer.ToString(CultureInfo.InvariantCulture) + " and "
                            + i.ToString(CultureInfo.InvariantCulture) + ")",
                            nameof(candidates));
                    }

                    answer = i;
                }

                copy[i] = candidate;
            }

            if (answer < 0)
            {
                throw new ArgumentException("blank '" + Id + "' has no correct candidate", nameof(candidates));
            }

            Candidates = Array.AsReadOnly(copy);
            AnswerIndex = answer;
        }

        public string Id { get; }

        // 空なら空欄の問いを出さない。
        public string PromptKey { get; }

        // 書いた順に見せる。
        public IReadOnlyList<DeductionCandidate> Candidates { get; }

        public int AnswerIndex { get; }
    }
}
