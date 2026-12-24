using System.Collections.Generic;

namespace Platformer.Runtime
{
    // Resources/Platformer/feedback.json の key。Platformer.Core に置かないのは、進行に手触りの名前を持ち込まないため。
    public static class FeedbackKeys
    {
        public const string PlayerHurt = "playerHurt";
        public const string AttackHit = "attackHit";
        public const string EnemyKilled = "enemyKilled";
        public const string AbilityGained = "abilityGained";
        public const string Saved = "saved";
        public const string Won = "won";
        public const string Lost = "lost";

        public static IReadOnlyList<string> All { get; } = new[] { PlayerHurt, AttackHit, EnemyKilled, AbilityGained, Saved, Won, Lost };
    }
}
