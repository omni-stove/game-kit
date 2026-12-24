using System.Globalization;

namespace Platformer.Core
{
    // ログの行だけを組み立てる。画面に出す文はキットに持たせず、ゲームがイベントと状態から作る。
    public static class Log
    {
        public const string Tag = "[Platformer]";

        // 始まりの部屋と、セーブから戻った部屋には出口を通らずに入るので、exitId は空になる。
        public static string RoomEntered(string roomId, string exitId)
        {
            return Tag + " entered room '" + roomId + "'" + (string.IsNullOrEmpty(exitId) ? string.Empty : " through exit '" + exitId + "'");
        }

        public static string AbilityGained(string abilityId, string pickupId)
        {
            return Tag + " gained ability '" + abilityId + "' from pickup '" + pickupId + "'";
        }

        public static string Saved(string roomId, string savePointId)
        {
            return Tag + " saved at '" + savePointId + "' in room '" + roomId + "'";
        }

        public static string SaveFailed(string message)
        {
            return Tag + " could not write the save (" + message + "); playing on, and a loss returns to the last save that was written";
        }

        public static string SaveFolderUnavailable(string message)
        {
            return Tag + " the save folder could not be used (" + message + "); the save is kept only until the game is closed";
        }

        public static string SaveRejected(string message)
        {
            return Tag + " " + message + "; starting over from the beginning";
        }

        public static string Continued(string roomId, string savePointId)
        {
            return Tag + " continued from '" + savePointId + "' in room '" + roomId + "'";
        }

        public static string StartedOver(string roomId)
        {
            return Tag + " no save to continue from; starting over in room '" + roomId + "'";
        }

        public static string Hurt(string sourceId, int damage, int healthLeft)
        {
            return Tag + " hurt by '" + sourceId + "' for " + damage.ToString(CultureInfo.InvariantCulture) + " ("
                + healthLeft.ToString(CultureInfo.InvariantCulture) + " left)";
        }

        // 敵は部屋の中の置いた順 (index) で数える。同じ種類の敵が 1 つの部屋に何体もいても、どれを倒したか分かるようにするため。
        public static string EnemyKilled(string roomId, string enemyId, int index)
        {
            return Tag + " defeated '" + enemyId + "' #" + index.ToString(CultureInfo.InvariantCulture) + " in room '" + roomId + "'";
        }

        public static string NoInputActions(string path)
        {
            return Tag + " no input actions at " + path + "; the game cannot be played";
        }

        public static string InputActionsRejected(string name, string message)
        {
            return Tag + " the input actions '" + name + "' could not be used: " + message;
        }

        public static string Fell(string roomId)
        {
            return Tag + " fell out of room '" + roomId + "'";
        }

        public static string Ended(Outcome outcome, double elapsedSeconds)
        {
            return Tag + " " + outcome + " in " + elapsedSeconds.ToString("0.00", CultureInfo.InvariantCulture) + "s";
        }

        public static string GhostLoaded(int steps, float seconds)
        {
            return Tag + " ghost loaded: the fastest run took " + Steps(steps, seconds);
        }

        public static string GhostSaved(int steps, float seconds)
        {
            return Tag + " ghost kept: a new fastest run of " + Steps(steps, seconds);
        }

        public static string GhostKeptFaster(int steps, int bestSteps)
        {
            return Tag + " ghost unchanged: this run took " + steps.ToString(CultureInfo.InvariantCulture) + " steps and the kept one "
                + bestSteps.ToString(CultureInfo.InvariantCulture);
        }

        public static string GhostDiscarded()
        {
            return Tag + " this run is not kept as a ghost: it continued from a save it did not write, which its inputs alone cannot replay";
        }

        public static string GhostSaveFailed(string message)
        {
            return Tag + " could not write the ghost (" + message + "); it is kept only until the game is closed";
        }

        public static string GhostUnreadable(string message)
        {
            return Tag + " the ghost could not be read (" + message + "); playing without one";
        }

        public static string GhostOutdated(string status)
        {
            return Tag + " the kept ghost was recorded for other data (" + status + "); playing without one";
        }

        public static string GhostMismatch(string expected, string actual)
        {
            return Tag + " the ghost ended in another state than it was recorded in (recorded " + expected + ", replayed " + actual + ")";
        }

        private static string Steps(int steps, float seconds)
        {
            return steps.ToString(CultureInfo.InvariantCulture) + " steps (" + seconds.ToString("0.00", CultureInfo.InvariantCulture) + "s)";
        }
    }
}
