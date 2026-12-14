using System.Collections.Generic;

namespace GameKit.Core
{
    public static class LatencyCalibrationJson
    {
        public const string ResourcePath = "Tuning/latency-calibration";

        public const string MinTapsItem = "minTaps";
        public const string OutlierMsItem = "outlierMs";
        public const string MinOffsetMsItem = "minOffsetMs";
        public const string MaxOffsetMsItem = "maxOffsetMs";

        private const string _kind = "latency calibration JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { MinTapsItem, OutlierMsItem, MinOffsetMsItem, MaxOffsetMsItem };

        public static LatencyCalibrationSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var minTaps = fields.ReadInt(MinTapsItem, LatencyCalibrationSpec.DefaultMinTaps);
                var outlierMs = fields.ReadDouble(OutlierMsItem, LatencyCalibrationSpec.DefaultOutlierMs);
                var minOffsetMs = fields.ReadDouble(MinOffsetMsItem, LatencyCalibrationSpec.DefaultMinOffsetMs);
                var maxOffsetMs = fields.ReadDouble(MaxOffsetMsItem, LatencyCalibrationSpec.DefaultMaxOffsetMs);
                return SpecJsonReader.Build(fields, ItemNames, () => new LatencyCalibrationSpec(minTaps, outlierMs, minOffsetMs, maxOffsetMs));
            });
        }
    }
}
