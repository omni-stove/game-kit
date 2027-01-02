using System.Collections.Generic;
using GameKit.Core;

namespace TopDown.Runtime
{
    // 効果音のキーを Runtime に置くのは、TopDown.Core の進行に音の型を入れず、Game のイベントを受けた側がキーを選ぶため。
    // キーは前の Sounds の欄の名前にそろえ、カタログに入れるクリップの Id もこのキーにする。
    public static class SoundKeys
    {
        public const string Swing = "swing";
        public const string Dodge = "dodge";
        public const string EnemyHit = "enemyHit";
        public const string EnemyDown = "enemyDown";
        public const string EnemyWindup = "enemyWindup";
        public const string PlayerHurt = "playerHurt";
        public const string RoomCleared = "roomCleared";
        public const string Won = "won";
        public const string Lost = "lost";

        public const int DefaultMaxVoices = 16;

        public static IReadOnlyList<string> Keys { get; } = new[]
        {
            Swing, Dodge, EnemyHit, EnemyDown, EnemyWindup, PlayerHurt, RoomCleared, Won, Lost,
        };

        // Resources/TopDown/sounds.json が無いときに使う。core の SoundSpec.Default は空で、カタログに無いキーを鳴らすたびに警告が出るので、キットの行をここに持つ。
        // 続けて出る音 (振り・当たり・構え・被弾) は、重なって割れないよう間隔と同時に鳴る数を控えめに絞る。
        public static SoundSpec Default { get; } = new SoundSpec(DefaultMaxVoices, new[]
        {
            new SoundEntry(Swing, volume: 0.8f, pitchJitter: 0.05f, maxVoices: 2, minIntervalSeconds: 0.05f),
            new SoundEntry(Dodge, volume: 0.7f, pitchJitter: 0.05f, maxVoices: 1, minIntervalSeconds: 0.05f),
            new SoundEntry(EnemyHit, volume: 0.9f, volumeJitter: 0.1f, pitchJitter: 0.08f, maxVoices: 4, minIntervalSeconds: 0.03f),
            new SoundEntry(EnemyDown, maxVoices: 3, minIntervalSeconds: 0.05f, priority: 1),
            new SoundEntry(EnemyWindup, volume: 0.6f, pitchJitter: 0.05f, maxVoices: 3, minIntervalSeconds: 0.08f),
            new SoundEntry(PlayerHurt, maxVoices: 2, minIntervalSeconds: 0.1f, priority: 2),
            new SoundEntry(RoomCleared, priority: 3),
            new SoundEntry(Won, priority: 4),
            new SoundEntry(Lost, priority: 4),
        });
    }
}
