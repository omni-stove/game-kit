using System;
using System.Numerics;

namespace Shooter.Core
{
    public sealed class MoveDirectionScale
    {
        public const float DefaultForward = 1f;
        public const float DefaultBackward = 1f;
        public const float DefaultSprintBackward = 0f;
        public const float DefaultSide = 1f;
        public const float DefaultSprintSide = 0f;

        // 8 方向に分けたときの真横と斜めの境 (tan 22.5°) にするのは、キーボードの斜めを必ず斜めとして読むため。
        public const float DiagonalMinSlope = 0.41421356f;

        public static readonly MoveDirectionScale Uniform = new MoveDirectionScale(DefaultForward, DefaultBackward, DefaultSide);

        public static readonly MoveDirectionScale DefaultSprint = new MoveDirectionScale(DefaultForward, DefaultSprintBackward, DefaultSprintSide);

        public float Forward { get; }

        public float Backward { get; }

        public float Side { get; }

        public MoveDirectionScale(float forward, float backward, float side)
        {
            Forward = Check(forward, nameof(forward));
            Backward = Check(backward, nameof(backward));
            Side = Check(side, nameof(side));
        }

        public Vector2 Apply(Vector2 input)
        {
            return new Vector2(input.X * Side, input.Y * (input.Y >= 0f ? Forward : Backward));
        }

        // 左右が 0 でも前後の斜めは走らせるので、その左右には前後の倍率を使う。0 のまま掛けると、入力と違う向きへ進むため。
        public Vector2 ApplySprint(Vector2 input)
        {
            var vertical = input.Y >= 0f ? Forward : Backward;
            return new Vector2(input.X * (Side > 0f ? Side : vertical), input.Y * vertical);
        }

        // 小さな成分を見ないのは、スティックで真横に倒したときのわずかな傾きで止めないため。
        // 左右が 0 のときの斜めを角度で見るのは、わずかに前へ傾けただけの横移動で走らせないため。
        public bool AllowsSprint(Vector2 input)
        {
            var x = Math.Abs(input.X);
            var y = Math.Abs(input.Y);
            if (y >= SprintInput.MoveThreshold && !((input.Y >= 0f ? Forward : Backward) > 0f))
            {
                return false;
            }

            return x < SprintInput.MoveThreshold || Side > 0f || (y >= SprintInput.MoveThreshold && y >= x * DiagonalMinSlope);
        }

        private static float Check(float value, string name)
        {
            if (!(value >= 0f) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(name, value, name + " must be finite and not negative");
            }

            return value;
        }
    }
}
