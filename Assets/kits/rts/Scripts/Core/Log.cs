using System.Globalization;

namespace Rts.Core
{
    // ログの行だけを組み立てる。画面に出す文はキットに持たせず、ゲームがイベントと状態から作る。
    // JSON を既定値に戻したときの行は、Tag を渡して GameKit.Core の ContentLog で組み立てる。
    public static class Log
    {
        public const string Tag = "[Rts]";

        public static string FactionDefeated(int tick, string factionId)
        {
            return Tag + " tick " + tick.ToString(CultureInfo.InvariantCulture) + " faction '" + factionId + "' was defeated";
        }

        // 勝者が null なら、残った陣営が同じ刻みで全部負けた引き分け。
        public static string Ended(int tick, string winnerId)
        {
            return Tag + " tick " + tick.ToString(CultureInfo.InvariantCulture)
                + (winnerId == null ? " the match ended in a draw" : " faction '" + winnerId + "' won");
        }
    }
}
