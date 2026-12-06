using System.Globalization;

namespace Shmup.Core
{
    // ログの行だけを組み立てる。画面に出す文はキットに持たせず、ゲームがイベントと状態から作る。
    public static class Log
    {
        public const string Tag = "[Shmup]";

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

        public static string Started(int spawnCount, string bossId)
        {
            return Tag + " started; " + Count(spawnCount, "enemy", "enemies") + " before boss '" + bossId + "'";
        }

        public static string BulletsDropped(int dropped, int capacity)
        {
            return Tag + " " + Count(dropped, "bullet was", "bullets were") + " not fired because the enemy bullets were at their capacity of "
                + capacity.ToString(CultureInfo.InvariantCulture) + "; raise enemyBulletCapacity in tuning.json";
        }

        public static string PlayerHit(int livesLeft)
        {
            return Tag + " hit; " + Count(livesLeft, "life", "lives") + " left";
        }

        public static string Bombed(int bombsLeft)
        {
            return Tag + " bomb; " + Count(bombsLeft, "bomb", "bombs") + " left";
        }

        public static string EnemyKilled(string enemyId, int score)
        {
            return Tag + " '" + enemyId + "' killed for " + Count(score, "point", "points");
        }

        public static string BossAppeared(string enemyId)
        {
            return Tag + " boss '" + enemyId + "' appeared";
        }

        // 段の番号は 0 から数えて受け取り、行には 1 から数えて出す。ログを読む人は段を 1 段目から数えるため。
        public static string PhaseChanged(string enemyId, int phase, int phaseCount, bool timedOut)
        {
            return Tag + " '" + enemyId + "' phase " + (phase + 1).ToString(CultureInfo.InvariantCulture) + "/" + phaseCount.ToString(CultureInfo.InvariantCulture)
                + (timedOut ? " after the time ran out" : " after the last one was broken");
        }

        public static string BossEscaped(string enemyId)
        {
            return Tag + " boss '" + enemyId + "' escaped when its last phase ran out of time";
        }

        public static string Ended(Outcome outcome, double elapsedSeconds, long score)
        {
            return Tag + " " + outcome + " in " + elapsedSeconds.ToString("0.00", CultureInfo.InvariantCulture) + "s with "
                + score.ToString(CultureInfo.InvariantCulture) + " points";
        }

        private static string Count(long count, string one, string many)
        {
            return count.ToString(CultureInfo.InvariantCulture) + " " + (count == 1 ? one : many);
        }
    }
}
