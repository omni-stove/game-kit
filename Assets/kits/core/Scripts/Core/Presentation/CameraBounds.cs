using System;
using System.Numerics;

namespace GameKit.Core
{
    // 区画 (部屋・道の区切り) の中で、映す範囲の真ん中をどこに置くか。区画が映す範囲より狭い軸は区画の真ん中に止め、
    // 広い軸は focus を追い、映す範囲の端が区画の端に着いたところで止める。区画の外を映さないため。
    public static class CameraBounds
    {
        public static float Center(float focus, float min, float max, float halfView)
        {
            if (!(max >= min) || float.IsInfinity(min) || float.IsInfinity(max))
            {
                throw new ArgumentOutOfRangeException(nameof(max), max, nameof(max) + " must be finite and not less than " + nameof(min));
            }

            SpecGuard.NonNegativeFinite(halfView, nameof(halfView));
            if (max - min <= halfView * 2f)
            {
                return (min + max) / 2f;
            }

            // 追う先が読めない値なら区画の真ん中に置き、映す範囲が区画の外へ飛ばないようにする。
            if (float.IsNaN(focus))
            {
                return (min + max) / 2f;
            }

            return Math.Min(Math.Max(focus, min + halfView), max - halfView);
        }

        public static Vector2 Center(Vector2 focus, Vector2 min, Vector2 max, Vector2 halfView)
        {
            return new Vector2(Center(focus.X, min.X, max.X, halfView.X), Center(focus.Y, min.Y, max.Y, halfView.Y));
        }
    }
}
