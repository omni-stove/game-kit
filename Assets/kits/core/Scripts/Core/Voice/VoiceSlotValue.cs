namespace GameKit.Core
{
    public sealed class VoiceSlotValue
    {
        public VoiceSlotValue(string slotId, string candidateId, float score)
        {
            SlotId = SpecLists.Id(slotId, nameof(slotId));
            CandidateId = SpecLists.Id(candidateId, nameof(candidateId));
            Score = SpecGuard.Fraction(score, nameof(score));
        }

        public string SlotId { get; }

        public string CandidateId { get; }

        // 候補の読みか別名と照らした近さ。そのまま同じなら 1。
        public float Score { get; }
    }
}
