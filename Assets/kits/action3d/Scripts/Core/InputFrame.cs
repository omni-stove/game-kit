using System;
using System.Numerics;

namespace Action3D.Core
{
    // 1 フレームぶんの入力。入力の機器から切り離すのは、テストとリプレイで同じ動きを機器無しで進めるため。
    public readonly struct InputFrame
    {
        public static InputFrame None => default;

        // move は X が右、Y が前の、カメラから見た向き。長さは 1 に収める。スティックを倒しきらないと遅く走れるよう、長さを 1 に揃えはしない。
        // cameraYaw はカメラの水平の向きで、上から見て +Z から時計回りの度。
        public InputFrame(Vector2 move, float cameraYaw, bool jumpPressed, bool jumpHeld, bool poundPressed = false)
        {
            if (float.IsNaN(move.X) || float.IsNaN(move.Y) || float.IsInfinity(move.X) || float.IsInfinity(move.Y))
            {
                move = Vector2.Zero;
            }

            var length = move.Length();
            Move = length > 1f ? move / length : move;
            CameraYaw = float.IsNaN(cameraYaw) || float.IsInfinity(cameraYaw) ? 0f : cameraYaw;
            JumpPressed = jumpPressed;

            // 押したフレームは押している。機器によって押した瞬間に保持が立たないことがあり、それで可変ジャンプが即座に切れないようにする。
            JumpHeld = jumpHeld || jumpPressed;
            PoundPressed = poundPressed;
        }

        public Vector2 Move { get; }

        public float CameraYaw { get; }

        // このフレームでジャンプを押し始めた。
        public bool JumpPressed { get; }

        // ジャンプを押している。離すと上昇が弱まる。
        public bool JumpHeld { get; }

        // このフレームで踏みつけを押し始めた。
        public bool PoundPressed { get; }

        // 移動の入力をカメラの水平の向きで回した、ワールドの水平の向きと長さ (Y は 0)。
        public Vector3 WorldMove
        {
            get
            {
                var radians = CameraYaw * (Math.PI / 180.0);
                var sin = (float)Math.Sin(radians);
                var cos = (float)Math.Cos(radians);
                var right = new Vector3(cos, 0f, -sin);
                var forward = new Vector3(sin, 0f, cos);
                return (right * Move.X) + (forward * Move.Y);
            }
        }

        // 1 フレームで刻みを何度か進めるとき、押し始めは最初の刻みにだけ渡し、同じ押下で二度跳ばないようにする。
        public InputFrame HeldOnly()
        {
            return new InputFrame(Move, CameraYaw, false, JumpHeld);
        }

        public InputFrame WithPresses(bool jumpPressed, bool poundPressed)
        {
            return new InputFrame(Move, CameraYaw, jumpPressed, JumpHeld, poundPressed);
        }
    }
}
