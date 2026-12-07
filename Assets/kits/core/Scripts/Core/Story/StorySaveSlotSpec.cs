using System;
using System.Globalization;

namespace GameKit.Core
{
    public sealed class StorySaveSlotSpec
    {
        public const int DefaultSlotCount = 30;
        public const string DefaultSlotPrefix = "story-slot-";

        public static StorySaveSlotSpec Default { get; } = new StorySaveSlotSpec();

        public StorySaveSlotSpec(int slotCount = DefaultSlotCount, string slotPrefix = DefaultSlotPrefix)
        {
            SlotCount = SpecGuard.AtLeast(slotCount, 1, nameof(slotCount));
            if (slotPrefix == null)
            {
                throw new ArgumentNullException(nameof(slotPrefix));
            }

            // 最も大きい番号を付けても、どの OS のファイル名にも通る名前になるかで確かめる。
            // 1 番も確かめるのは、"-backup" で終わる接頭辞が小さい番号でだけ世代の名前と重なるため。
            if (!SaveSlotInfoSlots.IsValidBodySlot(slotPrefix + "1")
                || !SaveSlotInfoSlots.IsValidBodySlot(slotPrefix + SlotCount.ToString(CultureInfo.InvariantCulture)))
            {
                throw new ArgumentException(
                    "slotPrefix must be letters, digits, '_' or '-' and short enough to add the slot number: '" + slotPrefix + "'", nameof(slotPrefix));
            }

            SlotPrefix = slotPrefix;
        }

        // 番号は 1 から SlotCount まで
        public int SlotCount { get; }

        public string SlotPrefix { get; }
    }
}
