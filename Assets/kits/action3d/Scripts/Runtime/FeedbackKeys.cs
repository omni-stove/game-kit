using System.Collections.Generic;

namespace Action3D.Runtime
{
    // feedback.json の key に書く、Game の出来事の名前。Action3D.Core に置かないのは、進行に手触りの型と名前を持ち込まないため。
    public static class FeedbackKeys
    {
        public const string EnemyStomped = "enemyStomped";
        public const string PoundLanded = "poundLanded";
        public const string PlayerHurt = "playerHurt";
        public const string Fell = "fell";
        public const string StarTaken = "starTaken";
        public const string CoinTaken = "coinTaken";
        public const string LifeLost = "lifeLost";
        public const string Won = "won";
        public const string Lost = "lost";

        public static IReadOnlyList<string> All { get; } = new[]
        {
            EnemyStomped, PoundLanded, PlayerHurt, Fell, StarTaken, CoinTaken, LifeLost, Won, Lost,
        };
    }
}
