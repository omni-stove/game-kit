using System;

namespace GameKit.Core
{
    public readonly struct WeatherChoice : IEquatable<WeatherChoice>
    {
        public WeatherChoice(WeatherPreset weather, WeatherPreset timeOfDay, bool weatherFromRules, bool timeOfDayFromRules)
        {
            Weather = weather ?? throw new ArgumentNullException(nameof(weather));
            TimeOfDay = timeOfDay ?? throw new ArgumentNullException(nameof(timeOfDay));
            WeatherFromRules = weatherFromRules;
            TimeOfDayFromRules = timeOfDayFromRules;
        }

        public WeatherPreset Weather { get; }

        public WeatherPreset TimeOfDay { get; }

        public bool WeatherFromRules { get; }

        public bool TimeOfDayFromRules { get; }

        public float TimeOfDayHours => TimeOfDay.TimeOfDayHours;

        // 色を天候の組でなく時刻の組から引くのは、夜の暗さは雨や霧の濃さでなく時刻で決まるため。
        public PaletteColor AmbientColor => TimeOfDay.AmbientColor;

        public PaletteColor FogColor => TimeOfDay.FogColor;

        public float FogDensity => Weather.FogDensity;

        public float RainIntensity => Weather.RainIntensity;

        public float WindStrength => Weather.WindStrength;

        // 日の出と日の入りの時刻は時刻の進め役と同じキーフレームから取り、色と向きと夜の判定を食い違わせない。
        public bool IsNightIn(TimeOfDaySpec timeOfDay)
        {
            return Required(timeOfDay).IsNightAt(TimeOfDayHours);
        }

        public TimeOfDayLight LightIn(TimeOfDaySpec timeOfDay)
        {
            return Required(timeOfDay).LightAt(TimeOfDayHours);
        }

        // ルールの Id が一覧に無ければ試合は止めずにマップの既定へ、それも無ければ一覧の既定へ下がる。
        // 時刻を書かなければ天候の組の時刻を使うので、天候の Id だけでも 1 つの空になる。
        public static WeatherChoice Choose(WeatherSpec spec, string weatherId, string timeOfDayId, string mapWeatherId = null, string mapTimeOfDayId = null)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            var ruleWeather = spec.Find(Trimmed(weatherId));
            var weather = ruleWeather ?? spec.Find(Trimmed(mapWeatherId)) ?? spec.DefaultPreset;
            var ruleTime = spec.Find(Trimmed(timeOfDayId));
            var time = ruleTime ?? spec.Find(Trimmed(mapTimeOfDayId)) ?? weather;
            return new WeatherChoice(weather, time, ruleWeather != null, ruleTime != null);
        }

        public static bool operator ==(WeatherChoice left, WeatherChoice right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(WeatherChoice left, WeatherChoice right)
        {
            return !left.Equals(right);
        }

        public static bool IsUnset(string id)
        {
            return string.IsNullOrWhiteSpace(id);
        }

        public bool Equals(WeatherChoice other)
        {
            return ReferenceEquals(Weather, other.Weather)
                && ReferenceEquals(TimeOfDay, other.TimeOfDay)
                && WeatherFromRules == other.WeatherFromRules
                && TimeOfDayFromRules == other.TimeOfDayFromRules;
        }

        public override bool Equals(object obj)
        {
            return obj is WeatherChoice other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                var hash = Weather == null ? 0 : Weather.GetHashCode();
                hash = (hash * 397) ^ (TimeOfDay == null ? 0 : TimeOfDay.GetHashCode());
                return (hash * 397) ^ ((WeatherFromRules ? 1 : 0) | (TimeOfDayFromRules ? 2 : 0));
            }
        }

        private static TimeOfDaySpec Required(TimeOfDaySpec timeOfDay)
        {
            return timeOfDay ?? throw new ArgumentNullException(nameof(timeOfDay));
        }

        private static string Trimmed(string id)
        {
            return IsUnset(id) ? null : id.Trim();
        }
    }
}
