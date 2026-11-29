using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Runtime;
using UnityEngine;

namespace GameKit.Samples.Minimal
{
    // 色覚のモードは core の設定 (ControlSettings.Accessibility) に保存し、モードごとの陣営の色は palettes.json から引く。
    public sealed class MinimalColors
    {
        // シューターの設定 (Shooter.ControlSettings) と別のキーにし、同じプロジェクトに入れても互いの色覚を読まないようにする。
        public const string DefaultSettingsKey = "GameKit.Minimal.ControlSettings";

        private static readonly ColorVisionMode[] _order =
        {
            ColorVisionMode.None,
            ColorVisionMode.Protan,
            ColorVisionMode.Deutan,
            ColorVisionMode.Tritan,
        };

        private readonly IReadOnlyList<TeamPalette> _palettes;

        public MinimalColors(IReadOnlyList<TeamPalette> palettes, string settingsKey = DefaultSettingsKey)
        {
            _palettes = palettes ?? throw new ArgumentNullException(nameof(palettes));
            Store = new ControlSettingsStore(settingsKey);
            Settings = Store.Load();
        }

        public event Action Changed;

        public ControlSettingsStore Store { get; }

        public ControlSettings Settings { get; private set; }

        public ColorVisionMode Mode => Settings.Accessibility.ColorVision;

        public TeamPalette Palette => TeamPalette.For(Settings.Palette, Mode, _palettes);

        public Color Friendly => ToColor(Palette.Friendly);

        public Color Enemy => ToColor(Palette.Enemy);

        public static ColorVisionMode Next(ColorVisionMode mode)
        {
            var at = Array.IndexOf(_order, mode);
            if (at < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(mode), mode, "not a color vision mode");
            }

            return _order[(at + 1) % _order.Length];
        }

        public static Color ToColor(PaletteColor color)
        {
            return new Color(color.R, color.G, color.B);
        }

        public ColorVisionMode SelectNext()
        {
            var next = Next(Mode);
            Select(next);
            return next;
        }

        public void Select(ColorVisionMode mode)
        {
            var settings = Settings.WithAccessibility(Settings.Accessibility.WithColorVision(mode));
            Store.Save(settings);
            Settings = settings;
            Changed?.Invoke();
        }
    }
}
