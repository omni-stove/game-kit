using System;

namespace GameKit.World
{
    // 秒数を受け取り既定を持たないのは、どれだけ待つかをゲームごとのデータで決めるため。
    // 残りの秒数を持ち、離れてからの経過秒数を持たないのは、跳んだ後に猶予を閉じるのを 0 にするだけで表せ、
    // 経過秒数だと跳んだかを別に持たないと跳んだ直後にもう一度地上のジャンプができてしまうため。
    public static class JumpGrace
    {
        // 接地している tick を開いているとしないのは、そこでの押下は猶予を使わずに地上のジャンプになり、AirJump も接地で回数を 0 に戻すため。
        public static bool IsOpen(bool grounded, float graceLeft)
        {
            return !grounded && graceLeft > 0f;
        }

        public static bool CanGroundJump(bool grounded, float graceLeft)
        {
            return grounded || graceLeft > 0f;
        }

        // tick の終わりの接地で進める形。跳んだかを受け取らないのは、跳んで 0 にするのが跳び方を決める呼び手で、その後に呼べば済むため。
        public static float Tick(float graceLeft, bool grounded, float graceSeconds, float deltaSeconds)
        {
            RequireNonNegative(graceLeft, nameof(graceLeft));
            RequireNonNegative(graceSeconds, nameof(graceSeconds));
            RequireNonNegative(deltaSeconds, nameof(deltaSeconds));
            if (grounded)
            {
                return graceSeconds;
            }

            return Math.Max(0f, graceLeft - deltaSeconds);
        }

        // tick の頭の接地で進める形。接地して始めた tick で離れたなら、離れたのはこの tick の途中なので、まだ減らさない。
        // 接地して終えた tick に graceSeconds へ戻すのをここでしないのは、着地を知るのが体を動かした後の呼び手で、
        // この段を通らない道 (梯子・泳ぎなど) で着地したときも同じく戻すため。
        public static float Step(float graceLeft, bool startedGrounded, bool jumpPressed, float graceSeconds, float deltaSeconds)
        {
            RequireNonNegative(graceLeft, nameof(graceLeft));
            RequireNonNegative(graceSeconds, nameof(graceSeconds));
            RequireNonNegative(deltaSeconds, nameof(deltaSeconds));
            if (jumpPressed)
            {
                return 0f;
            }

            return Tick(graceLeft, startedGrounded, graceSeconds, deltaSeconds);
        }

        private static void RequireNonNegative(float value, string paramName)
        {
            if (!(value >= 0f) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(paramName, value, paramName + " must be finite and not negative");
            }
        }
    }
}
