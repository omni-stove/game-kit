using System.Numerics;

namespace Shmup.Core
{
    // 入力の機器から切り離すのは、テストとリプレイで同じ進行を機器無しで進めるため。
    public readonly struct InputFrame
    {
        public const int BombPress = 1;

        // 切り詰めた向きの長さは丸めで 1 をわずかに超えることがあるので、記録から戻すときはこの長さまでを切り詰め済みとみなす。
        private const float _recordedLengthLimit = 1.0001f;

        public static InputFrame None => default;

        // 長さ 1 を超える分を切り詰めるのは、斜めのキーをそのまま渡されても長さを 1 にそろえるため。8 方向へのそろえは Player が遊びの値で行う。
        public InputFrame(Vector2 move, bool focus, bool shot, bool bomb)
            : this(focus, shot, bomb, Clamp(move))
        {
        }

        // 切り詰めた向きをもう一度切り詰めると、丸めの分だけビットが変わり記録と再生で進行がずれるので、そろえ済みの向きはそのまま持つ。
        private InputFrame(bool focus, bool shot, bool bomb, Vector2 clampedMove)
        {
            Move = clampedMove;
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
            return new InputFrame(Focus, Shot, (presses & BombPress) != 0, Move);
        }

        internal static InputFrame Recorded(Vector2 move, bool focus, bool shot, bool bomb)
        {
            var length = move.Length();
            return length <= _recordedLengthLimit ? new InputFrame(focus, shot, bomb, move) : new InputFrame(move, focus, shot, bomb);
        }

        private static Vector2 Clamp(Vector2 move)
        {
            var length = move.Length();
            return float.IsNaN(length) || float.IsInfinity(length) ? Vector2.Zero : length > 1f ? move / length : move;
        }
    }
}
