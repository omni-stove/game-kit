using System.Collections.Generic;
using GameKit.Runtime;

namespace Rpg.Runtime
{
    // 効果音のキー。sounds.json の sounds の key と、SoundCatalog のクリップの Id に書く値。
    public static class SoundKeys
    {
        // フィールド
        public const string Footstep = "footstep";
        public const string Bump = "bump";
        public const string Advance = "advance";
        public const string Choose = "choose";
        public const string Chest = "chest";
        public const string Encounter = "encounter";

        // イベントの選択肢・メニュー・戦闘・タイトルの一覧
        public const string Cursor = "cursor";
        public const string Confirm = "confirm";
        public const string Cancel = "cancel";
        public const string Refuse = "refuse";
        public const string Done = "done";

        // 戦闘
        public const string Attack = "attack";
        public const string Hit = "hit";
        public const string Heal = "heal";
        public const string Defeat = "defeat";
        public const string Victory = "victory";
        public const string LevelUp = "levelUp";

        public static IReadOnlyList<string> All { get; } = new[]
        {
            Footstep, Bump, Advance, Choose, Chest, Encounter, Cursor, Confirm, Cancel, Refuse, Done, Attack, Hit, Heal, Defeat, Victory, LevelUp,
        };

        // 音を渡されていない画面 (テストや単独で置いた画面) でも進行を止めないよう、null なら鳴らさない。
        public static bool Play(SoundPlayer sounds, string key)
        {
            return sounds != null && sounds.Play(key);
        }
    }
}
