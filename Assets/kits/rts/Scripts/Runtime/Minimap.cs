using System;
using GameKit.Core;
using GameKit.Navigation;
using Rts.Core;
using UnityEngine;
using MapPoint = System.Numerics.Vector2;
using Object = UnityEngine.Object;

namespace Rts.Runtime
{
    // 1 マスを 1 画素にした地図。地形の色に、霧・陣営の色のユニットと建物・資源・目印を重ねる。
    // 画面のどこに出すかは Rect で返し、ゲームの UI が自分で描いてもよいよう、絵は Texture として渡す。
    public sealed class Minimap : IDisposable
    {
        private readonly Color32[] _pixels;

        public Minimap(int width, int height)
        {
            Frame = new MapFrame(width, height);
            _pixels = new Color32[width * height];
            Texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "RtsMinimap",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave,
            };
        }

        public MapFrame Frame { get; }

        public Texture2D Texture { get; private set; }

        // 画面の左下を原点にした、ミニマップを出す場所。大きさが 0 なら出さない。
        public static Rect Place(ViewSpec view, Vector2 screenSize, MapFrame frame)
        {
            _ = view ?? throw new ArgumentNullException(nameof(view));
            var side = screenSize.y * view.MinimapSize;
            var longest = Mathf.Max(frame.Width, frame.Height);
            return new Rect(view.MinimapMargin, view.MinimapMargin, side * frame.Width / longest, side * frame.Height / longest);
        }

        // 画面の点が rect の中なら、そこが指すマップの座標を返す。
        public static bool TryPointAt(Rect rect, MapFrame frame, Vector2 screenPoint, out MapPoint point)
        {
            if (rect.width <= 0f || rect.height <= 0f || !rect.Contains(screenPoint))
            {
                point = default;
                return false;
            }

            var u = (screenPoint.x - rect.x) / rect.width;
            var v = (screenPoint.y - rect.y) / rect.height;

            // 画面は上へ、マップの Y は下へ増えるので、縦を反転する。
            point = new MapPoint(u * frame.Width, (1f - v) * frame.Height);
            return true;
        }

        // 画素は左下から行ごとに並ぶ (Texture2D と同じ)。マップの rows の 1 行目を一番上の行にする。
        public static void Paint(Color32[] pixels, StandardMatch match, string factionId)
        {
            _ = pixels ?? throw new ArgumentNullException(nameof(pixels));
            _ = match ?? throw new ArgumentNullException(nameof(match));
            var game = match.Game;
            var width = game.Map.Width;
            var height = game.Map.Height;
            if (pixels.Length != width * height)
            {
                throw new ArgumentException("pixels must hold one pixel per cell (" + (width * height) + ")", nameof(pixels));
            }

            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var cell = new Cell(x, y);
                    var visibility = match.Battle.VisibilityAt(factionId, cell);
                    var color = Palette.Terrain(game.Content, game.Grid.At(cell).Id);
                    pixels[PixelIndex(width, height, cell)] = visibility == CrowdVisibility.Unseen
                        ? (Color32)Palette.FogColor
                        : (Color32)(visibility == CrowdVisibility.Seen ? Palette.Shade(color, Palette.ExploredShade) : color);
                }
            }

            foreach (var site in game.Sites)
            {
                if (!site.Depleted && match.Battle.VisibilityAt(factionId, site.Cell) != CrowdVisibility.Unseen)
                {
                    pixels[PixelIndex(width, height, site.Cell)] = Palette.SiteColor;
                }
            }

            foreach (var building in game.Buildings)
            {
                if (!building.Alive || !Sees(match, factionId, building.FactionId, building.Id))
                {
                    continue;
                }

                Color32 color = Palette.Faction(game, building.FactionId);
                for (var y = building.Cell.Y; y < building.Cell.Y + building.Spec.Height; y++)
                {
                    for (var x = building.Cell.X; x < building.Cell.X + building.Spec.Width; x++)
                    {
                        var cell = new Cell(x, y);
                        if (game.Grid.Contains(cell))
                        {
                            pixels[PixelIndex(width, height, cell)] = color;
                        }
                    }
                }
            }

            foreach (var unit in game.Units)
            {
                var cell = Cell.Containing(unit.Position);
                if (unit.Alive && game.Grid.Contains(cell) && Sees(match, factionId, unit.FactionId, unit.Id))
                {
                    pixels[PixelIndex(width, height, cell)] = Palette.Faction(game, unit.FactionId);
                }
            }

            foreach (var landmark in game.Map.Landmarks)
            {
                pixels[PixelIndex(width, height, landmark.Cell)] = Palette.LandmarkColor;
            }
        }

        public static int PixelIndex(int width, int height, Cell cell)
        {
            return ((height - 1 - cell.Y) * width) + cell.X;
        }

        public void Repaint(StandardMatch match, string factionId)
        {
            if (Texture == null)
            {
                throw new ObjectDisposedException(nameof(Minimap));
            }

            Paint(_pixels, match, factionId);
            Texture.SetPixels32(_pixels);
            Texture.Apply(false);
        }

        public Color32 PixelAt(Cell cell)
        {
            return _pixels[PixelIndex(Frame.Width, Frame.Height, cell)];
        }

        public void Dispose()
        {
            if (Texture == null)
            {
                return;
            }

            // EditMode のテストでは Destroy が使えないので、Play 中でないときは DestroyImmediate で消す。
            if (Application.isPlaying)
            {
                Object.Destroy(Texture);
            }
            else
            {
                Object.DestroyImmediate(Texture);
            }

            Texture = null;
        }

        private static bool Sees(StandardMatch match, string factionId, string ownerId, int id)
        {
            return string.Equals(factionId, ownerId, StringComparison.Ordinal) || match.CanSee(factionId, id);
        }
    }
}
