using System;
using System.Numerics;

namespace GameKit.Core
{
    // 画面の大きさが機種で違っても同じ所に同じ大きさで出すよう、位置は画面の幅と高さに対する割合、半径は短い辺に対する割合で持つ。
    // 位置は Input System の画面座標と同じく左下を 0 とする。
    public readonly struct TouchArea : IEquatable<TouchArea>
    {
        public const float MaxRadius = 0.5f;

        public TouchArea(float x, float y, float radius)
        {
            X = SpecGuard.Fraction(x, nameof(x));
            Y = SpecGuard.Fraction(y, nameof(y));
            if (!(radius > 0f && radius <= MaxRadius))
            {
                throw new ArgumentOutOfRangeException(nameof(radius), radius, "radius must be greater than 0 and at most 0.5 of the screen's shorter side");
            }

            Radius = radius;
        }

        public float X { get; }

        public float Y { get; }

        public float Radius { get; }

        public Vector2 CenterPixels(float width, float height)
        {
            return new Vector2(X * ScreenSide(width, nameof(width)), Y * ScreenSide(height, nameof(height)));
        }

        public float RadiusPixels(float width, float height)
        {
            return Radius * Math.Min(ScreenSide(width, nameof(width)), ScreenSide(height, nameof(height)));
        }

        public bool Contains(Vector2 point, float width, float height)
        {
            if (!IsFinite(point))
            {
                return false;
            }

            var radius = RadiusPixels(width, height);
            return Vector2.DistanceSquared(point, CenterPixels(width, height)) <= radius * radius;
        }

        public static bool operator ==(TouchArea left, TouchArea right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(TouchArea left, TouchArea right)
        {
            return !left.Equals(right);
        }

        public bool Equals(TouchArea other)
        {
            return X.Equals(other.X) && Y.Equals(other.Y) && Radius.Equals(other.Radius);
        }

        public override bool Equals(object obj)
        {
            return obj is TouchArea other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                var hash = X.GetHashCode();
                hash = (hash * 397) ^ Y.GetHashCode();
                return (hash * 397) ^ Radius.GetHashCode();
            }
        }

        internal static bool IsFinite(Vector2 value)
        {
            return !float.IsNaN(value.X) && !float.IsInfinity(value.X) && !float.IsNaN(value.Y) && !float.IsInfinity(value.Y);
        }

        private static float ScreenSide(float pixels, string paramName)
        {
            return SpecGuard.PositiveFinite(pixels, paramName);
        }
    }
}
