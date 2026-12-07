using System;

namespace GameKit.Core
{
    // 角度 (度) でのパーツのずれ (顔のテクスチャの UV の単位)。キーの間は直線でつなぎ、端より外は端の値のまま。
    public sealed class FaceCurveKey
    {
        public FaceCurveKey(float angle, float x = 0f, float y = 0f)
        {
            if (!(angle >= -FaceViewAngles.MaxYaw && angle <= FaceViewAngles.MaxYaw))
            {
                throw new ArgumentOutOfRangeException(nameof(angle), angle, nameof(angle) + " must be between -180 and 180");
            }

            Angle = angle;
            X = Finite(x, nameof(x));
            Y = Finite(y, nameof(y));
        }

        public float Angle { get; }

        public float X { get; }

        public float Y { get; }

        private static float Finite(float value, string paramName)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(paramName, value, paramName + " must be finite");
            }

            return value;
        }
    }
}
