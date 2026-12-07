using System;
using System.Numerics;

namespace GameKit.World
{
    // 横から見た 2D の回らない四角の当たり。足元で地面と比べることが多いので、中心ではなく左下の角で置く。
    public readonly struct Aabb2
    {
        public Aabb2(float left, float bottom, float width, float height)
        {
            if (!WorldGeometry.IsFinite(left))
            {
                throw new ArgumentOutOfRangeException(nameof(left), left, "left must be finite");
            }

            if (!WorldGeometry.IsFinite(bottom))
            {
                throw new ArgumentOutOfRangeException(nameof(bottom), bottom, "bottom must be finite");
            }

            if (!(width > 0f) || !WorldGeometry.IsFinite(width))
            {
                throw new ArgumentOutOfRangeException(nameof(width), width, "width must be a finite value above 0");
            }

            if (!(height > 0f) || !WorldGeometry.IsFinite(height))
            {
                throw new ArgumentOutOfRangeException(nameof(height), height, "height must be a finite value above 0");
            }

            Left = left;
            Bottom = bottom;
            Width = width;
            Height = height;
        }

        public float Left { get; }

        public float Bottom { get; }

        public float Width { get; }

        public float Height { get; }

        public float Right => Left + Width;

        public float Top => Bottom + Height;

        public Vector2 Center => new Vector2(Left + (Width / 2f), Bottom + (Height / 2f));

        public Vector2 Feet => new Vector2(Left + (Width / 2f), Bottom);

        public static Aabb2 FromFeet(Vector2 feet, float width, float height)
        {
            return new Aabb2(feet.X - (width / 2f), feet.Y, width, height);
        }

        public Aabb2 Moved(float dx, float dy)
        {
            return new Aabb2(Left + dx, Bottom + dy, Width, Height);
        }

        public Aabb2 At(float left, float bottom)
        {
            return new Aabb2(left, bottom, Width, Height);
        }

        // 辺が接しているだけでは重ならないとする。隣のマスに立っているだけで取得物やセーブ地点に触れたことにしないため。
        public bool Overlaps(Aabb2 other)
        {
            return Left < other.Right && other.Left < Right && Bottom < other.Top && other.Bottom < Top;
        }
    }
}
