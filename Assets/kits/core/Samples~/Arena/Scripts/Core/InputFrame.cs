using System;
using System.Numerics;

namespace GameKit.Samples.Arena.Core
{
    // 入力の機器から切り離すのは、テストと相手の機体の思考で同じ進行を機器無しで進めるため。
    public readonly struct InputFrame
    {
        // 撃つボタンの数。撃つボタンは parts.json の撃つ枠 (fireSlots) の並びの番号で、番号のビットを立てて押したことにする。
        public const int MaxFireSlots = 8;

        public const int AllFire = (1 << MaxFireSlots) - 1;

        public static InputFrame None => default;

        // 長さ 1 を超える分を切り詰めるのは、斜めに倒したときだけ速く動かないようにするため。
        // fire は撃つ枠の番号のビット (FireBit) を重ねたもの。撃つ枠の数を超えるビットは落とす。
        public InputFrame(Vector2 move, bool jump, bool dash, int fire = 0)
        {
            var length = move.Length();
            Move = float.IsNaN(length) || float.IsInfinity(length) ? Vector2.Zero : length > 1f ? move / length : move;
            Jump = jump;
            Dash = dash;
            Fire = fire & AllFire;
        }

        // 画面の上 (+Y) をカメラの奥とする。カメラは機体の後ろから回るので、世界の向きへは進行がカメラの向きで回し直す。
        public Vector2 Move { get; }

        public bool Jump { get; }

        public bool Dash { get; }

        // 押している撃つボタンのビット。
        public int Fire { get; }

        public bool FiresAny => Fire != 0;

        public static int FireBit(int fireIndex)
        {
            if (fireIndex < 0 || fireIndex >= MaxFireSlots)
            {
                throw new ArgumentOutOfRangeException(nameof(fireIndex), fireIndex, "a fire button is numbered from 0 to " + (MaxFireSlots - 1));
            }

            return 1 << fireIndex;
        }

        public bool Fires(int fireIndex)
        {
            return fireIndex >= 0 && fireIndex < MaxFireSlots && (Fire & (1 << fireIndex)) != 0;
        }
    }
}
