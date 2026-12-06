using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 命令と、その枠と言い回し。枠を欠いた言い回しを書いておくと、その言い方を「枠が足りない」と断れる。
    public sealed class VoiceIntentSpec
    {
        public VoiceIntentSpec(string id, IReadOnlyList<VoiceSlotSpec> slots, IReadOnlyList<string> patterns)
        {
            Id = SpecLists.Id(id, nameof(id));
            Slots = Array.AsReadOnly(SpecLists.UniqueById(slots ?? Array.Empty<VoiceSlotSpec>(), slot => slot.Id, nameof(slots)));
            if (patterns == null)
            {
                throw new ArgumentNullException(nameof(patterns));
            }

            if (patterns.Count == 0)
            {
                throw new ArgumentException(nameof(patterns) + " of the intent '" + Id + "' must not be empty", nameof(patterns));
            }

            var list = new List<VoicePattern>(patterns.Count);
            foreach (var source in patterns)
            {
                list.Add(VoicePattern.Parse(source, Slots, nameof(patterns)));
            }

            Patterns = list.AsReadOnly();
        }

        public string Id { get; }

        public IReadOnlyList<VoiceSlotSpec> Slots { get; }

        public IReadOnlyList<VoicePattern> Patterns { get; }

        public VoiceSlotSpec FindSlot(string slotId)
        {
            return SpecLists.FindById(Slots, slot => slot.Id, slotId);
        }
    }
}
