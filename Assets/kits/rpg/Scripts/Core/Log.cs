using System.Globalization;

namespace Rpg.Core
{
    // ログの行だけを組み立てる。画面に出す文はキットに持たせず、ゲームが進行のイベントと状態から作る。
    public static class Log
    {
        public const string Tag = "[Rpg]";

        public static string ContentRejected(string message)
        {
            return Tag + " the content could not be read (" + message + "); the game cannot be played";
        }

        public static string InputMissing(string path)
        {
            return Tag + " no input actions at Resources/" + path + ".json; the game cannot be played";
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

        public static string NoFieldMap(string mapId)
        {
            return mapId.Length == 0
                ? Tag + " the game starts on no map; set start.mapId in the rules to walk the field"
                : Tag + " map '" + mapId + "' has no terrain in the field; add it to the field to walk it";
        }

        public static string MapEntered(string mapId, int x, int y)
        {
            return Tag + " entered map '" + mapId + "' at " + Cell(x, y);
        }

        public static string Encounter(string mapId, int x, int y, string troopId, int steps)
        {
            return Tag + " encounter with troop '" + troopId + "' on map '" + mapId + "' at " + Cell(x, y)
                + " after " + Number(steps) + " steps";
        }

        public static string NoBattleMode(string troopId)
        {
            return Tag + " no battle mode is registered, so the battle with troop '" + troopId + "' ends at once; back to the field";
        }

        public static string ModeChanged(ModeKind from, ModeKind to)
        {
            return Tag + " mode " + from + " -> " + to;
        }

        public static string EventStarted(string mapId, string scriptId)
        {
            return Tag + " event '" + scriptId + "' started on map '" + mapId + "'";
        }

        public static string EventEnded(string scriptId)
        {
            return Tag + " event '" + scriptId + "' ended";
        }

        public static string ChoiceNotShown(string scriptId, int count)
        {
            return Tag + " event '" + scriptId + "' shows " + Number(count)
                + " choices, which the field does not show; choosing the first (show them in the game's UI to let the player choose)";
        }

        public static string ChestOpened(string mapId, string chestId, int money)
        {
            return Tag + " opened chest '" + chestId + "' on map '" + mapId + "' (money " + Number(money) + ")";
        }

        public static string ChestNoRoom(string mapId, string chestId)
        {
            return Tag + " chest '" + chestId + "' on map '" + mapId + "' stays closed: the inventory has no room for its items";
        }

        public static string StringsRejected(string name, string error)
        {
            return Tag + " the strings '" + name + "' could not be read (" + error + "); showing the keys instead";
        }

        public static string Title()
        {
            return Tag + " title shown";
        }

        public static string NewGame(string mapId)
        {
            return Tag + " new game on map '" + mapId + "'";
        }

        public static string EventCommandRefused(string scriptId, string command, string reason)
        {
            return Tag + " event '" + scriptId + "' could not " + command + " (" + reason + "); going on with the script";
        }

        public static string Saved(int number, string mapId, int x, int y)
        {
            return Tag + " saved to slot " + Number(number) + " on map '" + mapId + "' at " + Cell(x, y);
        }

        public static string SaveRefused(int number, string reason)
        {
            return Tag + " could not save to slot " + Number(number) + ": " + reason;
        }

        public static string Loaded(int number, string mapId, int x, int y)
        {
            return Tag + " loaded slot " + Number(number) + " on map '" + mapId + "' at " + Cell(x, y);
        }

        public static string LoadRefused(int number, string reason)
        {
            return Tag + " could not load slot " + Number(number) + ": " + reason;
        }

        public static string GameOver(string troopId)
        {
            return Tag + " the party was wiped out by '" + troopId + "'; game over";
        }

        public static string Cleared(string scriptId)
        {
            return Tag + " the adventure was cleared by event '" + scriptId + "'";
        }

        private static string Cell(int x, int y)
        {
            return "(" + Number(x) + ", " + Number(y) + ")";
        }

        private static string Number(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
