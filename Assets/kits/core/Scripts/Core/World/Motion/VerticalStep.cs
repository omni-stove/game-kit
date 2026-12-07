using System;

namespace GameKit.World
{
    // 重力で跳んで落ちる縦の動きを、固定の刻み 1 つぶん進める。
    public static class VerticalStep
    {
        // 刻みの終わりの縦の速さ。重力で減らし、下向きは maxFallSpeed で止める。maxFallSpeed に正の無限大を渡せば上限を設けない。
        public static float Next(float verticalSpeed, float gravity, float maxFallSpeed, float deltaSeconds)
        {
            WorldGeometry.RequireFinite(verticalSpeed, nameof(verticalSpeed));
            WorldGeometry.RequireNonNegative(gravity, nameof(gravity));
            WorldGeometry.RequireNonNegative(deltaSeconds, nameof(deltaSeconds));
            if (!(maxFallSpeed > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(maxFallSpeed), maxFallSpeed, "maxFallSpeed must be positive");
            }

            return Math.Max(verticalSpeed - (gravity * deltaSeconds), -maxFallSpeed);
        }

        // verticalSpeed を刻みの終わりの速さに書き換え、この刻みで進む縦の長さを返す。
        // 刻みの始めと終わりの速さの平均で進めると、一定の重力の下では放物線の上に乗り、最高点が刻みの長さでずれない。
        public static float Advance(ref float verticalSpeed, float gravity, float maxFallSpeed, float deltaSeconds)
        {
            var next = Next(verticalSpeed, gravity, maxFallSpeed, deltaSeconds);
            var moved = (verticalSpeed + next) / 2f * deltaSeconds;
            verticalSpeed = next;
            return moved;
        }

        // 跳んで上がっている間 (rising) にジャンプを離したら、上向きの速さに cutFactor を掛けて切り上げ、rising を下ろす。
        // rising を下ろすのは、同じ跳びで何度も掛けて、押し直しでさらに低く止まらないようにするため。
        public static float Cut(float verticalSpeed, bool jumpHeld, float cutFactor, ref bool rising)
        {
            if (!(cutFactor >= 0f && cutFactor <= 1f))
            {
                throw new ArgumentOutOfRangeException(nameof(cutFactor), cutFactor, "cutFactor must be between 0 and 1");
            }

            if (!rising || jumpHeld || !(verticalSpeed > 0f))
            {
                return verticalSpeed;
            }

            rising = false;
            return verticalSpeed * cutFactor;
        }
    }
}
