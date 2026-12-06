using System;
using GameKit.Core;

namespace Adv.Core
{
    public sealed class DeductionCandidate
    {
        public DeductionCandidate(DeductionCandidateKind kind, string id, bool correct = false)
        {
            Kind = SpecGuard.Defined(kind, nameof(kind));
            Id = SpecLists.Id(id, nameof(id));
            Correct = correct;
        }

        public DeductionCandidateKind Kind { get; }

        // 証拠品なら証拠品の Id、人物なら人物の Id、文言なら文言キー
        public string Id { get; }

        public bool Correct { get; }

        public bool IsSameAs(DeductionCandidate other)
        {
            return other != null && other.Kind == Kind && string.Equals(other.Id, Id, StringComparison.Ordinal);
        }
    }
}
