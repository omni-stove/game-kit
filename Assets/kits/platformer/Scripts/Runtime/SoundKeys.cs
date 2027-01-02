using System.Collections.Generic;

namespace Platformer.Runtime
{
    // Resources/Platformer/sounds.json の key で、SoundCatalog のクリップの Id にもなる。Platformer.Core に置かないのは、進行に音の名前を持ち込まないため。
    // feedback.json に行のある出来事は、その行の sound から鳴らす。行の無い出来事 (振るだけの攻撃・敵の弾・部屋に入る) だけを Bootstrap が直に鳴らす。
    public static class SoundKeys
    {
        public const string Attack = "attack";
        public const string PlayerHurt = "playerHurt";
        public const string EnemyHit = "enemyHit";
        public const string EnemyDown = "enemyDown";
        public const string EnemyShot = "enemyShot";
        public const string AbilityGained = "abilityGained";
        public const string Saved = "saved";
        public const string RoomEntered = "roomEntered";
        public const string Won = "won";
        public const string Lost = "lost";

        public static IReadOnlyList<string> All { get; } = new[]
        {
            Attack, PlayerHurt, EnemyHit, EnemyDown, EnemyShot, AbilityGained, Saved, RoomEntered, Won, Lost,
        };

        // feedback.json の行が鳴らすキットの既定の音。Bootstrap がここから引かず JSON の sound から鳴らすのは、ゲームが手触りの行ごとに音を替えられるようにするため。
        public static IReadOnlyDictionary<string, string> ByFeedback { get; } = new Dictionary<string, string>
        {
            { FeedbackKeys.PlayerHurt, PlayerHurt },
            { FeedbackKeys.AttackHit, EnemyHit },
            { FeedbackKeys.EnemyKilled, EnemyDown },
            { FeedbackKeys.AbilityGained, AbilityGained },
            { FeedbackKeys.Saved, Saved },
            { FeedbackKeys.Won, Won },
            { FeedbackKeys.Lost, Lost },
        };
    }
}
