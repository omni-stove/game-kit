using System.Collections.Generic;

namespace Shmup.Runtime
{
    // Resources/Shmup/sounds.json の効果音のキー。Game のイベントから選ぶのは Bootstrap なので、音のキーは Shmup.Core に置かない。
    // 前の Sounds の欄の名前をそのままキーにしたのは、欄に入れていたクリップをカタログへ同じ名前で移せるようにするため。
    public static class SoundKeys
    {
        public const string PlayerHit = "playerHit";
        public const string Bomb = "bomb";
        public const string EnemyDown = "enemyDown";
        public const string BossAppeared = "bossAppeared";
        public const string PhaseChanged = "phaseChanged";
        public const string Won = "won";
        public const string Lost = "lost";

        public static IReadOnlyList<string> All { get; } = new[] { PlayerHit, Bomb, EnemyDown, BossAppeared, PhaseChanged, Won, Lost };
    }
}
