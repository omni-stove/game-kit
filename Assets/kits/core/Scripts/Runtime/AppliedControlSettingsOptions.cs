using System;
using GameKit.Core;

namespace GameKit.Runtime
{
    public sealed class AppliedControlSettingsOptions
    {
        public static AppliedControlSettingsOptions Default { get; } = new AppliedControlSettingsOptions();

        // apply を Changed の購読にしないのは、Changed は Play のたびに消え、値が同じなら呼ばれないため。
        // ゲームの演出 (揺れの倍率など) はプレイヤーが作り直されても保たれるよう全体で持つので、入れるたびに必ず入れ直す。
        public AppliedControlSettingsOptions(IGameControlSettingsFormat game = null, Action<ControlSettings> apply = null)
        {
            Game = game;
            Apply = apply;
        }

        public IGameControlSettingsFormat Game { get; }

        public Action<ControlSettings> Apply { get; }
    }
}
