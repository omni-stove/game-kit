using System.Numerics;

namespace Shmup.Core
{
    // 入力の機器から切り離すのは、テストとリプレイで同じ進行を機器無しで進めるため。
    public readonly struct InputFrame
    {
        public const int BombPress = 1;

        public static InputFrame None => default;

        // 長さ 1 を超える分を切り詰めるのは、斜めのキーをそのまま渡されても長さを 1 にそろえるため。8 方向へのそろえは Player が遊びの値で行う。
        public InputFrame(Vector2 move, bool focus, bool shot, bool bomb)
        {
            var length = move.Length();
            Move = float.IsNaN(length) || float.IsInfinity(length) ? Vector2.Zero : length > 1f ? move / length : move;
            Focus = focus;
            Shot = shot;
            Bomb = bomb;
        }

        // 画面の上を +Y とする。
        public Vector2 Move { get; }

        public bool Focus { get; }

        public bool Shot { get; }

        // 押したフレームだけ true にする。押し続けで続けて撃たないよう、押した瞬間を機器の側で取らせるため。
        public bool Bomb { get; }

        // 押した瞬間のボタンをビットにするのは、刻みが進まなかったフレームの押下を core の FrameClock で次の刻みまで預けるため。
        public int Presses => Bomb ? BombPress : 0;

        public InputFrame WithPresses(int presses)
        {
            return new InputFrame(Move, Focus, Shot, (presses & BombPress) != 0);
        }
    }
}
