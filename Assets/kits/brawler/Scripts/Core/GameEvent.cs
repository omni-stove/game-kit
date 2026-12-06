namespace Brawler.Core
{
    // 画面に出す文は持たず、ゲームが種類と Id から作る。Amount は種類ごとに、増えた点数・戻った体力・残りの残機のどれかを入れる。
    public readonly struct GameEvent
    {
        public const int NoNumber = -1;

        public GameEvent(GameEventKind kind, string section, string id = null, int number = NoNumber, int amount = 0, int score = 0)
        {
            Kind = kind;
            Section = section ?? string.Empty;
            Id = id ?? string.Empty;
            Number = number;
            Amount = amount;
            Score = score;
        }

        public GameEventKind Kind { get; }

        public string Section { get; }

        public string Id { get; }

        public int Number { get; }

        public int Amount { get; }

        public int Score { get; }
    }
}
