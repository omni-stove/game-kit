using System;

namespace RailShooter.Core
{
    // 撃ち落とした数・まとめて落とした点・命中率から数える点。
    public sealed class Score
    {
        private readonly Spec _spec;

        internal Score(Spec spec)
        {
            _spec = spec ?? throw new ArgumentNullException(nameof(spec));
        }

        public int Kills { get; private set; }

        public long KillPoints { get; private set; }

        public long ChainPoints { get; private set; }

        public int ShotsFired { get; private set; }

        // 敵に当たった弾の数。倒しきらなかった当たりも数える。
        public int ShotsHit { get; private set; }

        public float HitRate => ShotsFired == 0 ? 0f : (float)ShotsHit / ShotsFired;

        // 整数で割るのは、命中率を float にしてから掛けると丸めで 1 点ずれることがあるため。
        public long AccuracyPoints => ShotsFired == 0 ? 0L : (long)_spec.AccuracyBonus * ShotsHit / ShotsFired;

        public long Total => KillPoints + ChainPoints + AccuracyPoints;

        internal void Fired()
        {
            ShotsFired++;
        }

        internal void Hit()
        {
            ShotsHit++;
        }

        internal void Killed(int points)
        {
            Kills++;
            KillPoints += points;
        }

        internal void Chained(int points)
        {
            ChainPoints += points;
        }
    }
}
