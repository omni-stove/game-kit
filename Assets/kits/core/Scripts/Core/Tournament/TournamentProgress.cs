using System;

namespace GameKit.Core
{
    // 勝ち抜き戦のどこまで勝ったか。勝てば次の回へ進み、負けや引き分けなら同じ回からやり直し、全部の回に勝てば優勝になる。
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

        // owns は報酬の品をすでに持っているかを返す。報酬の無い回でも null を断るのは、呼ぶ側が回によって渡し忘れるのを早く見つけるため。
        public TournamentResult Win(Func<string, bool> owns)
        {
            if (owns == null)
            {
                throw new ArgumentNullException(nameof(owns));
            }

            var round = RequireCurrent();
            var next = new TournamentProgress(Tournament, Cleared + 1);
            var isNew = round.HasReward && !owns(round.RewardItemId);
            return new TournamentResult(next.IsChampion ? TournamentOutcome.Champion : TournamentOutcome.Advanced, next, round.RewardItemId, isNew);
        }

        public TournamentResult Lose()
        {
            RequireCurrent();
            return new TournamentResult(TournamentOutcome.Retry, this, null, false);
        }

        // 引き分けは勝ちに数えないので、負けと同じく同じ回をやり直す。
        public TournamentResult Draw()
        {
            return Lose();
        }

        // 優勝のあとに試合の結果を足すと、どの回の結果か分からないまま進み具合が狂うので断る。もう一度遊ぶときは新しい進み具合から始める。
        private TournamentRound RequireCurrent()
        {
            return Current ?? throw new InvalidOperationException("the tournament is already won; start a new TournamentProgress to play it again");
        }
    }
}
