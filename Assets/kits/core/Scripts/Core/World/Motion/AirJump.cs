using System;

namespace GameKit.World
{
    // 跳んだかを返すだけで速度を書かないのは、跳んだ後の速さと向きの決め方がゲームごとに違うため。
    // 残りの回数でなく使った回数を持つのは、上限をデータで変えても数えた分がそのまま効き、接地で 0 に戻すだけで済むため。
    public static class AirJump
    {
        public static int Left(int used, int limit)
        {
            RequireCounts(used, limit);
            return Math.Max(0, limit - used);
        }

        // 接地や猶予を見ないのは、地上のジャンプ・壁蹴りを先に調べて跳ばなかったときだけ呼ぶゲームが、それらの順を自分で決めるため。
        public static int TryUse(int used, int limit, out bool jumped)
        {
            RequireCounts(used, limit);
            jumped = used < limit;
            return jumped ? used + 1 : used;
        }

        // 猶予の間の押下は呼び手が地上のジャンプとして跳ぶので、ここでは跳ばずに数えもしない。
        public static int Step(int used, bool grounded, bool inJumpGrace, bool jumpPressed, int limit, out bool jumped)
        {
            RequireCounts(used, limit);
            jumped = false;
            if (grounded)
            {
                return 0;
            }

            if (inJumpGrace || !jumpPressed)
            {
                return used;
            }

            return TryUse(used, limit, out jumped);
        }

        private static void RequireCounts(int used, int limit)
        {
            if (used < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(used), used, "used must not be negative");
            }

            if (limit < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(limit), limit, "limit must not be negative");
            }
        }
    }
}
