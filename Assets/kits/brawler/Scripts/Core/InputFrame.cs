using System;

namespace Brawler.Core
{
    // ボタンはそのフレームに押したかを持つ (押し続けで技が出続けないよう、押した瞬間を呼ぶ側が拾う)。走りだけは押している間を持つ。
    public readonly struct InputFrame
    {
        public InputFrame(float moveX, float moveZ, bool run = false, bool jump = false, bool attack = false, bool grab = false, bool special = false)
        {
            MoveX = Axis(moveX);
            MoveZ = Axis(moveZ);
            Run = run;
            Jump = jump;
            Attack = attack;
            Grab = grab;
            Special = special;
        }

        public static InputFrame None => default;

        public float MoveX { get; }

        public float MoveZ { get; }

        public bool Run { get; }

        public bool Jump { get; }

        public bool Attack { get; }

        public bool Grab { get; }

        public bool Special { get; }

        // 刻みが進まなかったフレームに押したボタンを落とさないよう、次の刻みまで押した印を残す。傾きと走りは今の状態に替える。
        public InputFrame Latch(InputFrame now)
        {
            return new InputFrame(now.MoveX, now.MoveZ, now.Run, Jump || now.Jump, Attack || now.Attack, Grab || now.Grab, Special || now.Special);
        }

        // 1 回の刻みで使った押した印を消し、同じ押下で技が 2 度出ないようにする。
        public InputFrame Consumed()
        {
            return new InputFrame(MoveX, MoveZ, Run);
        }

        // 傾けた量が NaN でも、立ち止まると読んで位置を壊さない。
        private static float Axis(float value)
        {
            return float.IsNaN(value) ? 0f : Math.Min(Math.Max(value, -1f), 1f);
        }
    }
}
