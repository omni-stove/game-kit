using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Runtime;
using Rts.Core;
using UnityEngine;

namespace Rts.Runtime
{
    // 仮の形 (StandInShapes) とミニマップの色。差し替えたプレハブには付けない。
    // 地形と陣営の色は JSON の並びの順に割り当て、並びが色の数より長ければ初めから繰り返す。visualId で決めないのは、visualId を書かない種類どうしも見分けられるようにするため。
    public static class Palette
    {
        public static readonly IReadOnlyList<Color> TerrainColors = Array.AsReadOnly(new[]
        {
            new Color(0.55f, 0.72f, 0.4f),
            new Color(0.45f, 0.42f, 0.4f),
            new Color(0.25f, 0.45f, 0.85f),
            new Color(0.85f, 0.8f, 0.55f),
            new Color(0.2f, 0.45f, 0.22f),
            new Color(0.6f, 0.3f, 0.6f),
        });

        // 陣営の色は core の色の組 (TeamPalette.Sides) から取る。色を見分けにくい人向けの組に替えたときも陣営の色がそろって替わるようにするため。
        public static readonly IReadOnlyList<Color> FactionColors = Array.AsReadOnly(FactionColorsOf(TeamPalette.Standard));

        public static readonly Color SiteColor = new Color(0.95f, 0.8f, 0.25f);
        public static readonly Color RingColor = new Color(0.4f, 1f, 0.45f);
        public static readonly Color FogColor = new Color(0.03f, 0.03f, 0.05f);
        public static readonly Color LandmarkColor = new Color(1f, 1f, 1f);
        public static readonly Color BarColor = new Color(0.3f, 0.95f, 0.4f);
        public static readonly Color PlacementColor = new Color(0.4f, 1f, 0.45f);
        public static readonly Color BlockedPlacementColor = new Color(1f, 0.3f, 0.25f);

        // 見たことはあるが今は見えていないマスの地形に掛ける明るさ。
        public const float ExploredShade = 0.45f;

        public static Color Terrain(Content content, string terrainId)
        {
            _ = content ?? throw new ArgumentNullException(nameof(content));
            return TerrainColors[IndexOf(content.Terrain.Items, terrainId, t => t.Id, "terrain") % TerrainColors.Count];
        }

        // 試合に出ている陣営の何番目かで決める。
        public static Color Faction(Game game, string factionId)
        {
            return Faction(TeamPalette.Standard, game, factionId);
        }

        public static Color Faction(TeamPalette teams, Game game, string factionId)
        {
            _ = teams ?? throw new ArgumentNullException(nameof(teams));
            _ = game ?? throw new ArgumentNullException(nameof(game));
            return teams.SideColor(IndexOf(game.Factions, factionId, f => f.Id, "faction")).ToUnity();
        }

        public static Color[] FactionColorsOf(TeamPalette teams)
        {
            _ = teams ?? throw new ArgumentNullException(nameof(teams));
            var colors = new Color[teams.Sides.Count];
            for (var i = 0; i < colors.Length; i++)
            {
                colors[i] = teams.Sides[i].ToUnity();
            }

            return colors;
        }

        public static Color Shade(Color color, float shade)
        {
            return new Color(color.r * shade, color.g * shade, color.b * shade, color.a);
        }

        private static int IndexOf<T>(IReadOnlyList<T> items, string id, Func<T, string> idOf, string what)
        {
            for (var i = 0; i < items.Count; i++)
            {
                if (string.Equals(idOf(items[i]), id, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            throw new ArgumentException(what + " '" + id + "' is not in this match", nameof(id));
        }
    }
}
