using System.Globalization;
using GameKit.Navigation;

namespace Tactics.Core
{
    // ログの行だけを組み立てる。画面に出す文はキットに持たせず、ゲームが進行のイベントと状態から作る。
    public static class Log
    {
        public const string Tag = "[Tactics]";

        public static string TurnStarted(int turn, Faction team)
        {
            return Tag + " turn " + turn.ToString(CultureInfo.InvariantCulture) + " " + team + " phase";
        }

        public static string UnitDefeated(int turn, Faction team, string unitId, Cell cell)
        {
            return Tag + " turn " + turn.ToString(CultureInfo.InvariantCulture) + " " + team + " '" + unitId + "' defeated at " + cell;
        }

        public static string Ended(int turn, Faction winner, bool turnLimitReached)
        {
            return Tag + " " + winner + " won on turn " + turn.ToString(CultureInfo.InvariantCulture)
                + (turnLimitReached ? " (the turn limit was reached)" : string.Empty);
        }
    }
}
