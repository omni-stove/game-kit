using System.Globalization;

namespace Brawler.Core
{
    // ログの行だけを組み立てる。画面に出す文はキットに持たせず、ゲームがイベントと状態から作る。
    public static class Log
    {
        public const string Tag = "[Brawler]";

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

        public static string Line(GameEvent e)
        {
            switch (e.Kind)
            {
                case GameEventKind.SectionLocked:
                    return Tag + " locked in section '" + e.Section + "'";
                case GameEventKind.SectionCleared:
                    return Tag + " cleared section '" + e.Section + "'";
                case GameEventKind.KnockedDown:
                    return Tag + " knocked down '" + e.Id + "' #" + Number(e.Number) + " in section '" + e.Section + "'";
                case GameEventKind.Defeated:
                    return Tag + " defeated '" + e.Id + "' #" + Number(e.Number) + " in section '" + e.Section + "' for " + Number(e.Amount)
                        + " (score " + Number(e.Score) + ")";
                case GameEventKind.PropBroken:
                    return Tag + " broke a prop in section '" + e.Section + "'" + (e.Id.Length == 0 ? string.Empty : ", dropping '" + e.Id + "'");
                case GameEventKind.PickedUp:
                    return Tag + " picked up '" + e.Id + "', healing " + Number(e.Amount) + " (score " + Number(e.Score) + ")";
                case GameEventKind.LifeLost:
                    return Tag + " lost a life in section '" + e.Section + "' (" + Number(e.Amount) + " left)";
                case GameEventKind.Won:
                    return Tag + " Won with score " + Number(e.Score);
                case GameEventKind.Lost:
                    return Tag + " Lost in section '" + e.Section + "' with score " + Number(e.Score);
                default:
                    return Tag + " " + e.Kind;
            }
        }

        private static string Number(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
