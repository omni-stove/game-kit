using System;

namespace GameKit.Core
{
    // 1 試合を終えたあとの進み具合と報酬。画面に出す文は持たず、文の表を引くキー (MessageKey) を返す。
    public sealed class TournamentResult
    {
        public const string AdvancedKey = "tournament.advanced";
        public const string RetryKey = "tournament.retry";
        public const string ChampionKey = "tournament.champion";

        public TournamentResult(TournamentOutcome outcome, TournamentProgress progress, string rewardItemId, bool rewardIsNew)
        {
            Outcome = SpecGuard.Defined(outcome, nameof(outcome));
            Progress = progress ?? throw new ArgumentNullException(nameof(progress));
            RewardItemId = SpecGuard.ReferenceId(rewardItemId);
            RewardIsNew = rewardIsNew && RewardItemId.Length > 0;
        }

        public TournamentOutcome Outcome { get; }

        public TournamentProgress Progress { get; }

        // 所持に足すのをここでせず呼ぶ側に任せるのは、勝ち抜き戦を所持の持ち方に縛らないため。
        public string RewardItemId { get; }

        public bool HasReward => RewardItemId.Length > 0;

        // 報酬をすでに持っていたら false。もう一度遊んだ勝ち抜き戦で、同じ品を新しく手に入れたように見せないため。
        public bool RewardIsNew { get; }

        public string MessageKey => KeyOf(Outcome);

        public static string KeyOf(TournamentOutcome outcome)
        {
            switch (outcome)
            {
                case TournamentOutcome.Advanced:
                    return AdvancedKey;
                case TournamentOutcome.Retry:
                    return RetryKey;
                case TournamentOutcome.Champion:
                    return ChampionKey;
                default:
                    throw new ArgumentOutOfRangeException(nameof(outcome), outcome, "no tournament outcome with this value");
            }
        }
    }
}
