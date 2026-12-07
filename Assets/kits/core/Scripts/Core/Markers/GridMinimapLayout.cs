using System;
using System.Numerics;

namespace GameKit.Core
{
    // 地図の座標は、マスの幅を 1 とし、X が右へ、Y が地図の rows の下へ増える。画面の座標は左下を原点に上へ増える。
    public static class GridMinimapLayout
    {
        // 左下の角を spec.Margin だけ離して置いたときの大きさ。縦横の比は地図に合わせる。
        public static Vector2 Size(GridMinimapSpec spec, float screenHeight, int mapWidth, int mapHeight)
        {
            _ = spec ?? throw new ArgumentNullException(nameof(spec));
            CheckMap(mapWidth, mapHeight);
            var side = screenHeight * spec.Size;
            var longest = (float)Math.Max(mapWidth, mapHeight);
            return new Vector2(side * mapWidth / longest, side * mapHeight / longest);
        }

        // 画面の点が rectMin から rectSize の内なら、そこが指す地図の座標を返す。右と上の縁は含まない。
        public static bool TryMapPoint(Vector2 rectMin, Vector2 rectSize, int mapWidth, int mapHeight, Vector2 screenPoint, out Vector2 mapPoint)
        {
            CheckMap(mapWidth, mapHeight);
            if (!(rectSize.X > 0f) || !(rectSize.Y > 0f)
                || !(screenPoint.X >= rectMin.X) || !(screenPoint.X < rectMin.X + rectSize.X)
                || !(screenPoint.Y >= rectMin.Y) || !(screenPoint.Y < rectMin.Y + rectSize.Y))
            {
                mapPoint = default;
                return false;
            }

            var u = (screenPoint.X - rectMin.X) / rectSize.X;
            var v = (screenPoint.Y - rectMin.Y) / rectSize.Y;

            // 画面は上へ、地図の Y は下へ増えるので、縦を反転する。
            mapPoint = new Vector2(u * mapWidth, (1f - v) * mapHeight);
            return true;
        }

        // 画素は左下から行ごとに並ぶ (Unity の Texture2D と同じ)。地図の rows の 1 行目を一番上の行にする。
        public static int PixelIndex(int mapWidth, int mapHeight, int x, int y)
        {
            CheckMap(mapWidth, mapHeight);
            if (x < 0 || x >= mapWidth)
            {
                throw new ArgumentOutOfRangeException(nameof(x), x, "x must be inside the map width " + mapWidth);
            }

            if (y < 0 || y >= mapHeight)
            {
                throw new ArgumentOutOfRangeException(nameof(y), y, "y must be inside the map height " + mapHeight);
            }

            return ((mapHeight - 1 - y) * mapWidth) + x;
        }

        private static void CheckMap(int mapWidth, int mapHeight)
        {
            SpecGuard.AtLeast(mapWidth, 1, nameof(mapWidth));
            SpecGuard.AtLeast(mapHeight, 1, nameof(mapHeight));
        }
    }
}
