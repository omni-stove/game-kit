using System;

namespace Brawler.Core
{
    // ボタンはそのフレームに押したかを持つ (押し続けで技が出続けないよう、押した瞬間を呼ぶ側が拾う)。走りだけは押している間を持つ。
    public readonly struct InputFrame
    {
        public const int JumpPress = 1;
        public const int AttackPress = 2;
        public const int GrabPress = 4;
        public const int SpecialPress = 8;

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

        // 押した瞬間のボタンをビットにするのは、刻みが進まなかったフレームの押下を core の ButtonLatch で次の刻みまで預けるため。走りは押している間なので入れない。
        public int Presses =>
            (Jump ? JumpPress : 0)
            | (Attack ? AttackPress : 0)
            | (Grab ? GrabPress : 0)
            | (Special ? SpecialPress : 0);

        public InputFrame WithPresses(int presses)
        {
            return new InputFrame(
                MoveX,
                MoveZ,
                Run,
                (presses & JumpPress) != 0,
                (presses & AttackPress) != 0,
                (presses & GrabPress) != 0,
                (presses & SpecialPress) != 0);
        }

        // 傾けた量が NaN でも、立ち止まると読んで位置を壊さない。
        private static float Axis(float value)
        {
            return float.IsNaN(value) ? 0f : Math.Min(Math.Max(value, -1f), 1f);
        }
    }
}
