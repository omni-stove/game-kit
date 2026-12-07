using System;

namespace Arena.Core
{
    // 1 試合を終えたあとの進み具合と所持。画面に出す文は持たず、文の表を引くキー (MessageKey) を返す。
    public sealed class TournamentResult
    {
        public const string AdvancedKey = "arena.tournament.advanced";
        public const string RetryKey = "arena.tournament.retry";
        public const string ChampionKey = "arena.tournament.champion";

        public TournamentResult(TournamentOutcome outcome, TournamentProgress progress, Holdings owned, string rewardPartId, bool rewardIsNew)
        {
            Outcome = outcome;
            Progress = progress ?? throw new ArgumentNullException(nameof(progress));
            Owned = owned ?? throw new ArgumentNullException(nameof(owned));
            RewardPartId = rewardPartId ?? string.Empty;
            RewardIsNew = rewardIsNew && RewardPartId.Length > 0;
        }

        public TournamentOutcome Outcome { get; }

        // 次に戦う回まで進んだ (負けたなら同じ回のままの) 進み具合。
        public TournamentProgress Progress { get; }

        // 報酬を枠に着けていないパーツへ足した所持。報酬が無ければ渡した所持のまま。
        public Holdings Owned { get; }

        // 勝って手に入れた回の報酬。負けたときと報酬の無い回では空。
        public string RewardPartId { get; }

        // 報酬をすでに持っていたら false。もう一度遊んだ勝ち抜き戦で、同じパーツを新しく手に入れたように見せないため。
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
