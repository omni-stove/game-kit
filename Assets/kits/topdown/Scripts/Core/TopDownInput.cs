using System.Numerics;

namespace TopDown.Core
{
    // 入力の機器から切り離すのは、テストとサーバーで同じ進行を機器無しで進めるため。
    public readonly struct TopDownInput
    {
        public static readonly TopDownInput None = default;

        // 長さ 1 を超える分を切り詰めるのは、斜めに倒したときだけ速く動かないようにするため。
        public TopDownInput(Vector2 move, bool dodge, bool attack)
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
    }
}
