using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 照らし合わせた結果。断ったときも、どの命令のどの枠で断ったかを残し、ゲームが聞き返せるようにする。
    public sealed class VoiceMatch
    {
        private static readonly IReadOnlyList<VoiceSlotValue> _noSlots = Array.Empty<VoiceSlotValue>();
        private static readonly IReadOnlyList<string> _noChoices = Array.Empty<string>();

        private VoiceMatch(
            VoiceMatchSource source,
            VoiceRefusal refusal,
            string text,
            string intentId,
            IReadOnlyList<VoiceSlotValue> slots,
            float confidence,
            string slotId,
            IReadOnlyList<string> choices)
        {
            Source = source;
            Refusal = refusal;
            Text = text ?? string.Empty;
            IntentId = intentId;
            Slots = slots ?? _noSlots;
            Confidence = confidence;
            SlotId = slotId;
            Choices = choices ?? _noChoices;
        }

        public VoiceMatchSource Source { get; }

        public VoiceRefusal Refusal { get; }

        public bool IsAccepted => Refusal == VoiceRefusal.None;

        // 照らし合わせた、そろえた後の文字列。
        public string Text { get; }

        // 断ったときも、言い回しが合った命令があればその Id を持つ。
        public string IntentId { get; }

        // 断ったときは、決まった枠だけを持つ。
        public IReadOnlyList<VoiceSlotValue> Slots { get; }

        // 0 から 1。決めた枠の近さのうち一番低いもの。断ったときは 0。
        public float Confidence { get; }

        // MissingSlot・UnknownValue・UnknownSlot・Ambiguous で断った枠。命令が決まらない Ambiguous では null。
        public string SlotId { get; }

        // Ambiguous で決められなかった候補の Id。SlotId が null なら命令の Id。
        public IReadOnlyList<string> Choices { get; }

        public string ValueOf(string slotId)
        {
            foreach (var slot in Slots)
            {
                if (string.Equals(slot.SlotId, slotId, StringComparison.Ordinal))
                {
                    return slot.CandidateId;
                }
            }

            return null;
        }

        public static VoiceMatch Accepted(VoiceMatchSource source, string text, string intentId, IReadOnlyList<VoiceSlotValue> slots, float confidence)
        {
            return new VoiceMatch(
                SpecGuard.Defined(source, nameof(source)),
                VoiceRefusal.None,
                text,
                SpecLists.Id(intentId, nameof(intentId)),
                Copy(slots),
                SpecGuard.Fraction(confidence, nameof(confidence)),
                null,
                null);
        }

        public static VoiceMatch Refused(
            VoiceMatchSource source,
            VoiceRefusal refusal,
            string text,
            string intentId = null,
            IReadOnlyList<VoiceSlotValue> slots = null,
            string slotId = null,
            IReadOnlyList<string> choices = null)
        {
            if (SpecGuard.Defined(refusal, nameof(refusal)) == VoiceRefusal.None)
            {
                throw new ArgumentException(nameof(refusal) + " must not be None", nameof(refusal));
            }

            var copiedChoices = choices == null ? null : new List<string>(choices).AsReadOnly();
            return new VoiceMatch(SpecGuard.Defined(source, nameof(source)), refusal, text, intentId, Copy(slots), 0f, slotId, copiedChoices);
        }

        private static IReadOnlyList<VoiceSlotValue> Copy(IReadOnlyList<VoiceSlotValue> slots)
        {
            if (slots == null || slots.Count == 0)
            {
                return _noSlots;
            }

            var copy = new List<VoiceSlotValue>(slots.Count);
            foreach (var slot in slots)
            {
                copy.Add(slot ?? throw new ArgumentException(nameof(slots) + " must not contain null", nameof(slots)));
            }

            return copy.AsReadOnly();
        }
    }
}
