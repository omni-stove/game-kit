using System;
using System.Numerics;

namespace GameKit.Core
{
    // 重力で落ちる弾を目標へまっすぐ向けて撃つと手前に落ちるので、弾速と重力から目標を通る打ち上げの向きを求める。
    public static class ShotArc
    {
        private const float _minFlatDistance = 1e-3f;

        // 届く打ち上げ角は低い弧と高い弧の 2 つある。high を選べるのは、低い弧では間の壁に当たる相手を上から越えて狙うため。
        // 届かない距離では 45 度で撃つ。平らな所でいちばん遠くまで飛ぶ角度で、目標へ最も近くに落ちるため。
        public static Vector3 LaunchToward(Vector3 from, Vector3 target, ShotPatternSpec spec, bool high = false)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            SpecGuard.Finite(from, nameof(from));
            SpecGuard.Finite(target, nameof(target));

            var offset = target - from;
            var flat = new Vector3(offset.X, 0f, offset.Z);
            var distance = flat.Length();

            // 真上や真下の目標には横の向きが決まらず、落ちない弾には弧が無いので、目標へまっすぐ向ける。
            if (!(distance > _minFlatDistance) || spec.Kind != ShotKind.Arc || !(spec.Gravity > 0f))
            {
                return offset.LengthSquared() > 0f ? Vector3.Normalize(offset) : Vector3.UnitY;
            }

            var gravity = spec.Gravity;
            var speedSq = spec.Speed * spec.Speed;
            var reach = (speedSq * speedSq) - (gravity * ((gravity * distance * distance) + (2f * offset.Y * speedSq)));
            var angle = reach < 0f
                ? MathF.PI * 0.25f
                : MathF.Atan((speedSq + (high ? MathF.Sqrt(reach) : -MathF.Sqrt(reach))) / (gravity * distance));
            return ((flat / distance) * MathF.Cos(angle)) + (Vector3.UnitY * MathF.Sin(angle));
        }
    }
}
