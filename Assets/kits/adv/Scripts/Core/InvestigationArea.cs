using GameKit.Core;

namespace Adv.Core
{
    // 場所の絵の上の矩形。単位はゲームが決める (絵の幅と高さを 1 とした割合など)。
    public sealed class InvestigationArea
    {
        public InvestigationArea(float x, float y, float width, float height)
        {
            X = SpecGuard.NonNegativeFinite(x, nameof(x));
            Y = SpecGuard.NonNegativeFinite(y, nameof(y));
            Width = SpecGuard.PositiveFinite(width, nameof(width));
            Height = SpecGuard.PositiveFinite(height, nameof(height));
        }

        public float X { get; }

        public float Y { get; }

        public float Width { get; }

        public float Height { get; }

        // 並べた矩形の境目を 2 つの矩形が同時に取らないよう、右と下の辺は含めない。
        public bool Contains(float x, float y)
        {
            return x >= X && x < X + Width && y >= Y && y < Y + Height;
        }
    }
}
