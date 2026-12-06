using System;

namespace GameKit.Core
{
    public sealed class StorySaveSlot
    {
        private StorySaveSlot(int number, StorySaveSlotStatus status, StorySaveSlotHeader header, string data, string problem)
        {
            Number = number;
            Status = status;
            Header = header;
            Data = data;
            Problem = problem;
        }

        public int Number { get; }

        public StorySaveSlotStatus Status { get; }

        public bool HasSave => Status == StorySaveSlotStatus.Found;

        // Found でなければ null
        public StorySaveSlotHeader Header { get; }

        // ゲームが保存のときに渡した JSON。Found でなければ null
        public string Data { get; }

        // Corrupt のときだけ、壊れていた理由
        public string Problem { get; }

        public static StorySaveSlot Empty(int number)
        {
            return new StorySaveSlot(number, StorySaveSlotStatus.Empty, null, null, string.Empty);
        }

        public static StorySaveSlot Found(int number, StorySaveSlotHeader header, string data)
        {
            return new StorySaveSlot(
                number,
                StorySaveSlotStatus.Found,
                header ?? throw new ArgumentNullException(nameof(header)),
                data ?? throw new ArgumentNullException(nameof(data)),
                string.Empty);
        }

        public static StorySaveSlot Corrupt(int number, string problem)
        {
            return new StorySaveSlot(number, StorySaveSlotStatus.Corrupt, null, null, problem ?? string.Empty);
        }
    }
}
