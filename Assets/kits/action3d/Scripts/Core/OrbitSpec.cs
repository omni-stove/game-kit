using System;
using GameKit.Core;

namespace Action3D.Core
{
    // 三人称のカメラの回し方と、壁に当たったときの寄せ方の調整値。
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class OrbitSpec
    {
        public const float DefaultDistance = 6f;
        public const float DefaultMinDistance = 0.6f;
        public const float DefaultFocusHeight = 1.3f;
        public const float DefaultStartPitch = 20f;
        public const float DefaultMinPitch = -20f;
        public const float DefaultMaxPitch = 70f;
        public const float DefaultStickDegreesPerSecond = 180f;
        public const float DefaultPointerDegreesPerUnit = 0.15f;
        public const bool DefaultInvertPitch = false;
        public const float DefaultWallMargin = 0.25f;

        public static readonly OrbitSpec Default = new OrbitSpec();

        public OrbitSpec(
            float distance = DefaultDistance,
            float minDistance = DefaultMinDistance,
            float focusHeight = DefaultFocusHeight,
            float startPitch = DefaultStartPitch,
            float minPitch = DefaultMinPitch,
            float maxPitch = DefaultMaxPitch,
            float stickDegreesPerSecond = DefaultStickDegreesPerSecond,
            float pointerDegreesPerUnit = DefaultPointerDegreesPerUnit,
            bool invertPitch = DefaultInvertPitch,
            float wallMargin = DefaultWallMargin)
        {
            Distance = SpecGuard.PositiveFinite(distance, nameof(distance));
            MinDistance = SpecGuard.NonNegativeFinite(minDistance, nameof(minDistance));
            if (MinDistance > Distance)
            {
                throw new ArgumentOutOfRangeException(nameof(minDistance), minDistance, "minDistance must be at most distance");
            }

            FocusHeight = Finite(focusHeight, nameof(focusHeight));

            // 真上や真下まで回すと、カメラの上の向きが定まらなくなる。
            MinPitch = Within(minPitch, -89f, 89f, nameof(minPitch));
            MaxPitch = Within(maxPitch, -89f, 89f, nameof(maxPitch));
            if (MaxPitch < MinPitch)
            {
                throw new ArgumentOutOfRangeException(nameof(maxPitch), maxPitch, "maxPitch must be at least minPitch");
            }

            StartPitch = Within(startPitch, MinPitch, MaxPitch, nameof(startPitch));
            StickDegreesPerSecond = SpecGuard.NonNegativeFinite(stickDegreesPerSecond, nameof(stickDegreesPerSecond));
            PointerDegreesPerUnit = SpecGuard.NonNegativeFinite(pointerDegreesPerUnit, nameof(pointerDegreesPerUnit));
            InvertPitch = invertPitch;
            WallMargin = SpecGuard.NonNegativeFinite(wallMargin, nameof(wallMargin));
        }

        // 焦点からカメラまでの、壁に当たらないときの距離。
        public float Distance { get; }

        // 壁に寄せても、焦点からこれより近づけない。近づけすぎると自機の体の中に入る。
        public float MinDistance { get; }

        // 自機の足元から焦点までの高さ。
        public float FocusHeight { get; }

        // 遊び始めとステージに入ったときの上下の角度。正で上から見下ろす。
        public float StartPitch { get; }

        public float MinPitch { get; }

        public float MaxPitch { get; }

        // スティックを倒しきったときに 1 秒で回る角度。
        public float StickDegreesPerSecond { get; }

        // マウスの動き 1 (画素) で回る角度。マウスはフレームの間に動いた量で届くので、秒を掛けない。
        public float PointerDegreesPerUnit { get; }

        // 上へ倒すと見上げる (カメラが下がる) のを逆にする。
        public bool InvertPitch { get; }

        // 壁に当たったとき、当たった面からこの長さだけ焦点の側へ寄せる。カメラの近くの面で絵が切れないようにする。
        public float WallMargin { get; }

        private static float Finite(float value, string paramName)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(paramName, value, paramName + " must be finite");
            }

            return value;
        }

        private static float Within(float value, float min, float max, string paramName)
        {
            if (!(value >= min && value <= max))
            {
                throw new ArgumentOutOfRangeException(paramName, value, paramName + " must be between " + min + " and " + max);
            }

            return value;
        }
    }
}
