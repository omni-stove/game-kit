using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Rts.Core
{
    public static class ViewJson
    {
        public const string PanSpeedItem = "panSpeed";
        public const string EdgePanPixelsItem = "edgePanPixels";
        public const string RotateSpeedItem = "rotateSpeed";
        public const string ZoomStepItem = "zoomStep";
        public const string MinDistanceItem = "minDistance";
        public const string MaxDistanceItem = "maxDistance";
        public const string StartDistanceItem = "startDistance";
        public const string PitchItem = "pitch";
        public const string BoundsMarginItem = "boundsMargin";
        public const string DragPixelsItem = "dragPixels";
        public const string DoubleClickSecondsItem = "doubleClickSeconds";
        public const string PickRadiusItem = "pickRadius";
        public const string MinimapSizeItem = "minimapSize";
        public const string MinimapMarginItem = "minimapMargin";

        private const string _kind = "rts view JSON";

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[]
        {
            PanSpeedItem, EdgePanPixelsItem, RotateSpeedItem, ZoomStepItem, MinDistanceItem, MaxDistanceItem, StartDistanceItem, PitchItem,
            BoundsMarginItem, DragPixelsItem, DoubleClickSecondsItem, PickRadiusItem, MinimapSizeItem, MinimapMarginItem,
        };

        public static ViewSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var panSpeed = fields.ReadFloat(PanSpeedItem, ViewSpec.DefaultPanSpeed);
                var edgePanPixels = fields.ReadFloat(EdgePanPixelsItem, ViewSpec.DefaultEdgePanPixels);
                var rotateSpeed = fields.ReadFloat(RotateSpeedItem, ViewSpec.DefaultRotateSpeed);
                var zoomStep = fields.ReadFloat(ZoomStepItem, ViewSpec.DefaultZoomStep);
                var minDistance = fields.ReadFloat(MinDistanceItem, ViewSpec.DefaultMinDistance);
                var maxDistance = fields.ReadFloat(MaxDistanceItem, ViewSpec.DefaultMaxDistance);
                var startDistance = fields.ReadFloat(StartDistanceItem, ViewSpec.DefaultStartDistance);
                var pitch = fields.ReadFloat(PitchItem, ViewSpec.DefaultPitch);
                var boundsMargin = fields.ReadFloat(BoundsMarginItem, ViewSpec.DefaultBoundsMargin);
                var dragPixels = fields.ReadFloat(DragPixelsItem, ViewSpec.DefaultDragPixels);
                var doubleClickSeconds = fields.ReadFloat(DoubleClickSecondsItem, ViewSpec.DefaultDoubleClickSeconds);
                var pickRadius = fields.ReadFloat(PickRadiusItem, ViewSpec.DefaultPickRadius);
                var minimapSize = fields.ReadFloat(MinimapSizeItem, ViewSpec.DefaultMinimapSize);
                var minimapMargin = fields.ReadFloat(MinimapMarginItem, ViewSpec.DefaultMinimapMargin);
                return SpecJsonReader.Build(fields, ItemNames, () => new ViewSpec(
                    panSpeed, edgePanPixels, rotateSpeed, zoomStep, minDistance, maxDistance, startDistance, pitch,
                    boundsMargin, dragPixels, doubleClickSeconds, pickRadius, minimapSize, minimapMargin));
            });
        }

        // 読めなければ既定値に戻す。調整値の誤りで遊べなくならないよう止めずに続け、誤りは problems に残す。
        public static ViewSpec Read(ContentSource source, ICollection<string> problems)
        {
            _ = problems ?? throw new ArgumentNullException(nameof(problems));
            if (!source.Found)
            {
                problems.Add(Log.SourceMissing(source.Name));
                return ViewSpec.Default;
            }

            try
            {
                return Parse(source.Text, source.Name);
            }
            catch (TuningJsonException e)
            {
                problems.Add(Log.SourceRejected(e.Message));
                return ViewSpec.Default;
            }
        }
    }
}
