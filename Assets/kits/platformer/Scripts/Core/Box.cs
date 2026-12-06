using System;
using System.Numerics;
using GameKit.Core;

namespace Platformer.Core
{
    // 回らない四角の当たり。足元で地面と比べることが多いので、中心ではなく左下の角で置く。
    public readonly struct Box
    {
        public Box(float left, float bottom, float width, float height)
        {
            if (float.IsNaN(left) || float.IsInfinity(left))
            {
                throw new ArgumentOutOfRangeException(nameof(left), left, "left must be finite");
            }

            if (float.IsNaN(bottom) || float.IsInfinity(bottom))
            {
                throw new ArgumentOutOfRangeException(nameof(bottom), bottom, "bottom must be finite");
            }

            Left = left;
            Bottom = bottom;
            Width = SpecGuard.PositiveFinite(width, nameof(width));
            Height = SpecGuard.PositiveFinite(height, nameof(height));
        }

        public float Left { get; }

        public float Bottom { get; }

        public float Width { get; }

        public float Height { get; }

        public float Right => Left + Width;

        public float Top => Bottom + Height;

        public Vector2 Center => new Vector2(Left + (Width / 2f), Bottom + (Height / 2f));

        public static Box FromFeet(Vector2 feet, float width, float height)
        {
            return new Box(feet.X - (width / 2f), feet.Y, width, height);
        }

        public Box Moved(float dx, float dy)
        {
            return new Box(Left + dx, Bottom + dy, Width, Height);
        }

        public Box At(float left, float bottom)
        {
            return new Box(left, bottom, Width, Height);
        }

        // 辺が接しているだけでは重ならないとする。隣のマスに立っているだけで取得物やセーブ地点に触れたことにしないため。
        public bool Overlaps(Box other)
        {
            return Left < other.Right && other.Left < Right && Bottom < other.Top && other.Bottom < Top;
        }
    }
}
