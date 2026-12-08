using System;
using System.Collections.Generic;
using System.Globalization;

namespace GameKit.Core
{
    // スロットの一覧と見出しの読み方を受け取るのは、スロットの数や名前の付け方、見出しの置き場をゲームごとに選べるようにするため。
    // 読めなかった見出し (null) は空きとして扱う。
    public static class SaveSlotPicker
    {
        // 「続きから」は最後に保存したスロットを開くので、空きと壊れた見出しは比べる対象から外す。同じ日時なら先に並ぶほう。無ければ null。
        public static string Latest(IEnumerable<string> slotIds, Func<string, SaveSlotInfoRead> readInfo)
        {
            RequireArguments(slotIds, readInfo);
            string latest = null;
            var latestAt = DateTime.MinValue;
            foreach (var slotId in slotIds)
            {
                var read = Read(slotId, readInfo, nameof(slotIds));
                if (read.Status == SaveSlotInfoReadStatus.Read && (latest == null || read.Info.SavedAtUtc > latestAt))
                {
                    latest = slotId;
                    latestAt = read.Info.SavedAtUtc;
                }
            }

            return latest;
        }

        // 遊んだ保存を消さないよう空きを先に使い、壊れたスロットは開けないので空きとみなす。空きが無ければ最も古い保存を上書きする。
        // 同じ日時なら先に並ぶほう。スロットが 1 つも無ければ null。
        public static string ForNewGame(IEnumerable<string> slotIds, Func<string, SaveSlotInfoRead> readInfo)
        {
            RequireArguments(slotIds, readInfo);
            string oldest = null;
            var oldestAt = DateTime.MaxValue;
            foreach (var slotId in slotIds)
            {
                var read = Read(slotId, readInfo, nameof(slotIds));
                if (read.Status != SaveSlotInfoReadStatus.Read)
                {
                    return slotId;
                }

                if (oldest == null || read.Info.SavedAtUtc < oldestAt)
                {
                    oldest = slotId;
                    oldestAt = read.Info.SavedAtUtc;
                }
            }

            return oldest;
        }

        // 時間の桁を区切らないのは、100 時間を超えて遊んでも桁あふれで少なく見せないため。分は 2 桁にそろえ、秒は切り捨てる。
        public static string PlayTime(int seconds)
        {
            if (seconds < 0)
            {
                seconds = 0;
            }

            var hours = seconds / 3600;
            var minutes = seconds / 60 % 60;
            return hours.ToString(CultureInfo.InvariantCulture) + ":" + minutes.ToString("00", CultureInfo.InvariantCulture);
        }

        private static SaveSlotInfoRead Read(string slotId, Func<string, SaveSlotInfoRead> readInfo, string slotIdsName)
        {
            if (slotId == null)
            {
                throw new ArgumentException(slotIdsName + " must not contain null", slotIdsName);
            }

            return readInfo(slotId) ?? SaveSlotInfoRead.Missing;
        }

        private static void RequireArguments(IEnumerable<string> slotIds, Func<string, SaveSlotInfoRead> readInfo)
        {
            if (slotIds == null)
            {
                throw new ArgumentNullException(nameof(slotIds));
            }

            if (readInfo == null)
            {
                throw new ArgumentNullException(nameof(readInfo));
            }
        }
    }
}
