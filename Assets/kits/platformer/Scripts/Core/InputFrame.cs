namespace Platformer.Core
{
    // 1 フレームぶんの入力。入力の機器から切り離すのは、テストとリプレイで同じ動きを機器無しで進めるため。
    public readonly struct InputFrame
    {
        public const int JumpPress = 1;
        public const int DashPress = 2;
        public const int AttackPress = 4;

        public static InputFrame None => default;

        // 左右は -1 から 1 に収める。スティックを倒しきらないと遅く走れるよう、-1 と 1 に丸めはしない。
        public InputFrame(float horizontal, bool jumpPressed, bool jumpHeld, bool dash, bool attack = false)
        {
            Horizontal = float.IsNaN(horizontal) ? 0f : horizontal > 1f ? 1f : horizontal < -1f ? -1f : horizontal;
            JumpPressed = jumpPressed;

            // 押したフレームは押している。機器によって押した瞬間に保持が立たないことがあり、それで可変ジャンプが即座に切れないようにする。
            JumpHeld = jumpHeld || jumpPressed;
            Dash = dash;
            Attack = attack;
        }

        public float Horizontal { get; }

        // このフレームでジャンプを押し始めた。
        public bool JumpPressed { get; }

        // ジャンプを押している。離すと上昇が弱まる。
        public bool JumpHeld { get; }

        // このフレームでダッシュを押し始めた。
        public bool Dash { get; }

        // このフレームで攻撃を押し始めた。
        public bool Attack { get; }

        // 押し始めをビットにするのは、刻みが進まなかったフレームの押下を core の ButtonLatch で次の刻みまで預けるため。押し続けは今の値を読むので入れない。
        public int Presses =>
            (JumpPressed ? JumpPress : 0)
            | (Dash ? DashPress : 0)
            | (Attack ? AttackPress : 0);

        // 押し続けと左右は今のまま、押し始めだけを presses に替える。押し始めの無い刻みでも、押しているジャンプは押したままにする。
        public InputFrame WithPresses(int presses)
        {
            return new InputFrame(
                Horizontal,
                (presses & JumpPress) != 0,
                JumpHeld,
                (presses & DashPress) != 0,
                (presses & AttackPress) != 0);
        }
    }
}
