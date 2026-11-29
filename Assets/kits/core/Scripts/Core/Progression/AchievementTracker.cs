using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 数はプロフィールにだけ持ち、ここは条件と照らすだけにする。数を 2 か所に持つと、保存と画面の数が食い違うため。
    public sealed class AchievementTracker
    {
        public AchievementTracker(AchievementSpec spec)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
        }

        public AchievementSpec Spec { get; }

        public static int CountOf(PlayerProfile profile, string stat)
        {
            if (profile == null)
            {
                throw new ArgumentNullException(nameof(profile));
            }

            return profile.CountOf(stat);
        }

        // 1 回の出来事 (頭への近接のキルなど) が数える統計をまとめて 1 ずつ足す。どの出来事がどの統計に当たるかはジャンルの記録係が決める。
        // キル・試合のようにプロフィールが項目として持つ数は ProgressionLedger が経験値と一緒に数えるので、渡すと断る。
        public static PlayerProfile RecordStats(PlayerProfile profile, IReadOnlyList<string> stats)
        {
            if (profile == null)
            {
                throw new ArgumentNullException(nameof(profile));
            }

            if (stats == null)
            {
                throw new ArgumentNullException(nameof(stats));
            }

            var next = profile;
            var counted = new HashSet<string>(StringComparer.Ordinal);
            foreach (var stat in stats)
            {
                var id = PlayerStat.Require(stat, nameof(stats));

                // 同じ Id が 2 度並んでも、1 回の出来事を 2 度数えない。
                if (counted.Add(id))
                {
                    next = next.WithCount(id, Saturated(next.CountOf(id), 1));
                }
            }

            return next;
        }

        public static PlayerProfile RecordPlayTime(PlayerProfile profile, double seconds)
        {
            if (profile == null)
            {
                throw new ArgumentNullException(nameof(profile));
            }

            if (!(seconds >= 0d) || double.IsInfinity(seconds))
            {
                throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "seconds must not be negative and must be finite");
            }

            var whole = (long)Math.Floor(seconds);
            if (whole == 0)
            {
                return profile;
            }

            var total = (int)Math.Min(int.MaxValue, profile.PlaySeconds + whole);
            return profile.WithPlaySeconds(total);
        }

        // 解けた順を定義の並びにそろえるのは、同時に解けたものの並びを保存のたびに変えないため。
        public PlayerProfile Unlock(PlayerProfile profile, List<AchievementDefinition> unlocked)
        {
            if (profile == null)
            {
                throw new ArgumentNullException(nameof(profile));
            }

            if (unlocked == null)
            {
                throw new ArgumentNullException(nameof(unlocked));
            }

            var next = profile;
            foreach (var achievement in Spec.Achievements)
            {
                if (next.HasAchievement(achievement.Id) || CountOf(next, achievement.Stat) < achievement.Target)
                {
                    continue;
                }

                next = next.WithAchievement(achievement.Id);
                unlocked.Add(achievement);
            }

            return next;
        }

        // 定義から外れた解いた記録は保存に残したまま、ここでは今の定義の分だけを返す。
        public IReadOnlyList<AchievementProgress> Progress(PlayerProfile profile)
        {
            if (profile == null)
            {
                throw new ArgumentNullException(nameof(profile));
            }

            var progress = new AchievementProgress[Spec.Achievements.Count];
            for (var i = 0; i < progress.Length; i++)
            {
                var achievement = Spec.Achievements[i];
                progress[i] = new AchievementProgress(
                    achievement.Id, CountOf(profile, achievement.Stat), achievement.Target, profile.HasAchievement(achievement.Id));
            }

            return Array.AsReadOnly(progress);
        }

        // 長く遊び続けても数が負に回り込んでプロフィールが壊れないよう、int の上限で止める。
        private static int Saturated(int value, int add)
        {
            return (int)Math.Min(int.MaxValue, (long)value + add);
        }
    }
}
