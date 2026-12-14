using System;

namespace GameKit.World
{
    // GameKit.Core でなく GameKit.World に置くのは、GameKit.Core を参照できない GameKit.World の部品 (PlatformRoute) からも使うため。
    public static class Angles
    {
        private const float _fullTurnDegrees = 360f;
        private const float _fullTurnRadians = 2f * MathF.PI;

        public static float WrapDegrees(float degrees)
        {
            return WrapSigned(degrees, _fullTurnDegrees);
        }

        public static float WrapRadians(float radians)
        {
            return WrapSigned(radians, _fullTurnRadians);
        }

        public static float PositiveDegrees(float degrees)
        {
            var wrapped = degrees % _fullTurnDegrees;
            if (wrapped < 0f)
            {
                wrapped += _fullTurnDegrees;
            }

            // -1e-6 % 360 + 360 は float で 360 に丸まることがあるので、範囲の上端を閉じておく。
            return wrapped >= _fullTurnDegrees ? 0f : wrapped;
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
