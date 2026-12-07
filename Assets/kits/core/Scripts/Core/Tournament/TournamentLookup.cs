using System;

namespace GameKit.Core
{
    // 回の id が実在するかを呼ぶ側の一覧で確かめる関数の組。core は相手・味方・ステージ・品の一覧の型を知らないので、関数で受け取る。
    public sealed class TournamentLookup
    {
        public TournamentLookup(Func<string, bool> hasOpponent, Func<string, bool> hasAlly, Func<string, bool> hasStage, Func<string, bool> hasItem)
        {
            HasOpponent = hasOpponent ?? throw new ArgumentNullException(nameof(hasOpponent));
            HasAlly = hasAlly ?? throw new ArgumentNullException(nameof(hasAlly));
            HasStage = hasStage ?? throw new ArgumentNullException(nameof(hasStage));
            HasItem = hasItem ?? throw new ArgumentNullException(nameof(hasItem));
        }

        public Func<string, bool> HasOpponent { get; }

        public Func<string, bool> HasAlly { get; }

        public Func<string, bool> HasStage { get; }

        public Func<string, bool> HasItem { get; }
    }
}
