using System;

namespace GameKit.Core
{
    public sealed class SaveSlotInfoRead
    {
        private SaveSlotInfoRead(SaveSlotInfoReadStatus status, SaveSlotInfo info, string error)
        {
            Status = status;
            Info = info;
            Error = error;
        }

        public SaveSlotInfoReadStatus Status { get; }

        public SaveSlotInfo Info { get; }

        // ログに残すための理由で、画面に出す文ではない。
        public string Error { get; }

        public static SaveSlotInfoRead Missing { get; } = new SaveSlotInfoRead(SaveSlotInfoReadStatus.Missing, null, null);

        public static SaveSlotInfoRead Found(SaveSlotInfo info)
        {
            return new SaveSlotInfoRead(SaveSlotInfoReadStatus.Read, info ?? throw new ArgumentNullException(nameof(info)), null);
        }

        public static SaveSlotInfoRead Corrupt(string error)
        {
            if (string.IsNullOrEmpty(error))
            {
                throw new ArgumentException("error must not be empty", nameof(error));
            }

            return new SaveSlotInfoRead(SaveSlotInfoReadStatus.Corrupt, null, error);
        }
    }
}
