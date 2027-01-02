using System.Collections.Generic;
using RailShooter.Core;

namespace RailShooter.Runtime
{
    // Resources/RailShooter/sounds.json の出来事のキー。Game のイベントから選ぶのは Bootstrap なので、音のキーは RailShooter.Core に置かない。
    // feedback.json も同じ出来事を同じキーで書く。
    public static class SoundKeys
    {
        public const string Shot = "shot";
        public const string HomingShot = "homingShot";
        public const string Marked = "marked";
        public const string EnemyDown = "enemyDown";
        public const string EnemyShot = "enemyShot";
        public const string Deflected = "deflected";
        public const string PlayerHit = "playerHit";
        public const string Chain = "chain";
        public const string Ring = "ring";
        public const string BossAppeared = "bossAppeared";
        public const string BossPartDown = "bossPartDown";
        public const string Won = "won";
        public const string Lost = "lost";

        public static IReadOnlyList<string> All { get; } = new[]
        {
            Shot, HomingShot, Marked, EnemyDown, EnemyShot, Deflected, PlayerHit, Chain, Ring, BossAppeared, BossPartDown, Won, Lost,
        };

        public static string ForShot(GameKit.Core.ShotKind kind)
        {
            return kind == GameKit.Core.ShotKind.Homing ? HomingShot : Shot;
        }

        public static string ForOutcome(Outcome outcome)
        {
            return outcome == Outcome.Won ? Won : Lost;
        }
    }
}
