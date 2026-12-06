using System;
using System.Numerics;

namespace Shmup.Core
{
    // 弾が生きていられる範囲。画面の端から margin だけ外までを含め、弾の円がまるごとその外に出たら消す。
    public readonly struct PlayArea
    {
        public const float DefaultMargin = 0f;

        public PlayArea(Vector2 min, Vector2 max, float margin = DefaultMargin)
        {
            if (!IsFinite(min) || !IsFinite(max) || !(min.X < max.X && min.Y < max.Y))
            {
                throw new ArgumentException("min must be finite and below and left of max", nameof(max));
            }

            if (!(margin >= 0f) || float.IsInfinity(margin))
            {
                throw new ArgumentOutOfRangeException(nameof(margin), margin, "margin must be a non-negative finite number");
            }

            Min = min;
            Max = max;
            Margin = margin;
        }

        public Vector2 Min { get; }

        public Vector2 Max { get; }

        public float Margin { get; }

        public bool Holds(float x, float y, float radius)
        {
            var reach = radius + Margin;
            return x + reach >= Min.X && x - reach <= Max.X && y + reach >= Min.Y && y - reach <= Max.Y;
        }

        private static bool IsFinite(Vector2 v)
        {
            return !float.IsNaN(v.X) && !float.IsInfinity(v.X) && !float.IsNaN(v.Y) && !float.IsInfinity(v.Y);
        }
    }
}
