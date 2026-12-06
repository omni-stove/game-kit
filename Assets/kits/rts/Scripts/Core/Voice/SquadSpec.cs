using System;
using GameKit.Core;

namespace Rts.Core
{
    // 名前付きの班。number は Ctrl+数字で組む数字の組と同じ物にするための数字 (0〜9) で、声で呼ぶ読みは言語ごとに RtsVoiceLanguage が持つ。
    public sealed class SquadSpec
    {
        public const int MinNumber = 0;
        public const int MaxNumber = 9;

        public SquadSpec(string id, int number, string nameKey = null)
        {
            Id = SpecLists.Id(id, nameof(id));
            if (VoiceSlots.IsReserved(Id))
            {
                throw new ArgumentException(nameof(id) + " must not start with '" + VoiceSlots.ReservedMark + "', which marks the words for all squads or the last one", nameof(id));
            }

            if (number < MinNumber || number > MaxNumber)
            {
                throw new ArgumentOutOfRangeException(nameof(number), number, nameof(number) + " must be a digit key from " + MinNumber + " to " + MaxNumber);
            }

            Number = number;
            NameKey = SpecGuard.NameKey(nameKey);
        }

        public string Id { get; }

        public int Number { get; }

        public string NameKey { get; }
    }
}
