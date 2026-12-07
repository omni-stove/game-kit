using System.Collections.Generic;
using System.Globalization;

namespace GameKit.Core
{
    public static class TimeOfDayJson
    {
        public const string ResourcePath = "Tuning/time-of-day";

        public const string DayLengthSecondsItem = "dayLengthSeconds";
        public const string StartHoursItem = "startHours";
        public const string PausedItem = "paused";
        public const string KeyframesItem = "keyframes";

        public const string HoursItem = "hours";
        public const string ColorItem = "color";
        public const string IntensityItem = "intensity";
        public const string PitchDegreesItem = "pitchDegrees";
        public const string YawDegreesItem = "yawDegrees";
        public const string NightItem = "night";

        private const string _kind = "time of day JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[]
        {
            DayLengthSecondsItem,
            StartHoursItem,
            PausedItem,
            KeyframesItem,
        };

        public static IReadOnlyList<string> KeyframeItemNames { get; } = new[]
        {
            HoursItem,
            ColorItem,
            IntensityItem,
            PitchDegreesItem,
            YawDegreesItem,
            NightItem,
        };

        public static TimeOfDaySpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var dayLength = fields.ReadFloat(DayLengthSecondsItem, TimeOfDaySpec.DefaultDayLengthSeconds);
                var startHours = fields.ReadFloat(StartHoursItem, TimeOfDaySpec.DefaultStartHours);
                var paused = fields.ReadBool(PausedItem, TimeOfDaySpec.DefaultPaused);
                var keyframes = SpecJsonReader.ReadList(fields, KeyframesItem, KeyframeItemNames, ReadKeyframe);
                return SpecJsonReader.Build(fields, ItemNames, () => new TimeOfDaySpec(dayLength, startHours, paused, keyframes));
            });
        }

        // 光の項目は一緒に決めて初めて 1 つの光になるので、既定値で埋めずにすべて書かせる。夜かどうかは光でないので、書かなければ昼とする。
        private static TimeOfDayKeyframe ReadKeyframe(ServerDataJson.Fields entry)
        {
            var hours = RequireFloat(entry, HoursItem);
            var color = RequireColor(entry, ColorItem);
            var intensity = RequireFloat(entry, IntensityItem);
            var pitch = RequireFloat(entry, PitchDegreesItem);
            var yaw = RequireFloat(entry, YawDegreesItem);
            var night = entry.ReadBool(NightItem, false);
            return new TimeOfDayKeyframe(hours, color, intensity, pitch, yaw, night);
        }

        private static float RequireFloat(ServerDataJson.Fields entry, string name)
        {
            return entry.ToFloat(entry.ItemPath(name), entry.Require(name));
        }

        // PaletteColor は成分を r・g・b の名前で断るので、項目の何番目かを示せるようここで先に検める。
        // 天候の JSON も同じ書き方の色を読むので、同じ断り方になるようここの 1 つを使わせる。
        internal static PaletteColor RequireColor(ServerDataJson.Fields entry, string name)
        {
            var item = entry.ItemPath(name);
            var node = entry.Require(name);
            if (node.Kind != JsonNodeKind.Array)
            {
                throw entry.Invalid(item, node, "must be an array of 3 numbers (r, g, b) from 0 to 1, but is " + node.Describe());
            }

            if (node.Elements.Count != 3)
            {
                throw entry.Invalid(
                    item, node, "must have 3 numbers (r, g, b), but has " + node.Elements.Count.ToString(CultureInfo.InvariantCulture));
            }

            var components = new float[3];
            for (var i = 0; i < components.Length; i++)
            {
                var path = item + "[" + i.ToString(CultureInfo.InvariantCulture) + "]";
                var element = node.Elements[i];
                var value = entry.ToFloat(path, element);
                if (!(value >= 0f && value <= 1f))
                {
                    throw entry.Invalid(path, element, "must be from 0 to 1, but is " + element.Text);
                }

                components[i] = value;
            }

            return new PaletteColor(components[0], components[1], components[2]);
        }
    }
}
