using System;

namespace GameKit.World
{
    // 秒数を受け取り既定を持たないのは、どれだけ覚えておくかをゲームごとのデータで決めるため。
    public static class JumpBuffer
    {
        public static bool Wants(bool jumpPressed, float bufferLeft)
        {
            return jumpPressed || bufferLeft > 0f;
        }

        // 跳べなかった押下を tick の終わりで覚えるのは、同じ tick の中で跳べたかを呼び手が決めた後でないと、跳んだ押下まで次に持ち越すため。
        public static float Step(float bufferLeft, bool jumpPressed, bool jumped, float bufferSeconds, float deltaSeconds)
        {
            RequireNonNegative(bufferLeft, nameof(bufferLeft));
            RequireNonNegative(bufferSeconds, nameof(bufferSeconds));
            RequireNonNegative(deltaSeconds, nameof(deltaSeconds));
            if (jumped)
            {
                return 0f;
            }

            if (jumpPressed)
            {
                return bufferSeconds;
            }

            return Math.Max(0f, bufferLeft - deltaSeconds);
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
