using System.Globalization;
using GameKit.Core;

namespace Arena.Core
{
    // ログの行だけを組み立てる。画面に出す文はキットに持たせず、ゲームがイベントと状態から作る。
    public static class Log
    {
        public const string Tag = "[Arena]";

        public static string SourceMissing(string name)
        {
            return Tag + " no '" + name + "' was found; using the built-in defaults";
        }

        public static string SourceRejected(string message)
        {
            return Tag + " " + message + "; using the built-in defaults";
        }

        public static string SaveFailed(string slot, string message)
        {
            return Tag + " the owned parts could not be saved to '" + slot + "': " + message + "; the loadout is kept until the game ends";
        }

        public static string ProgressSaveFailed(string slot, string message)
        {
            return Tag + " the tournament result could not be saved to '" + slot + "': " + message + "; the result is kept until the game ends";
        }

        // セーブを開けず、最初の所持か最初の回から遊ぶとき。
        public static string SaveUnreadable(string slot, string message)
        {
            return Tag + " the save '" + slot + "' could not be read (" + message + "); starting from the beginning";
        }

        // cleared は決着の後に勝ち抜いた回の数。報酬が無ければ rewardPartId は空。
        public static string RoundDecided(TournamentOutcome outcome, int cleared, int rounds, string rewardPartId)
        {
            var line = Tag + " tournament " + outcome + ": " + cleared.ToString(CultureInfo.InvariantCulture) + "/"
                + rounds.ToString(CultureInfo.InvariantCulture) + " rounds won";
            return string.IsNullOrEmpty(rewardPartId) ? line : line + ", got '" + rewardPartId + "'";
        }

        public static string ContentRejected(string message)
        {
            return Tag + " the JSON files do not fit together (" + message + "); using the built-in defaults for all of them";
        }

        // 選んだ機体やステージの id が読んだ JSON に無く、別のものに替えて遊ぶとき。
        public static string PickMissing(string kind, string id, string fallbackId)
        {
            return Tag + " no " + kind + " '" + (id ?? string.Empty) + "' in the JSON; using '" + fallbackId + "'";
        }

        public static string NetHosting(ushort port)
        {
            return Tag + " hosting a match on port " + port.ToString(CultureInfo.InvariantCulture) + "; waiting for an opponent";
        }

        public static string NetJoining(string address, ushort port)
        {
            return Tag + " joining the match at " + address + ":" + port.ToString(CultureInfo.InvariantCulture);
        }

        public static string NetOpenFailed(string message)
        {
            return Tag + " the online match could not be opened: " + message + "; back to the loadout";
        }

        // reason は NetReasons のキー、detail は断った中身の説明。
        public static string NetRejected(string reason, string detail)
        {
            return Tag + " the opponent was turned away (" + reason + "): " + detail;
        }

        public static string NetClosed(string reason)
        {
            return Tag + " the connection to the opponent closed" + (string.IsNullOrEmpty(reason) ? string.Empty : " (" + reason + ")") + "; back to the loadout";
        }

        // 引き分けなら winner は null。
        public static string Ended(Side? winner, double elapsedSeconds)
        {
            var seconds = elapsedSeconds.ToString("0.00", CultureInfo.InvariantCulture) + "s";
            return winner.HasValue
                ? Tag + " " + winner.Value + " won after " + seconds
                : Tag + " a draw after " + seconds;
        }
    }
}
