using System;

namespace GameKit.World
{
    // GameKit.Core でなく GameKit.World に置くのは、GameKit.Core を参照できない GameKit.World の部品 (PlatformRoute) からも使うため。
    public static class Angles
    {
        private const float FullTurnDegrees = 360f;
        private const float FullTurnRadians = 2f * MathF.PI;

        public static float WrapDegrees(float degrees)
        {
            return WrapSigned(degrees, FullTurnDegrees);
        }

        public static float WrapRadians(float radians)
        {
            return WrapSigned(radians, FullTurnRadians);
        }

        public static float PositiveDegrees(float degrees)
        {
            var wrapped = degrees % FullTurnDegrees;
            if (wrapped < 0f)
            {
                wrapped += FullTurnDegrees;
            }

            // -1e-6 % 360 + 360 は float で 360 に丸まることがあるので、範囲の上端を閉じておく。
            return wrapped >= FullTurnDegrees ? 0f : wrapped;
        }

        // 下端を開くのは、ちょうど半周を +180 と -180 のどちらで呼び手に渡すかが入力の符号で揺れないようにするため。
        private static float WrapSigned(float value, float fullTurn)
        {
            var half = fullTurn * 0.5f;
            var wrapped = value % fullTurn;
            if (wrapped > half)
            {
                return wrapped - fullTurn;
            }

            return wrapped <= -half ? wrapped + fullTurn : wrapped;
        }
    }
}
