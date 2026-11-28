using System.Numerics;

namespace GameKit.Samples.Minimal
{
    // 入力の機器から切り離すのは、テストとサーバーで同じ進行を機器無しで進めるため。
    public readonly struct MinimalInput
    {
        public static readonly MinimalInput None = default;

        // 長さ 1 を超える分を切り詰めるのは、斜めに倒したときだけ速く動かないようにするため。
        public MinimalInput(Vector2 move, bool jump, bool attack)
        {
            var length = move.Length();
            Move = float.IsNaN(length) || float.IsInfinity(length) ? Vector2.Zero : length > 1f ? move / length : move;
            Jump = jump;
            Attack = attack;
        }

        public Vector2 Move { get; }

        public bool Jump { get; }

        public bool Attack { get; }
    }
}
