using System;
using System.Globalization;

namespace GameKit.Core
{
    // スロットへのセーブとロードを断ったときのログの行。kit ごとに違うのは頭に付ける Tag だけなので、Tag を受けて組み立てる。
    public static class StorySaveLog
    {
        public const string NoStorage = "no save storage is in use";
        public const string EmptySlot = "the slot is empty";

        public static string SaveRefused(string tag, int number, string reason)
        {
            return Checked(tag) + " could not save to slot " + number.ToString(CultureInfo.InvariantCulture) + ": " + reason;
        }

        public static string LoadRefused(string tag, int number, string reason)
        {
            return Checked(tag) + " could not load slot " + number.ToString(CultureInfo.InvariantCulture) + ": " + reason;
        }

        // 空のスロットと壊れたスロットで、読めなかった理由を分ける。
        public static string WhyNotLoaded(StorySaveSlot slot)
        {
            if (slot == null)
            {
                throw new ArgumentNullException(nameof(slot));
            }

            if (slot.HasSave)
            {
                throw new ArgumentException("the slot has a save", nameof(slot));
            }

            return slot.Status == StorySaveSlotStatus.Corrupt ? slot.Problem : EmptySlot;
        }

        private static string Checked(string tag)
        {
            return tag ?? throw new ArgumentNullException(nameof(tag));
        }
    }
}
