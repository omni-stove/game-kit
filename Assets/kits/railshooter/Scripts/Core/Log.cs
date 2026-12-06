using System;
using System.Globalization;

namespace RailShooter.Core
{
    // ログの行だけを組み立てる。画面に出す文はキットに持たせず、ゲームがイベントと状態から作る。
    public static class Log
    {
        public const string Tag = "[RailShooter]";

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

        public static string EnemySpawned(string enemyId, float distance)
        {
            return Tag + " '" + enemyId + "' appeared at " + distance.ToString("0.##", CultureInfo.InvariantCulture);
        }

        public static string EnemyDestroyed(string enemyId, int score)
        {
            return Tag + " '" + enemyId + "' shot down for " + Count(score, "point", "points");
        }

        public static string ChainDestroyed(int kills, int bonus)
        {
            return Tag + " lock-on shot down " + Count(kills, "enemy", "enemies") + " at once for " + Count(bonus, "bonus point", "bonus points");
        }

        public static string RingPassed(int healed, int health)
        {
            return Tag + " ring passed; healed " + healed.ToString(CultureInfo.InvariantCulture) + " to " + health.ToString(CultureInfo.InvariantCulture);
        }

        public static string BossAppeared(string bossId)
        {
            return Tag + " boss '" + bossId + "' appeared";
        }

        public static string BossPartDestroyed(string bossId, string partId, int partsLeft)
        {
            return Tag + " boss '" + bossId + "' lost part '" + partId + "'; " + Count(partsLeft, "part", "parts") + " left";
        }

        public static string Ended(Outcome outcome, float seconds, long score, float hitRate)
        {
            return Tag + " " + outcome + " in " + seconds.ToString("0.00", CultureInfo.InvariantCulture) + "s with "
                + Count(score, "point", "points") + " and " + (hitRate * 100f).ToString("0", CultureInfo.InvariantCulture) + "% of shots hit";
        }

        // game の出来事を 1 行ずつ write へ渡す。ログの出し先 (Unity の Debug.Log など) は呼ぶ側が決める。
        public static void Follow(Game game, Action<string> write)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            if (write == null)
            {
                throw new ArgumentNullException(nameof(write));
            }

            game.EnemySpawned += enemy => write(EnemySpawned(enemy.Kind.Id, enemy.Spawn.At));
            game.EnemyDestroyed += enemy => write(EnemyDestroyed(enemy.Kind.Id, enemy.Kind.Score));
            game.ChainDestroyed += chain => write(ChainDestroyed(chain.Kills, chain.Bonus));
            game.RingPassed += (_, healed) => write(RingPassed(healed, game.Ship.Health));
            game.BossAppeared += boss => write(BossAppeared(boss.Kind.Id));
            game.BossPartDestroyed += part => write(BossPartDestroyed(part.Boss.Kind.Id, part.Kind.Id, part.Boss.PartsLeft));
            game.Decided += outcome => write(Ended(outcome, game.Seconds, game.Score.Total, game.Score.HitRate));
        }

        private static string Count(long count, string one, string many)
        {
            return count.ToString(CultureInfo.InvariantCulture) + " " + (count == 1 ? one : many);
        }
    }
}
