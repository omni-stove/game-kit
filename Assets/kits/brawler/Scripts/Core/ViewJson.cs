using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Brawler.Core
{
    public static class ViewJson
    {
        public const string CameraHeightItem = "cameraHeight";
        public const string CameraDistanceItem = "cameraDistance";
        public const string LookHeightItem = "lookHeight";
        public const string FieldOfViewItem = "fieldOfView";
        public const string FollowSharpnessItem = "followSharpness";
        public const string HitPulseItem = "hitPulse";
        public const string SpecialPulseItem = "specialPulse";
        public const string NearClipItem = "nearClip";
        public const string FarClipItem = "farClip";
        public const string DownTiltItem = "downTilt";
        public const string LaunchedTiltItem = "launchedTilt";
        public const string GroundThicknessItem = "groundThickness";
        public const string GroundFrontItem = "groundFront";
        public const string BackdropGapItem = "backdropGap";
        public const string BackdropHeightItem = "backdropHeight";
        public const string PropSizeItem = "propSize";
        public const string PickupSizeItem = "pickupSize";
        public const string FlipbookItem = "flipbook";

        private const string _kind = "brawler view JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[]
        {
            CameraHeightItem,
            CameraDistanceItem,
            LookHeightItem,
            FieldOfViewItem,
            FollowSharpnessItem,
            HitPulseItem,
            SpecialPulseItem,
            HealthBarJson.Item,
            NearClipItem,
            FarClipItem,
            DownTiltItem,
            LaunchedTiltItem,
            GroundThicknessItem,
            GroundFrontItem,
            BackdropGapItem,
            BackdropHeightItem,
            PropSizeItem,
            PickupSizeItem,
            FlipbookItem,
        };

        public static ViewSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var healthBar = HealthBarJson.Read(fields, ViewSpec.DefaultHealthBar);
                var flipbook = FlipbookStateMapJson.Read(fields, FlipbookItem, ViewSpec.DefaultFlipbook);
                return SpecJsonReader.Build(fields, ItemNames, () => new ViewSpec(
                    fields.ReadFloat(CameraHeightItem, ViewSpec.DefaultCameraHeight),
                    fields.ReadFloat(CameraDistanceItem, ViewSpec.DefaultCameraDistance),
                    fields.ReadFloat(LookHeightItem, ViewSpec.DefaultLookHeight),
                    fields.ReadFloat(FieldOfViewItem, ViewSpec.DefaultFieldOfView),
                    fields.ReadFloat(FollowSharpnessItem, ViewSpec.DefaultFollowSharpness),
                    fields.ReadString(HitPulseItem, ViewSpec.DefaultHitPulse),
                    fields.ReadString(SpecialPulseItem, ViewSpec.DefaultSpecialPulse),
                    healthBar,
                    fields.ReadFloat(NearClipItem, ViewSpec.DefaultNearClip),
                    fields.ReadFloat(FarClipItem, ViewSpec.DefaultFarClip),
                    fields.ReadFloat(DownTiltItem, ViewSpec.DefaultDownTilt),
                    fields.ReadFloat(LaunchedTiltItem, ViewSpec.DefaultLaunchedTilt),
                    fields.ReadFloat(GroundThicknessItem, ViewSpec.DefaultGroundThickness),
                    fields.ReadFloat(GroundFrontItem, ViewSpec.DefaultGroundFront),
                    fields.ReadFloat(BackdropGapItem, ViewSpec.DefaultBackdropGap),
                    fields.ReadFloat(BackdropHeightItem, ViewSpec.DefaultBackdropHeight),
                    fields.ReadFloat(PropSizeItem, ViewSpec.DefaultPropSize),
                    fields.ReadFloat(PickupSizeItem, ViewSpec.DefaultPickupSize),
                    flipbook));
            });
        }

        // 見え方の誤りで遊べなくならないよう、読めなければ既定値で続け、理由を problems に 1 行残す (呼ぶ側がログに出す)。text が null なら見つからなかった。
        public static ViewSpec Read(string text, string sourceName, ICollection<string> problems)
        {
            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }

            return ContentSourceReader.ReadOr(new ContentSource(text, sourceName), Parse, ViewSpec.Default, Log.Tag, problems);
        }
    }
}
