using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class WeatherSpec
    {
        public const string ClearNoonId = "clear-noon";
        public const string OvercastDuskId = "overcast-dusk";
        public const string StormNightId = "storm-night";

        public const string DefaultPresetId = ClearNoonId;

        public const float DefaultRainHeight = 15f;

        public const float DefaultRainFallSpeed = 20f;

        public const float DefaultRainAreaSize = 40f;

        public static IReadOnlyList<WeatherPreset> DefaultPresets { get; } = new[]
        {
            new WeatherPreset(
                ClearNoonId, "weather.clear-noon", 12f, 0f, 0f, 0.1f,
                new PaletteColor(0.5f, 0.5f, 0.52f), new PaletteColor(0.7f, 0.72f, 0.75f)),
            new WeatherPreset(
                OvercastDuskId, "weather.overcast-dusk", 18.5f, 0.02f, 0f, 0.4f,
                new PaletteColor(0.28f, 0.23f, 0.28f), new PaletteColor(0.46f, 0.37f, 0.37f)),
            new WeatherPreset(
                StormNightId, "weather.storm-night", 23f, 0.05f, 1f, 1f,
                new PaletteColor(0.09f, 0.09f, 0.13f), new PaletteColor(0.12f, 0.11f, 0.13f)),
        };

        public static WeatherSpec Default { get; } = new WeatherSpec();

        public WeatherSpec(
            IReadOnlyList<WeatherPreset> presets = null,
            string defaultPreset = null,
            float rainHeight = DefaultRainHeight,
            float rainFallSpeed = DefaultRainFallSpeed,
            float rainAreaSize = DefaultRainAreaSize)
        {
            Presets = presets == null ? DefaultPresets : SpecLists.UniqueById(presets, p => p.Id, nameof(presets));
            if (Presets.Count == 0)
            {
                throw new ArgumentException("presets must have at least one preset, since a map always needs a sky", nameof(presets));
            }

            // 書かなければ先頭を使うので、既定の Id を消した一覧でも読める。
            var chosen = defaultPreset == null
                ? SpecLists.FindById(Presets, p => p.Id, DefaultPresetId) ?? Presets[0]
                : SpecLists.FindById(Presets, p => p.Id, defaultPreset.Trim());
            DefaultPreset = chosen ?? throw new ArgumentException(
                "defaultPreset '" + defaultPreset + "' is not one of the presets (" + string.Join(", ", Ids(Presets)) + ")", nameof(defaultPreset));
            RainHeight = SpecGuard.PositiveFinite(rainHeight, nameof(rainHeight));
            RainFallSpeed = SpecGuard.PositiveFinite(rainFallSpeed, nameof(rainFallSpeed));
            RainAreaSize = SpecGuard.PositiveFinite(rainAreaSize, nameof(rainAreaSize));
        }

        public IReadOnlyList<WeatherPreset> Presets { get; }

        public WeatherPreset DefaultPreset { get; }

        public float RainHeight { get; }

        public float RainFallSpeed { get; }

        public float RainAreaSize { get; }

        public WeatherPreset Find(string id)
        {
            return SpecLists.FindById(Presets, p => p.Id, id);
        }

        // マップのルールが知らない Id を選んでも試合は止めず、既定の天候で続ける。
        public WeatherPreset FindOrDefault(string id)
        {
            return Find(id) ?? DefaultPreset;
        }

        private static IEnumerable<string> Ids(IReadOnlyList<WeatherPreset> presets)
        {
            foreach (var preset in presets)
            {
                yield return preset.Id;
            }
        }
    }

    public sealed class WeatherPreset
    {
        public const float HoursPerDay = 24f;

        // 光の色と強さを持たないのは、時刻ごとの光は TimeOfDaySpec のキーフレームに 1 か所で書くため。
        public WeatherPreset(
            string id,
            string nameKey,
            float timeOfDayHours,
            float fogDensity,
            float rainIntensity,
            float windStrength,
            PaletteColor ambientColor,
            PaletteColor fogColor)
        {
            Id = SpecLists.Id(id, nameof(id));
            DisplayNameKey = SpecGuard.NameKey(nameKey);
            if (!(timeOfDayHours >= 0f && timeOfDayHours < HoursPerDay))
            {
                throw new ArgumentOutOfRangeException(nameof(timeOfDayHours), timeOfDayHours, nameof(timeOfDayHours) + " must be at least 0 and less than 24");
            }

            TimeOfDayHours = timeOfDayHours;
            FogDensity = SpecGuard.Fraction(fogDensity, nameof(fogDensity));
            RainIntensity = SpecGuard.Fraction(rainIntensity, nameof(rainIntensity));
            WindStrength = SpecGuard.Fraction(windStrength, nameof(windStrength));
            AmbientColor = ambientColor;
            FogColor = fogColor;
        }

        public string Id { get; }

        public string DisplayNameKey { get; }

        public float TimeOfDayHours { get; }

        public float FogDensity { get; }

        public float RainIntensity { get; }

        public float WindStrength { get; }

        public PaletteColor AmbientColor { get; }

        public PaletteColor FogColor { get; }
    }
}
