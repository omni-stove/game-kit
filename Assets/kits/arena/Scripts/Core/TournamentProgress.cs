using System;

namespace Arena.Core
{
    // 勝ち抜き戦のどこまで勝ったか。勝てば次の回へ進み、負ければ (引き分けも) 同じ回からやり直し、全部の回に勝てば優勝になる。
    public sealed class TournamentProgress
    {
        public TournamentProgress(Tournament tournament, int cleared = 0)
        {
            Tournament = tournament ?? throw new ArgumentNullException(nameof(tournament));
            if (cleared < 0 || cleared > tournament.Rounds.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(cleared), cleared, "must be from 0 to the number of rounds (" + tournament.Rounds.Count + ")");
            }

            Cleared = cleared;
        }

        public Tournament Tournament { get; }

        // 勝ち抜いた回の数。次に戦う回の添字でもある。
        public int Cleared { get; }

        public bool IsChampion => Cleared == Tournament.Rounds.Count;

        // 優勝したあとは戦う回が無いので null。
        public TournamentRound Current => IsChampion ? null : Tournament.Rounds[Cleared];

        public TournamentResult Win(OwnedParts owned)
        {
            if (owned == null)
            {
                throw new ArgumentNullException(nameof(owned));
            }

            var round = RequireCurrent();
            var next = new TournamentProgress(Tournament, Cleared + 1);
            var isNew = round.HasReward && !owned.Owns(round.RewardPartId);
            var after = round.HasReward ? owned.WithPart(round.RewardPartId) : owned;
            return new TournamentResult(
                next.IsChampion ? TournamentOutcome.Champion : TournamentOutcome.Advanced, next, after, round.RewardPartId, isNew);
        }

        public TournamentResult Lose(OwnedParts owned)
        {
            if (owned == null)
            {
                throw new ArgumentNullException(nameof(owned));
            }

            RequireCurrent();
            return new TournamentResult(TournamentOutcome.Retry, this, owned, string.Empty, false);
        }

        // 優勝のあとに試合の結果を足すと、どの回の結果か分からないまま進み具合が狂うので断る。もう一度遊ぶときは新しい進み具合から始める。
        private TournamentRound RequireCurrent()
        {
            return Current ?? throw new InvalidOperationException("the tournament is already won; start a new TournamentProgress to play it again");
        }
    }
}
