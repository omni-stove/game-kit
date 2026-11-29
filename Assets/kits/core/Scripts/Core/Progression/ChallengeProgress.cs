using System;
using System.Globalization;

namespace GameKit.Core
{
    public sealed class ChallengeProgress
    {
        public ChallengeProgress(ChallengeAssignment assignment, int current, bool completed)
        {
            Assignment = assignment ?? throw new ArgumentNullException(nameof(assignment));
            Current = SpecGuard.NonNegative(current, nameof(current));

            // 達成した後に目標の数を上げても、達成の記録は取り消さないので、数とは別に持つ。
            Completed = completed;
        }

        public ChallengeAssignment Assignment { get; }

        public ChallengeDefinition Definition => Assignment.Definition;

        public ChallengePeriod Period => Assignment.Period;

        public string Id => Definition.Id;

        public int Current { get; }

        public int Target => Definition.Target;

        public int RewardXp => Definition.RewardXp;

        public bool Completed { get; }

        public float Fraction => Completed ? 1f : Math.Min(1f, (float)Current / Target);

        public override string ToString()
        {
            return Id + " " + Current.ToString(CultureInfo.InvariantCulture) + "/" + Target.ToString(CultureInfo.InvariantCulture)
                + " " + Period.Key + (Completed ? " completed" : string.Empty);
        }
    }
}
