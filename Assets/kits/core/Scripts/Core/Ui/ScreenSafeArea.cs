using System;
using System.Numerics;

namespace GameKit.Core
{
    // 画面の大きさと、ノッチや角の丸みを避けて描いてよい範囲 (Unity の Screen.safeArea) から、四辺の余白を持つ。
    // 座標は Screen.safeArea と同じく左下を 0 とする。OnGUI のように上を 0 とする描き方は Top から下へ測る。
    public readonly struct ScreenSafeArea : IEquatable<ScreenSafeArea>
    {
        private ScreenSafeArea(float screenWidth, float screenHeight, float left, float bottom, float right, float top)
        {
            ScreenWidth = screenWidth;
            ScreenHeight = screenHeight;
            Left = left;
            Bottom = bottom;
            Right = right;
            Top = top;
        }

        public float ScreenWidth { get; }

        public float ScreenHeight { get; }

        public float Left { get; }

        public float Bottom { get; }

        public float Right { get; }

        public float Top { get; }

        public float InnerWidth => ScreenWidth - Left - Right;

        public float InnerHeight => ScreenHeight - Bottom - Top;

        public bool HasInsets => Left > 0f || Bottom > 0f || Right > 0f || Top > 0f;

        // RectTransform の anchorMin と anchorMax に渡す割合。画面の大きさが 0 なら画面いっぱい。
        public float AnchorMinX => ScreenWidth > 0f ? Left / ScreenWidth : 0f;

        public float AnchorMinY => ScreenHeight > 0f ? Bottom / ScreenHeight : 0f;

        public float AnchorMaxX => ScreenWidth > 0f ? 1f - (Right / ScreenWidth) : 1f;

        public float AnchorMaxY => ScreenHeight > 0f ? 1f - (Top / ScreenHeight) : 1f;

        public static ScreenSafeArea Full(float screenWidth, float screenHeight)
        {
            return new ScreenSafeArea(ScreenSize(screenWidth), ScreenSize(screenHeight), 0f, 0f, 0f, 0f);
        }

        // 範囲が画面からはみ出していれば画面の内に切り詰める。範囲が読めない・潰れているときは、今までと同じ所に描けるよう余白を 0 にする。
        public static ScreenSafeArea Of(float screenWidth, float screenHeight, float safeX, float safeY, float safeWidth, float safeHeight)
        {
            var width = ScreenSize(screenWidth);
            var height = ScreenSize(screenHeight);
            if (!SpecGuard.IsFinite(safeX) || !SpecGuard.IsFinite(safeY) || !SpecGuard.IsFinite(safeWidth) || !SpecGuard.IsFinite(safeHeight))
            {
                return Full(width, height);
            }

            var left = Clamp(safeX, 0f, width);
            var right = Clamp(width - (safeX + safeWidth), 0f, width - left);
            var bottom = Clamp(safeY, 0f, height);
            var top = Clamp(height - (safeY + safeHeight), 0f, height - bottom);
            if (!(width - left - right > 0f) || !(height - bottom - top > 0f))
            {
                return Full(width, height);
            }

            return new ScreenSafeArea(width, height, left, bottom, right, top);
        }

        // 画面の点 (左下が 0) を、範囲の左下を 0 とする点にする。
        public Vector2 ToInner(Vector2 screenPoint)
        {
            return new Vector2(screenPoint.X - Left, screenPoint.Y - Bottom);
        }

        public Vector2 ToScreen(Vector2 innerPoint)
        {
            return new Vector2(innerPoint.X + Left, innerPoint.Y + Bottom);
        }

        public static bool operator ==(ScreenSafeArea left, ScreenSafeArea right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(ScreenSafeArea left, ScreenSafeArea right)
        {
            return !left.Equals(right);
        }

        public bool Equals(ScreenSafeArea other)
        {
            return ScreenWidth.Equals(other.ScreenWidth)
                && ScreenHeight.Equals(other.ScreenHeight)
                && Left.Equals(other.Left)
                && Bottom.Equals(other.Bottom)
                && Right.Equals(other.Right)
                && Top.Equals(other.Top);
        }

        public override bool Equals(object obj)
        {
            return obj is ScreenSafeArea other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                var hash = ScreenWidth.GetHashCode();
                hash = (hash * 397) ^ ScreenHeight.GetHashCode();
                hash = (hash * 397) ^ Left.GetHashCode();
                hash = (hash * 397) ^ Bottom.GetHashCode();
                hash = (hash * 397) ^ Right.GetHashCode();
                return (hash * 397) ^ Top.GetHashCode();
            }
        }

        private static float ScreenSize(float value)
        {
            return SpecGuard.IsFinite(value) && value > 0f ? value : 0f;
        }

        private static float Clamp(float value, float min, float max)
        {
            return Math.Min(Math.Max(value, min), Math.Max(min, max));
        }
    }
}
