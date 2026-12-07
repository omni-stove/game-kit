using System;

namespace GameKit.World
{
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    // 重力と踏み切りの速さを直に書かせず高さと時間から出すのは、調整する人が「どれだけ高く・どれだけの間で」跳ぶかで考えるため。
    public sealed class JumpArc
    {
        public const float DefaultJumpHeight = 3f;
        public const float DefaultJumpApexSeconds = 0.4f;

        public static readonly JumpArc Default = new JumpArc();

        public JumpArc(float jumpHeight = DefaultJumpHeight, float jumpApexSeconds = DefaultJumpApexSeconds)
        {
            JumpHeight = WorldGeometry.RequirePositive(jumpHeight, nameof(jumpHeight));
            JumpApexSeconds = WorldGeometry.RequirePositive(jumpApexSeconds, nameof(jumpApexSeconds));

            Gravity = 2f * JumpHeight / (JumpApexSeconds * JumpApexSeconds);
            if (float.IsInfinity(Gravity))
            {
                throw new ArgumentOutOfRangeException(nameof(jumpApexSeconds), jumpApexSeconds, "jumpApexSeconds is too short for jumpHeight");
            }

            JumpSpeed = 2f * JumpHeight / JumpApexSeconds;
            if (float.IsInfinity(JumpSpeed))
            {
                throw new ArgumentOutOfRangeException(nameof(jumpHeight), jumpHeight, "jumpHeight is too large");
            }
        }

        // ジャンプを押し続けたときの最高点の、踏み切った高さからの高さ。
        public float JumpHeight { get; }

        // 踏み切ってから最高点に着くまでの秒数。
        public float JumpApexSeconds { get; }

        // 下向きの加速の大きさ。
        public float Gravity { get; }

        // 踏み切りの上向きの速さ。
        public float JumpSpeed { get; }

        // 同じ重力の下で height の高さまで上がる上向きの速さ。二段ジャンプや壁ジャンプ、はじかれたときの高さを速さに直す。
        // paramName には呼び手の調整値の名前を渡し、断ったときにどの項目の誤りかを示す。
        public float SpeedFor(float height, string paramName)
        {
            WorldGeometry.RequireNonNegative(height, paramName);
            var speed = (float)Math.Sqrt(2.0 * Gravity * height);
            if (float.IsInfinity(speed))
            {
                throw new ArgumentOutOfRangeException(paramName, height, paramName + " is too large");
            }

            return speed;
        }
    }
}
