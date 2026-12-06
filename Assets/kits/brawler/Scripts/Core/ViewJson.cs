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
        };

        public static ViewSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
                SpecJsonReader.Build(fields, ItemNames, () => new ViewSpec(
                    fields.ReadFloat(CameraHeightItem, ViewSpec.DefaultCameraHeight),
                    fields.ReadFloat(CameraDistanceItem, ViewSpec.DefaultCameraDistance),
                    fields.ReadFloat(LookHeightItem, ViewSpec.DefaultLookHeight),
                    fields.ReadFloat(FieldOfViewItem, ViewSpec.DefaultFieldOfView),
                    fields.ReadFloat(FollowSharpnessItem, ViewSpec.DefaultFollowSharpness),
                    fields.ReadString(HitPulseItem, ViewSpec.DefaultHitPulse),
                    fields.ReadString(SpecialPulseItem, ViewSpec.DefaultSpecialPulse))));
        }

        // 見え方の誤りで遊べなくならないよう、読めなければ既定値で続け、理由を problems に 1 行残す (呼ぶ側がログに出す)。text が null なら見つからなかった。
        public static ViewSpec Read(string text, string sourceName, ICollection<string> problems)
        {
            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }

            if (text == null)
            {
                problems.Add(Log.SourceMissing(sourceName ?? string.Empty));
                return ViewSpec.Default;
            }

            try
            {
                return Parse(text, sourceName);
            }
            catch (TuningJsonException e)
            {
                problems.Add(Log.SourceRejected(e.Message));
                return ViewSpec.Default;
            }
        }
    }
}
