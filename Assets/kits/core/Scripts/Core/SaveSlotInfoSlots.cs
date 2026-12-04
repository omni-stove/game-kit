using System;

namespace GameKit.Core
{
    // 一覧情報のスロット名はここでだけ作る。本体の名前に使える文字を絞るのは、どの OS のファイル名でも通り、接尾辞と紛れないようにするため。
    public static class SaveSlotInfoSlots
    {
        // 本体の名前には '.' を許さないので、接尾辞で一覧情報のスロットを本体のスロットと取り違えない。
        public const string Suffix = ".info";

        public const int MaxBodySlotLength = 128;

        public static bool IsValidBodySlot(string bodySlot)
        {
            if (string.IsNullOrEmpty(bodySlot) || bodySlot.Length > MaxBodySlotLength)
            {
                return false;
            }

            foreach (var c in bodySlot)
            {
                var ok = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || c == '-';
                if (!ok)
                {
                    return false;
                }
            }

            return true;
        }

        public static string For(string bodySlot)
        {
            if (bodySlot == null)
            {
                throw new ArgumentNullException(nameof(bodySlot));
            }

            if (!IsValidBodySlot(bodySlot))
            {
                throw new ArgumentException(
                    $"slot '{bodySlot}' must be 1-{MaxBodySlotLength} characters of letters, digits, '_' or '-'",
                    nameof(bodySlot));
            }

            return bodySlot + Suffix;
        }

        public static bool IsInfoSlot(string slot)
        {
            return TryGetBodySlot(slot, out _);
        }

        public static bool TryGetBodySlot(string slot, out string bodySlot)
        {
            bodySlot = null;
            if (slot == null || !slot.EndsWith(Suffix, StringComparison.Ordinal))
            {
                return false;
            }

            var body = slot.Substring(0, slot.Length - Suffix.Length);
            if (!IsValidBodySlot(body))
            {
                return false;
            }

            bodySlot = body;
            return true;
        }
    }
}
