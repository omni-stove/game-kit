using System.Globalization;

namespace Action3D.Core
{
    // ログの行だけを組み立てる。画面に出す文はキットに持たせず、ゲームがイベントと状態から作る。
    public static class Log
    {
        public const string Tag = "[Action3D]";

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

        // 始めのハブと、星を取ったり体力が尽きたりして戻ったハブには扉を通らずに入るので、doorId は空になる。
        public static string StageEntered(string stageId, string doorId)
        {
            return Tag + " entered stage '" + stageId + "'" + (string.IsNullOrEmpty(doorId) ? string.Empty : " through door '" + doorId + "'");
        }

        public static string StarTaken(string stageId, string starId, bool first, int stars, int totalStars)
        {
            return Tag + " took star '" + starId + "'" + (first ? string.Empty : " again") + " in stage '" + stageId + "' ("
                + Count(stars) + " of " + Count(totalStars) + ")";
        }

        public static string DoorOpened(string stageId, string doorId, string toStageId, int starsNeeded)
        {
            return Tag + " door '" + doorId + "' in stage '" + stageId + "' to stage '" + toStageId + "' opened at " + Count(starsNeeded) + " stars";
        }

        // 敵は置いた Id で書く。同じ種類の敵が 1 つのステージに何体もいても、どれを踏んだか分かるようにするため。
        public static string EnemyStomped(string stageId, string enemyId, string kindId)
        {
            return Tag + " stomped '" + enemyId + "' (" + kindId + ") in stage '" + stageId + "'";
        }

        // チェックポイントにまだ触れていなければ checkpointId は空で、ステージの始めに戻る。
        public static string Fell(string stageId, string checkpointId)
        {
            return Tag + " fell in stage '" + stageId + "'; back at "
                + (string.IsNullOrEmpty(checkpointId) ? "the start" : "checkpoint '" + checkpointId + "'");
        }

        public static string Hurt(string sourceId, int damage, int healthLeft)
        {
            return Tag + " hurt by '" + sourceId + "' for " + Count(damage) + " (" + Count(healthLeft) + " left)";
        }

        public static string LifeLost(string stageId, int coinsDropped, int livesLeft)
        {
            return Tag + " ran out of health in stage '" + stageId + "'; dropped " + Count(coinsDropped) + " coins, " + Count(livesLeft) + " lives left";
        }

        public static string Saved(int stars)
        {
            return Tag + " saved with " + Count(stars) + " stars";
        }

        public static string SaveFailed(string message)
        {
            return Tag + " could not write the save (" + message + "); playing on, but the stars taken since the last save are not kept";
        }

        public static string SaveRejected(string message)
        {
            return Tag + " " + message + "; starting with no stars";
        }

        public static string Ended(Outcome outcome, double elapsedSeconds)
        {
            return Tag + " " + outcome + " in " + elapsedSeconds.ToString("0.00", CultureInfo.InvariantCulture) + "s";
        }

        private static string Count(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
