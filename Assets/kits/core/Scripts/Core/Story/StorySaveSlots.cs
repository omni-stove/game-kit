using System;
using System.Collections.Generic;
using System.Globalization;

namespace GameKit.Core
{
    // 読み書きは ISaveStorage に任せる。Runtime では FileSaveStorage を渡し、テストではメモリの置き場を渡す。
    public sealed class StorySaveSlots
    {
        public StorySaveSlots(ISaveStorage storage, StorySaveSlotSpec spec = null)
        {
            Storage = storage ?? throw new ArgumentNullException(nameof(storage));
            Spec = spec ?? StorySaveSlotSpec.Default;
        }

        public ISaveStorage Storage { get; }

        public StorySaveSlotSpec Spec { get; }

        public int SlotCount => Spec.SlotCount;

        public bool IsValidNumber(int number)
        {
            return number >= 1 && number <= Spec.SlotCount;
        }

        public string SlotName(int number)
        {
            CheckNumber(number);
            return Spec.SlotPrefix + number.ToString(CultureInfo.InvariantCulture);
        }

        public StorySaveSlotHeader Save(int number, string chapterId, string data, DateTime savedAtUtc)
        {
            var header = new StorySaveSlotHeader(savedAtUtc, chapterId);
            Storage.Write(SlotName(number), StorySaveSlotJson.ToJson(header, data));
            return header;
        }

        public StorySaveSlot Load(int number)
        {
            if (!Storage.TryRead(SlotName(number), out var text) || text == null)
            {
                return StorySaveSlot.Empty(number);
            }

            try
            {
                var header = StorySaveSlotJson.FromJson(text, out var data);
                return StorySaveSlot.Found(number, header, data);
            }
            catch (FormatException e)
            {
                return StorySaveSlot.Corrupt(number, e.Message);
            }
        }

        // 1 から SlotCount までの番号の順
        public IReadOnlyList<StorySaveSlot> LoadAll()
        {
            var slots = new List<StorySaveSlot>(Spec.SlotCount);
            for (var number = 1; number <= Spec.SlotCount; number++)
            {
                slots.Add(Load(number));
            }

            return slots.AsReadOnly();
        }

        public void Delete(int number)
        {
            Storage.Delete(SlotName(number));
        }

        // 保存のある中で最も新しいもの。無ければ null。「続きから」に使う。
        public StorySaveSlot Latest()
        {
            StorySaveSlot latest = null;
            foreach (var slot in LoadAll())
            {
                if (slot.HasSave && (latest == null || slot.Header.SavedAtUtc > latest.Header.SavedAtUtc))
                {
                    latest = slot;
                }
            }

            return latest;
        }

        private void CheckNumber(int number)
        {
            if (!IsValidNumber(number))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(number), number, "number must be between 1 and " + Spec.SlotCount.ToString(CultureInfo.InvariantCulture));
            }
        }
    }
}
