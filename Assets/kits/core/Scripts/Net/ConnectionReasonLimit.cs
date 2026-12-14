using System;
using System.Globalization;

namespace GameKit.Net
{
    internal static class ConnectionReasonLimit
    {
        // 書くときではなく作るときに断るのは、上限の誤りを最初の切断まで気付けないままにしないため。
        public static int Check(int maxReasonBytes, string name)
        {
            if (maxReasonBytes < 1 || maxReasonBytes > MessageWriter.MaxStringBytes)
            {
                throw new ArgumentOutOfRangeException(
                    name,
                    maxReasonBytes,
                    "the reason limit must be 1-" + MessageWriter.MaxStringBytes.ToString(CultureInfo.InvariantCulture) + " bytes");
            }

            return maxReasonBytes;
        }
    }
}
