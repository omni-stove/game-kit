namespace Platformer.Core
{
    // 1 フレームぶんの入力。入力の機器から切り離すのは、テストとリプレイで同じ動きを機器無しで進めるため。
    public readonly struct InputFrame
    {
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

        // 1 フレームで刻みを何度か進めるとき、押し始めは最初の刻みにだけ渡し、同じ押下で二度跳ばないようにする。
        public InputFrame HeldOnly()
        {
            return new InputFrame(Horizontal, false, JumpHeld, false);
        }
    }
}
