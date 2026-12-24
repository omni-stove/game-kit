using System.Collections.Generic;

namespace Shmup.Runtime
{
    // Resources/Shmup/feedback.json の出来事のキー。Game のイベントから選ぶのは Bootstrap なので、手触りのキーは Shmup.Core に置かない。
    public static class FeedbackKeys
    {
        public const string PlayerHit = "playerHit";
        public const string Bomb = "bomb";
        public const string EnemyKilled = "enemyKilled";
        public const string BossAppeared = "bossAppeared";
        public const string BossPhaseChanged = "bossPhaseChanged";
        public const string Won = "won";
        public const string Lost = "lost";

        public static IReadOnlyList<string> All { get; } = new[] { PlayerHit, Bomb, EnemyKilled, BossAppeared, BossPhaseChanged, Won, Lost };
    }
}
