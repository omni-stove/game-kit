using System;
using GameKit.Core;
using UnityEngine;
using MapPoint = System.Numerics.Vector2;

namespace GameKit.Runtime
{
    // 1 マスを 1 画素にした地図の絵。何色に塗るかはゲームが Pixels に書き、Apply で Texture に移す。
    // 画面のどこに出すかは Rect で返し、ゲームの UI が自分で描いてもよいよう、絵は Texture として渡す。
    public sealed class GridMinimap : IDisposable
    {
        public const string TextureName = "GridMinimap";

        public GridMinimap(int width, int height)
        {
            Frame = new MapFrame(width, height);
            Pixels = new Color32[width * height];
            Texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = TextureName,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave,
            };
        }

        public MapFrame Frame { get; }

        // GridMinimapLayout.PixelIndex の並び。
        public Color32[] Pixels { get; }

        public Texture2D Texture { get; private set; }

        // 画面の左下を原点にした、ミニマップを出す場所。大きさが 0 なら出さない。
        public static Rect Place(GridMinimapSpec spec, Vector2 screenSize, MapFrame frame)
        {
            var size = GridMinimapLayout.Size(spec, screenSize.y, frame.Width, frame.Height);
            return new Rect(spec.Margin, spec.Margin, size.X, size.Y);
        }

        // 画面の点が rect の中なら、そこが指すマップの座標を返す。
        public static bool TryPointAt(Rect rect, MapFrame frame, Vector2 screenPoint, out MapPoint point)
        {
            return GridMinimapLayout.TryMapPoint(
                new MapPoint(rect.x, rect.y), new MapPoint(rect.width, rect.height), frame.Width, frame.Height, new MapPoint(screenPoint.x, screenPoint.y), out point);
        }

        public static int PixelIndex(int width, int height, int x, int y)
        {
            return GridMinimapLayout.PixelIndex(width, height, x, y);
        }

        public Color32 PixelAt(int x, int y)
        {
            return Pixels[PixelIndex(Frame.Width, Frame.Height, x, y)];
        }

        public void SetPixel(int x, int y, Color32 color)
        {
            Pixels[PixelIndex(Frame.Width, Frame.Height, x, y)] = color;
        }

        public void Apply()
        {
            if (Texture == null)
            {
                throw new ObjectDisposedException(nameof(GridMinimap));
            }

            Texture.SetPixels32(Pixels);
            Texture.Apply(false);
        }

        public void Dispose()
        {
            UnityObjects.DestroySafely(Texture);
            Texture = null;
        }
    }
}
