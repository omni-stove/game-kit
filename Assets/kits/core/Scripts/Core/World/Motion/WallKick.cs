using System;
using System.Numerics;

namespace GameKit.World
{
    // 壁の調べ方・蹴れるか・同じ壁を蹴り直せるかをここに持たないのは、ゲームごとに違うため。
    public static class WallKick
    {
        // 壁に沿った水平の勢いを捨てないのは、斜めに走り込んだ向きへそのまま跳び移れるようにするため。沿った勢いを使わないゲームは velocity に 0 を渡す。
        // 落ちる速さと壁へ向かう速さは捨てるのは、落ちながら蹴っても調整値どおりの高さと離れ方にするため。
        public static Vector3 Velocity(Vector3 velocity, Vector3 normal, float upSpeed, float awaySpeed)
        {
            if (!WorldGeometry.IsFinite(velocity))
            {
                throw new ArgumentOutOfRangeException(nameof(velocity), velocity, "velocity must be finite");
            }

            if (!WorldGeometry.IsFinite(normal))
            {
                throw new ArgumentOutOfRangeException(nameof(normal), normal, "normal must be finite");
            }

            if (!WorldGeometry.IsFinite(upSpeed))
            {
                throw new ArgumentOutOfRangeException(nameof(upSpeed), upSpeed, "upSpeed must be finite");
            }

            if (!WorldGeometry.IsFinite(awaySpeed))
            {
                throw new ArgumentOutOfRangeException(nameof(awaySpeed), awaySpeed, "awaySpeed must be finite");
            }

            var horizontal = AlongWall(velocity, normal) + (normal * awaySpeed);
            return new Vector3(horizontal.X, upSpeed, horizontal.Z);
        }

        public static Vector3 AlongWall(Vector3 velocity, Vector3 normal)
        {
            var horizontal = new Vector3(velocity.X, 0f, velocity.Z);
            return horizontal - (normal * Vector3.Dot(horizontal, normal));
        }

        // 蹴った tick を重力だけで進める。空中の操作を掛けないのは、それを掛ける倍率の受け取り方が呼び手ごとに違い、蹴った tick だけでも食い違わせないため。
        public static Vector3 Fly(Vector3 velocity, float gravity, float tickSeconds, out Vector3 displacement)
        {
            if (!(gravity >= 0f) || float.IsInfinity(gravity))
            {
                throw new ArgumentOutOfRangeException(nameof(gravity), gravity, "gravity must be finite and not negative");
            }

            if (!(tickSeconds > 0f) || float.IsInfinity(tickSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(tickSeconds), tickSeconds, "tickSeconds must be positive and finite");
            }

            var verticalEnd = velocity.Y - (gravity * tickSeconds);
            displacement = new Vector3(
                velocity.X * tickSeconds, (velocity.Y + verticalEnd) * 0.5f * tickSeconds, velocity.Z * tickSeconds);
            return new Vector3(velocity.X, verticalEnd, velocity.Z);
        }
    }
}
