using System.Globalization;

namespace TopDown.Core
{
    // ログの行だけを組み立てる。画面に出す文はキットに持たせず、ゲームが TopDownGame のイベントと状態から作る。
    public static class TopDownLog
    {
        public const string Tag = "[TopDown]";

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

        public static string RoomCleared(int room, string roomId, int cleared, int total)
        {
            return Tag + " room " + room.ToString(CultureInfo.InvariantCulture) + " '" + roomId + "' cleared ("
                + cleared.ToString(CultureInfo.InvariantCulture) + "/" + total.ToString(CultureInfo.InvariantCulture) + ")";
        }

        public static string Ended(TopDownOutcome outcome, double elapsedSeconds, int cleared, int total)
        {
            return Tag + " " + outcome + " in " + elapsedSeconds.ToString("0.00", CultureInfo.InvariantCulture) + "s with "
                + cleared.ToString(CultureInfo.InvariantCulture) + "/" + total.ToString(CultureInfo.InvariantCulture) + " rooms cleared";
        }
    }
}
