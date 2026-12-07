using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Runtime;
using Rts.Core;
using UnityEngine;

namespace Rts.Runtime
{
    // 陣営の色。陣営の並びの順に割り当て、並びが色の数より長ければ初めから繰り返す。
    // 陣営の色を Look に持たず core の色の組 (TeamPalette.Sides) から取るのは、設定で色を見分けにくい人向けの組に替えたときに、陣営の色がそろって替わるようにするため。
    public static class Palette
    {
        public static TeamPalette Teams => TeamPalette.For(AppliedControlSettings.Current.Palette);

        public static IReadOnlyList<Color> FactionColors => Array.AsReadOnly(FactionColorsOf(Teams));

        public static Color Faction(Game game, string factionId)
        {
            return Faction(Teams, game, factionId);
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

        internal static int IndexOf<T>(IReadOnlyList<T> items, string id, Func<T, string> idOf, string what)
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
