using System.Collections.Generic;
using GameKit.Core;

namespace TopDown.Runtime
{
    // 手触りのキーを Runtime に置くのは、TopDown.Core の進行に手触りの型を入れず、Game のイベントを受けた側がキーを選ぶため。
    public static class Feedbacks
    {
        public const string AttackHit = "attackHit";
        public const string EnemyKilled = "enemyKilled";
        public const string PlayerHurt = "playerHurt";
        public const string Dodged = "dodged";
        public const string RoomCleared = "roomCleared";
        public const string DoorOpened = "doorOpened";
        public const string Won = "won";
        public const string Lost = "lost";

        public static IReadOnlyList<string> Keys { get; } = new[]
        {
            AttackHit, EnemyKilled, PlayerHurt, Dodged, RoomCleared, DoorOpened, Won, Lost,
        };

        // Resources/TopDown/feedback.json が無いときに使う。core の FeedbackSpec.Default は空で何も出さないので、キットの行をここに持つ。
        // 画面効果を持たないのは、キットの仮の見た目は画面効果を前提に作っておらず、出すかはゲームが決めるため。
        // 音は同じ出来事の手触りと 1 度に出すので、SoundKeys のキーをここに書く。扉が開く音は前から無いので足さない。
        public static FeedbackSpec Default { get; } = new FeedbackSpec(new[]
        {
            new FeedbackEntry(AttackHit, HitStopSpec.LightId, new RumblePulse(0.15f, 0.25f, 0.06f), sound: SoundKeys.EnemyHit),
            new FeedbackEntry(EnemyKilled, HitStopSpec.MediumId, new RumblePulse(0.3f, 0.4f, 0.12f), sound: SoundKeys.EnemyDown),
            new FeedbackEntry(PlayerHurt, HitStopSpec.LightId, new RumblePulse(0.4f, 0.3f, 0.15f), sound: SoundKeys.PlayerHurt),
            new FeedbackEntry(Dodged, rumble: new RumblePulse(0.1f, 0.05f, 0.05f), sound: SoundKeys.Dodge),
            new FeedbackEntry(RoomCleared, rumble: new RumblePulse(0.2f, 0.2f, 0.2f), sound: SoundKeys.RoomCleared),
            new FeedbackEntry(DoorOpened, rumble: new RumblePulse(0.15f, 0.1f, 0.15f)),
            new FeedbackEntry(Won, rumble: new RumblePulse(0.3f, 0.3f, 0.35f), sound: SoundKeys.Won),
            new FeedbackEntry(Lost, rumble: new RumblePulse(0.45f, 0.3f, 0.4f), sound: SoundKeys.Lost),
        });
    }
}
