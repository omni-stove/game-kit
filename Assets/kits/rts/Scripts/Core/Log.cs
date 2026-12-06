using System.Globalization;

namespace Rts.Core
{
    // ログの行だけを組み立てる。画面に出す文はキットに持たせず、ゲームがイベントと状態から作る。
    public static class Log
    {
        public const string Tag = "[Rts]";

        public static string SourceMissing(string name)
        {
            return Tag + " no '" + name + "' was found; using the built-in defaults";
        }

        public static string SourceRejected(string message)
        {
            return Tag + " " + message + "; using the built-in defaults";
        }

        public static string ContentRejected(string message)
        {
            return Tag + " the JSON files do not fit together (" + message + "); using the built-in defaults for all of them";
        }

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
