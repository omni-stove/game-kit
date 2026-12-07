using System.Collections.Generic;

namespace GameKit.Core
{
    public static class OverheadCameraJson
    {
        public const string ResourcePath = "Tuning/overhead-camera";

        public const string PanSpeedItem = "panSpeed";
        public const string EdgePanPixelsItem = "edgePanPixels";
        public const string RotateSpeedItem = "rotateSpeed";
        public const string ZoomStepItem = "zoomStep";
        public const string MinDistanceItem = "minDistance";
        public const string MaxDistanceItem = "maxDistance";
        public const string StartDistanceItem = "startDistance";
        public const string PitchItem = "pitch";
        public const string BoundsMarginItem = "boundsMargin";

        private const string _kind = "overhead camera JSON";

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[]
        {
            PanSpeedItem,
            EdgePanPixelsItem,
            RotateSpeedItem,
            ZoomStepItem,
            MinDistanceItem,
            MaxDistanceItem,
            StartDistanceItem,
            PitchItem,
            BoundsMarginItem,
        };

        public static OverheadCameraSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var panSpeed = fields.ReadFloat(PanSpeedItem, OverheadCameraSpec.DefaultPanSpeed);
                var edgePanPixels = fields.ReadFloat(EdgePanPixelsItem, OverheadCameraSpec.DefaultEdgePanPixels);
                var rotateSpeed = fields.ReadFloat(RotateSpeedItem, OverheadCameraSpec.DefaultRotateSpeed);
                var zoomStep = fields.ReadFloat(ZoomStepItem, OverheadCameraSpec.DefaultZoomStep);
                var minDistance = fields.ReadFloat(MinDistanceItem, OverheadCameraSpec.DefaultMinDistance);
                var maxDistance = fields.ReadFloat(MaxDistanceItem, OverheadCameraSpec.DefaultMaxDistance);
                var startDistance = fields.ReadFloat(StartDistanceItem, OverheadCameraSpec.DefaultStartDistance);
                var pitch = fields.ReadFloat(PitchItem, OverheadCameraSpec.DefaultPitch);
                var boundsMargin = fields.ReadFloat(BoundsMarginItem, OverheadCameraSpec.DefaultBoundsMargin);
                return SpecJsonReader.Build(fields, ItemNames, () => new OverheadCameraSpec(
                    panSpeed, edgePanPixels, rotateSpeed, zoomStep, minDistance, maxDistance, startDistance, pitch, boundsMargin));
            });
        }
    }
}
