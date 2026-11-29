using System.Globalization;

namespace GameKit.Core
{
    // 書式を 1 か所に置くのは、smoke とテストがログの行を同じ関数で作って突き合わせるため。
    public static class WeatherLog
    {
        public const string LogTag = "[Weather]";

        public const string RulesSource = "rules";

        public const string MapSource = "map";

        public const string WeatherIdItem = "weatherId";

        public const string TimeOfDayIdItem = "timeOfDayId";

        public static string Applied(string origin, WeatherChoice choice, string weatherId, string timeOfDayId)
        {
            return string.Format(
                CultureInfo.InvariantCulture,
                "{0} applied from={1} weather={2} timeOfDay={3} hours={4} fog={5} rain={6} wind={7} sun={8} requested={9}/{10}",
                LogTag,
                origin,
                choice.Weather.Id,
                choice.TimeOfDay.Id,
                choice.TimeOfDayHours,
                choice.FogDensity,
                choice.RainIntensity,
                choice.WindStrength,
                choice.SunIntensity,
                Requested(weatherId),
                Requested(timeOfDayId));
        }

        // 一覧に無い Id は既定へ下がって試合は続くので、書き間違いに気づけるよう 1 度だけ知らせる。
        public static string UnknownId(string item, string id, string fallback)
        {
            return string.Format(
                CultureInfo.InvariantCulture,
                "{0} {1} '{2}' is not in the weather presets; using '{3}' instead",
                LogTag, item, id, fallback);
        }

        public static string NoController(string weatherId, string timeOfDayId)
        {
            return string.Format(
                CultureInfo.InvariantCulture,
                "{0} the rules chose {1}/{2} but the scene has no WeatherController; the sky stays as the scene made it",
                LogTag, Requested(weatherId), Requested(timeOfDayId));
        }

        public static string TuningRejected(string reason)
        {
            return string.Format(CultureInfo.InvariantCulture, "{0} {1}; using the default values instead", LogTag, reason);
        }

        // 天候の Id を持たないアセットを配線しても試合は止めず、マップの既定の空で続ける。
        public static string NotWeatherRules(string assetName, string typeName)
        {
            return string.Format(
                CultureInfo.InvariantCulture,
                "{0} the rules asset '{1}' ({2}) does not implement IWeatherRules; using the map's weather instead",
                LogTag, assetName, typeName);
        }

        private static string Requested(string id)
        {
            return WeatherChoice.IsUnset(id) ? "-" : id.Trim();
        }
    }
}
