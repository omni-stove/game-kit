using System;

namespace GameKit.Core
{
    // 本体と別のスロットに置くのは、ロード画面が一覧を出すために大きな本体を読まずに済ませ、本体の形式も変えないため。
    public static class SaveSlotInfoStore
    {
        public static void Write(ISaveStorage storage, string bodySlot, SaveSlotInfo info)
        {
            if (storage == null)
            {
                throw new ArgumentNullException(nameof(storage));
            }

            if (info == null)
            {
                throw new ArgumentNullException(nameof(info));
            }

            storage.Write(SaveSlotInfoSlots.For(bodySlot), SaveSlotInfoJson.ToJson(info));
        }

        // 壊れた一覧情報で一覧全体を出せなくしないよう、例外にせず Corrupt として返し、そのスロットの扱いを呼び出し側に任せる。
        public static SaveSlotInfoRead Read(ISaveStorage storage, string bodySlot)
        {
            if (storage == null)
            {
                throw new ArgumentNullException(nameof(storage));
            }

            if (!storage.TryRead(SaveSlotInfoSlots.For(bodySlot), out var text) || text == null)
            {
                return SaveSlotInfoRead.Missing;
            }

            try
            {
                return SaveSlotInfoRead.Found(SaveSlotInfoJson.FromJson(text));
            }
            catch (FormatException e)
            {
                return SaveSlotInfoRead.Corrupt(e.Message);
            }
        }

        public static void Delete(ISaveStorage storage, string bodySlot)
        {
            if (storage == null)
            {
                throw new ArgumentNullException(nameof(storage));
            }

            storage.Delete(SaveSlotInfoSlots.For(bodySlot));
        }
    }
}
