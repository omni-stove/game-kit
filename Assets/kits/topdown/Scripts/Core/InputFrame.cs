using System.Numerics;

namespace TopDown.Core
{
    // 入力の機器から切り離すのは、テストとサーバーで同じ進行を機器無しで進めるため。
    public readonly struct InputFrame
    {
        public const int DodgePress = 1;
        public const int AttackPress = 2;

        public static InputFrame None => default;

        // 長さ 1 を超える分を切り詰めるのは、斜めに倒したときだけ速く動かないようにするため。
        public InputFrame(Vector2 move, bool dodge, bool attack)
        {
            var length = move.Length();
            Move = float.IsNaN(length) || float.IsInfinity(length) ? Vector2.Zero : length > 1f ? move / length : move;
            Dodge = dodge;
            Attack = attack;
        }

        // 画面の上 (+Y) を世界の奥 (+z) とする。上から見るカメラは回らないので、カメラの向きで回し直さない。
        public Vector2 Move { get; }

        public bool Dodge { get; }

        public bool Attack { get; }

        // 押した瞬間のボタンをビットにするのは、刻みが進まなかったフレームの押下を core の ButtonLatch で次の刻みまで預けるため。
        public int Presses => (Dodge ? DodgePress : 0) | (Attack ? AttackPress : 0);

        public InputFrame WithPresses(int presses)
        {
            return new InputFrame(Move, (presses & DodgePress) != 0, (presses & AttackPress) != 0);
        }
    }
}
