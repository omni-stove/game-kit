using System;

namespace Arena.Core
{
    // 組めない Loadout をどのスロットのどの id かと一緒に知らせる。ArgumentException にしないのは、JSON の読み手が引数の誤りとして
    // 項目名へ置き換えず、機体の欄のスロットへ置き換えられるようにするため。
    public sealed class LoadoutException : Exception
    {
        public LoadoutException()
        {
        }

        public LoadoutException(string message)
            : base(message)
        {
        }

        public LoadoutException(string message, Exception innerException)
            : base(message, innerException)
        {
        }

        public LoadoutException(PartSlot slot, string partId, string message, Exception innerException = null)
            : base(message, innerException)
        {
            Slot = slot;
            PartId = partId ?? string.Empty;
        }

        public PartSlot? Slot { get; }

        public string PartId { get; } = string.Empty;
    }
}
