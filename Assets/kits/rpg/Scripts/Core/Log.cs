using System.Globalization;

namespace Rpg.Core
{
    // ログの行だけを組み立てる。画面に出す文はキットに持たせず、ゲームが進行のイベントと状態から作る。
    public static class Log
    {
        public const string Tag = "[Rpg]";

        public static string ContentRejected(string message)
        {
            return Tag + " the content could not be read (" + message + "); the screens cannot be played";
        }

        public static string InputMissing(string path)
        {
            return Tag + " no input actions at Resources/" + path + ".json; the screens cannot be played";
        }

        public static string InputRejected(string name, string message)
        {
            return Tag + " the input actions '" + name + "' could not be used: " + message;
        }

        public static string TroopMissing(string troopId)
        {
            return Tag + " no troop '" + troopId + "' in the troops; no battle was started";
        }

        public static string BattleRefused(string troopId, ModeSwitchResult result)
        {
            return Tag + " the battle with '" + troopId + "' could not start (" + result + ")";
        }

        public static string BattleStarted(string troopId, int enemies, int seed)
        {
            return Tag + " battle with '" + troopId + "' started (" + Number(enemies) + " enemies, seed " + Number(seed) + ")";
        }

        public static string BattleEnded(string troopId, BattleOutcome outcome, int rounds)
        {
            return Tag + " battle with '" + troopId + "' ended: " + outcome + " after " + Number(rounds) + " rounds";
        }

        public static string LeveledUp(string memberId, int level)
        {
            return Tag + " '" + memberId + "' reached level " + Number(level);
        }

        public static string ChoiceRefused(string battlerId, BattleCommand command, BattleChoiceResult result)
        {
            return Tag + " '" + battlerId + "' could not choose " + command + " (" + result + ")";
        }

        public static string MenuOpened(string shopId, string innId)
        {
            var at = shopId.Length > 0 ? " at the shop '" + shopId + "'" : innId.Length > 0 ? " at the inn '" + innId + "'" : string.Empty;
            return Tag + " menu opened" + at;
        }

        public static string MenuClosed()
        {
            return Tag + " menu closed";
        }

        public static string Equipped(string memberId, string slotId, string gearId, EquipResult result)
        {
            return Tag + " '" + memberId + "' slot '" + slotId + "' <- '" + (gearId ?? "(none)") + "': " + result;
        }

        public static string ItemUsed(string itemId, string memberId, ItemUseResult result)
        {
            return Tag + " used '" + itemId + "' on '" + (memberId ?? "(all)") + "': " + result;
        }

        public static string Bought(string itemId, TradeResult result, int money)
        {
            return Tag + " bought '" + itemId + "': " + result + " (money " + Number(money) + ")";
        }

        public static string Sold(string itemId, TradeResult result, int money)
        {
            return Tag + " sold '" + itemId + "': " + result + " (money " + Number(money) + ")";
        }

        public static string Stayed(string innId, InnResult result, int money)
        {
            return Tag + " stayed at '" + innId + "': " + result + " (money " + Number(money) + ")";
        }

        private static string Number(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
