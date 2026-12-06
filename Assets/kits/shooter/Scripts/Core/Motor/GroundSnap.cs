using System;

namespace Shooter.Core
{
    // 段の縁や下り坂で体が床から離れた tick に、すぐ下の床へ戻すかを決める。
    // 戻すのを接地の判定を広げて済ませないのは、足音・着地・腕振りなどが読む接地が、体が床に触れているかと食い違わないようにするため。
    public static class GroundSnap
    {
        // 上へ動いている tick (ジャンプ・上がる床) に戻すと跳べなくなる。床から始めなかった tick (落下・崖から出た後) に戻すと空中で床へ引き寄せる。
        public static bool ShouldProbe(bool startedGrounded, bool endedGrounded, float verticalVelocity, float reach)
        {
            if (float.IsNaN(verticalVelocity))
            {
                throw new ArgumentOutOfRangeException(nameof(verticalVelocity), verticalVelocity, "verticalVelocity must not be NaN");
            }

            return startedGrounded && !endedGrounded && verticalVelocity <= 0f && reach > 0f;
        }

        // 歩けない坂へ戻すと、滑り落ちるはずの急な面に張り付いて歩けてしまう。
        public static bool IsFooting(float distance, float reach, float normalY, float slopeLimitDegrees)
        {
            if (!(slopeLimitDegrees >= 0f && slopeLimitDegrees <= 180f))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(slopeLimitDegrees), slopeLimitDegrees, "slopeLimitDegrees must be between 0 and 180");
            }

            if (!(distance >= 0f) || distance > reach)
            {
                return false;
            }

            return normalY > 0f && normalY >= (float)Math.Cos(slopeLimitDegrees * (Math.PI / 180.0));
        }

        // 足元の球の当たりだけで決めないのは、崖の縁の角も届く範囲の足場に見え、崖の高さによらず縁へ吸い付くため。
        // 体の底の球の中心から真下へこの長さの内に床がなければ戻さない。中心の真下の床は、当たった面の傾きの分だけ radius / normalY 下にあるので、平らな床では radius + reach に絞る。
        public static float FloorBelowLength(float radius, float reach, float floorNormalY, float slopeLimitDegrees)
        {
            if (!(slopeLimitDegrees >= 0f && slopeLimitDegrees <= 180f))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(slopeLimitDegrees), slopeLimitDegrees, "slopeLimitDegrees must be between 0 and 180");
            }

            // 89 度で止めるのは、90 度以上で cos が 0 以下になり長さが決まらないため。歩ける限りの傾きより急な面は、その限りの傾きとして扱う。
            var floor = Math.Cos(Math.Min(slopeLimitDegrees, 89f) * (Math.PI / 180.0));
            var cos = Math.Min(1.0, Math.Max(floorNormalY, floor));
            return (float)(radius / cos) + reach;
        }

        // 長さの上限を最も緩い (歩ける限りの傾きの) 値で取って真下を調べるときの長さ。
        public static float MaxFloorBelowLength(float radius, float reach, float slopeLimitDegrees)
        {
            return FloorBelowLength(radius, reach, 0f, slopeLimitDegrees);
        }
    }
}
