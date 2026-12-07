using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 数はプロフィールにだけ持ち、ここは期間の始まりの数との差を目標と照らすだけにする。報酬の経験値は ProgressionLedger に渡し、レベルの計算を 1 か所に保つ。
    public sealed class ChallengeTracker
    {
        public ChallengeTracker(ChallengeSpec spec, ProgressionLedger ledger)
        {
            Schedule = new ChallengeSchedule(spec ?? throw new ArgumentNullException(nameof(spec)));
            Ledger = ledger ?? throw new ArgumentNullException(nameof(ledger));
        }

        public ChallengeSpec Spec => Schedule.Spec;

        public ChallengeSchedule Schedule { get; }

        public ProgressionLedger Ledger { get; }

        // 期間の終わった課題を落とし、新しく出た課題はいまのプロフィールの数から数え始める。
        public ChallengeState Refresh(ChallengeState state, PlayerProfile profile, DateTime utcNow)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            if (profile == null)
            {
                throw new ArgumentNullException(nameof(profile));
            }

            var active = Schedule.Active(utcNow);
            var entries = new ChallengeEntry[active.Count];
            var changed = state.Entries.Count != active.Count;
            for (var i = 0; i < entries.Length; i++)
            {
                var assignment = active[i];
                var kept = state.Find(assignment.Definition.Id, assignment.Period.Key);
                entries[i] = kept ?? new ChallengeEntry(
                    assignment.Definition.Id, assignment.Period.Key, AchievementTracker.CountOf(profile, assignment.Definition.Stat), false);
                changed |= !ReferenceEquals(entries[i], i < state.Entries.Count ? state.Entries[i] : null);
            }

            return changed ? new ChallengeState(entries) : state;
        }

        public IReadOnlyList<ChallengeProgress> Progress(ChallengeState state, PlayerProfile profile, DateTime utcNow)
        {
            var refreshed = Refresh(state, profile, utcNow);
            var active = Schedule.Active(utcNow);
            var progress = new ChallengeProgress[active.Count];
            for (var i = 0; i < progress.Length; i++)
            {
                var entry = refreshed.Entries[i];
                progress[i] = new ChallengeProgress(active[i], CurrentOf(entry, active[i].Definition, profile), entry.Completed);
            }

            return Array.AsReadOnly(progress);
        }

        // 足した後の数だけでは、期間が変わった直後の出来事が数え始めに含まれてしまうので、足す前の数で期間を改めてから足した後の数を照らす。
        // 達成した順を課題の並びにそろえるのは、同時に達成したものの並びを保存のたびに変えないため。
        public ChallengeUpdate Record(ChallengeState state, PlayerProfile before, PlayerProfile profile, DateTime utcNow)
        {
            if (profile == null)
            {
                throw new ArgumentNullException(nameof(profile));
            }

            var refreshed = Refresh(state, before, utcNow);
            var active = Schedule.Active(utcNow);
            var entries = new ChallengeEntry[active.Count];
            var completed = new List<ChallengeDefinition>();
            var reward = 0L;
            for (var i = 0; i < entries.Length; i++)
            {
                var entry = refreshed.Entries[i];
                var definition = active[i].Definition;
                if (!entry.Completed && CurrentOf(entry, definition, profile) >= definition.Target)
                {
                    entry = entry.WithCompleted();
                    completed.Add(definition);
                    reward += definition.RewardXp;
                }

                entries[i] = entry;
            }

            var next = completed.Count == 0 ? refreshed : new ChallengeState(entries);
            var award = Ledger.RecordReward(profile, (int)Math.Min(int.MaxValue, reward));
            return new ChallengeUpdate(next, award, completed);
        }

        // 期間の始まりより数が少ないのは、プロフィールを消したか古い保存に戻したときなので、負にせず 0 から数え直す。
        private static int CurrentOf(ChallengeEntry entry, ChallengeDefinition definition, PlayerProfile profile)
        {
            return Math.Max(0, AchievementTracker.CountOf(profile, definition.Stat) - entry.Baseline);
        }
    }

    public sealed class ChallengeUpdate
    {
        public ChallengeUpdate(ChallengeState state, ProgressionAward award, IReadOnlyList<ChallengeDefinition> completed)
        {
            State = state ?? throw new ArgumentNullException(nameof(state));
            Award = award ?? throw new ArgumentNullException(nameof(award));
            if (completed == null)
            {
                throw new ArgumentNullException(nameof(completed));
            }

            var copy = new ChallengeDefinition[completed.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                copy[i] = completed[i] ?? throw new ArgumentException("completed must not contain null", nameof(completed));
            }

            Completed = Array.AsReadOnly(copy);
        }

        public ChallengeState State { get; }

        public ProgressionAward Award { get; }

        public PlayerProfile Profile => Award.Profile;

        public IReadOnlyList<ChallengeDefinition> Completed { get; }
    }
}
