using System;
using GameKit.Core;
using GameKit.Navigation;
using GameKit.Runtime;
using Rts.Core;
using UnityEngine;

namespace Rts.Runtime
{
    // core のミニマップ (GridMinimap) を試合の様子で塗る。地形の色に、霧・陣営の色のユニットと建物・資源・目印を重ねる。
    public static class MinimapPaint
    {
        // colors が null なら既定の色 (LookColors.Default) で塗る。
        public static void Repaint(GridMinimap minimap, StandardMatch match, string factionId, LookColors colors = null)
        {
            _ = minimap ?? throw new ArgumentNullException(nameof(minimap));
            Paint(minimap.Pixels, match, factionId, colors);
            minimap.Apply();
        }

        // 画素の並びは GridMinimapLayout.PixelIndex と同じ。
        public static void Paint(Color32[] pixels, StandardMatch match, string factionId, LookColors colors = null)
        {
            _ = pixels ?? throw new ArgumentNullException(nameof(pixels));
            _ = match ?? throw new ArgumentNullException(nameof(match));
            colors ??= LookColors.Default;
            var teams = Palette.Teams;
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
                    var color = colors.Terrain(game.Content, game.Grid.At(cell).Id);
                    pixels[PixelIndex(width, height, cell)] = visibility == CrowdVisibility.Unseen
                        ? (Color32)colors.Fog
                        : (Color32)(visibility == CrowdVisibility.Seen ? colors.Explored(color) : color);
                }
            }

            foreach (var site in game.Sites)
            {
                if (!site.Depleted && match.Battle.VisibilityAt(factionId, site.Cell) != CrowdVisibility.Unseen)
                {
                    pixels[PixelIndex(width, height, site.Cell)] = colors.Site;
                }
            }

            foreach (var building in game.Buildings)
            {
                if (!building.Alive || !Sees(match, factionId, building.FactionId, building.Id))
                {
                    continue;
                }

                Color32 color = Palette.Faction(teams, game, building.FactionId);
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
                    pixels[PixelIndex(width, height, cell)] = Palette.Faction(teams, game, unit.FactionId);
                }
            }

            foreach (var landmark in game.Map.Landmarks)
            {
                pixels[PixelIndex(width, height, landmark.Cell)] = colors.Landmark;
            }
        }

        public static int PixelIndex(int width, int height, Cell cell)
        {
            return GridMinimapLayout.PixelIndex(width, height, cell.X, cell.Y);
        }

        public static Color32 PixelAt(GridMinimap minimap, Cell cell)
        {
            _ = minimap ?? throw new ArgumentNullException(nameof(minimap));
            return minimap.PixelAt(cell.X, cell.Y);
        }

        private static bool Sees(StandardMatch match, string factionId, string ownerId, int id)
        {
            return string.Equals(factionId, ownerId, StringComparison.Ordinal) || match.CanSee(factionId, id);
        }
    }
}
