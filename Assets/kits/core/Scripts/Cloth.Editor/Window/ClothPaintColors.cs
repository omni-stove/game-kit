using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameKit.Cloth.Editor
{
    public static class ClothPaintColors
    {
        public static readonly Color RangeOff = new Color(0.3f, 0.3f, 0.3f, 0.35f);
        public static readonly Color RangeOn = new Color(0.2f, 0.9f, 0.3f, 0.6f);
        public static readonly Color Fixed = new Color(0.15f, 0.35f, 1f, 0.6f);
        public static readonly Color Free = new Color(1f, 0.2f, 0.15f, 0.6f);

        public static Color For(ClothPaintLayer layer, float weight)
        {
            var t = Mathf.Clamp01(weight);
            switch (layer)
            {
                case ClothPaintLayer.Range:
                    return Color.Lerp(RangeOff, RangeOn, t);
                case ClothPaintLayer.Pin:
                    return Color.Lerp(Fixed, Free, t);
                default:
                    throw new ArgumentOutOfRangeException(nameof(layer), layer, "is not a paint layer");
            }
        }

        public static Color[] For(ClothPaintLayer layer, IReadOnlyList<float> weights)
        {
            if (weights == null)
            {
                throw new ArgumentNullException(nameof(weights));
            }

            var colors = new Color[weights.Count];
            for (var i = 0; i < colors.Length; i++)
            {
                colors[i] = For(layer, weights[i]);
            }

            return colors;
        }
    }
}
