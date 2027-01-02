using System.Collections.Generic;
using GameKit.Core;

namespace Tactics.Runtime
{
    // sounds.json と feedback.json の key。消した Sounds の欄の名前にそろえ、欄に入れていたクリップをカタログの同じ Id へそのまま移せるようにする。
    public static class SoundKeys
    {
        public const string Confirm = "confirm";
        public const string Cancel = "cancel";
        public const string Cursor = "cursor";
        public const string Move = "move";
        public const string Attack = "attack";
        public const string Hit = "hit";
        public const string Killed = "killed";
        public const string TurnStarted = "turnStarted";
        public const string Won = "won";
        public const string Lost = "lost";

        public static IReadOnlyList<string> All { get; } = new[] { Confirm, Cancel, Cursor, Move, Attack, Hit, Killed, TurnStarted, Won, Lost };

        // sounds.json が読めないときに使う。行の無いキーは SoundPlayer が鳴らすたびに警告するので、クリップが無くても黙って遊べるよう全部のキーに行を置く。
        public static SoundSpec Defaults { get; } = BuildDefaults();

        private static SoundSpec BuildDefaults()
        {
            var entries = new List<SoundEntry>();
            foreach (var key in All)
            {
                entries.Add(new SoundEntry(key));
            }

            return new SoundSpec(sounds: entries);
        }
    }
}
