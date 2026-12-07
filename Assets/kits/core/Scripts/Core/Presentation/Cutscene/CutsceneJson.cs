using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public static class CutsceneJson
    {
        public const string ResourcePath = "Tuning/cutscene";

        public const string IdItem = "id";
        public const string ShotsItem = "shots";
        public const string SkippableItem = "skippable";
        public const string UnskippableSecondsItem = "unskippableSeconds";
        public const string LocksInputItem = "locksInput";
        public const string TimeScaleReasonItem = "timeScaleReason";
        public const string SubtitlesItem = "subtitles";

        public const string FromAnchorIdItem = "fromAnchorId";
        public const string SecondsItem = "seconds";
        public const string LookAtAnchorIdItem = "lookAtAnchorId";
        public const string FovItem = "fov";
        public const string MotionItem = "motion";
        public const string BlendItem = "blend";
        public const string ShakeTraumaItem = "shakeTrauma";

        public const string KindItem = "kind";
        public const string AmountItem = "amount";

        public const string TextKeyItem = "textKey";
        public const string AtSecondsItem = "atSeconds";

        private const string _kind = "cutscene JSON";

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[]
        {
            IdItem, ShotsItem, SkippableItem, UnskippableSecondsItem, LocksInputItem, TimeScaleReasonItem, SubtitlesItem,
        };

        public static IReadOnlyList<string> ShotItemNames { get; } = new[]
        {
            IdItem, FromAnchorIdItem, SecondsItem, LookAtAnchorIdItem, FovItem, MotionItem, BlendItem, ShakeTraumaItem,
        };

        public static IReadOnlyList<string> MotionItemNames { get; } = new[] { KindItem, AmountItem };

        public static IReadOnlyList<string> BlendItemNames { get; } = new[] { KindItem, SecondsItem };

        public static IReadOnlyList<string> SubtitleItemNames { get; } = new[] { TextKeyItem, AtSecondsItem };

        public static CutsceneSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, ReadFields);
        }

        // 1 本のカットを読む。fields は ItemNames を知っている項目として作っておく。
        public static CutsceneSpec ReadFields(ServerDataJson.Fields fields)
        {
            if (fields == null)
            {
                throw new ArgumentNullException(nameof(fields));
            }

            var id = SpecJsonReader.RequireText(fields, IdItem);
            fields.Require(ShotsItem);
            var shots = SpecJsonReader.ReadList(fields, ShotsItem, ShotItemNames, ReadShot);
            var skippable = fields.ReadBool(SkippableItem, CutsceneSpec.DefaultSkippable);
            var unskippableSeconds = fields.ReadFloat(UnskippableSecondsItem, CutsceneSpec.DefaultUnskippableSeconds);
            var locksInput = fields.ReadBool(LocksInputItem, CutsceneSpec.DefaultLocksInput);
            var timeScaleReason = fields.ReadString(TimeScaleReasonItem, CutsceneSpec.DefaultTimeScaleReason);
            var subtitles = SpecJsonReader.ReadList(fields, SubtitlesItem, SubtitleItemNames, ReadSubtitle);
            return SpecJsonReader.Build(
                fields,
                ItemNames,
                () => new CutsceneSpec(id, shots, skippable, unskippableSeconds, locksInput, timeScaleReason, subtitles));
        }

        private static CameraShot ReadShot(ServerDataJson.Fields entry)
        {
            var id = SpecJsonReader.RequireText(entry, IdItem);
            var fromAnchorId = SpecJsonReader.RequireText(entry, FromAnchorIdItem);
            var seconds = entry.ToFloat(entry.ItemPath(SecondsItem), entry.Require(SecondsItem));
            var lookAtAnchorId = entry.ReadString(LookAtAnchorIdItem, null);
            var fov = entry.ReadFloat(FovItem, CameraShot.DefaultFov);
            var motion = ReadMotion(entry.Object(MotionItem, MotionItemNames));
            var blend = ReadBlend(entry.Object(BlendItem, BlendItemNames));
            var shakeTrauma = entry.ReadFloat(ShakeTraumaItem, CameraShot.DefaultShakeTrauma);
            return new CameraShot(id, fromAnchorId, seconds, lookAtAnchorId, fov, motion, blend, shakeTrauma);
        }

        // 動きとブレンドは種類で量の意味が変わるので、囲みを書いたら種類も書かせる。
        private static CameraShotMotion ReadMotion(ServerDataJson.Fields motion)
        {
            if (motion == null)
            {
                return null;
            }

            var kind = motion.ToEnum<CameraShotMotionKind>(motion.ItemPath(KindItem), motion.Require(KindItem));
            var amount = motion.ReadFloat(AmountItem, CameraShotMotion.DefaultAmount);
            return SpecJsonReader.Build(motion, MotionItemNames, () => new CameraShotMotion(kind, amount));
        }

        private static CameraBlend ReadBlend(ServerDataJson.Fields blend)
        {
            if (blend == null)
            {
                return null;
            }

            var kind = blend.ToEnum<CameraBlendKind>(blend.ItemPath(KindItem), blend.Require(KindItem));
            var seconds = blend.ReadFloat(SecondsItem, kind == CameraBlendKind.Cut ? 0f : CameraBlend.DefaultSeconds);
            return SpecJsonReader.Build(blend, BlendItemNames, () => new CameraBlend(kind, seconds));
        }

        private static CutsceneSubtitle ReadSubtitle(ServerDataJson.Fields entry)
        {
            var textKey = SpecJsonReader.RequireText(entry, TextKeyItem);
            var atSeconds = entry.ToFloat(entry.ItemPath(AtSecondsItem), entry.Require(AtSecondsItem));
            return new CutsceneSubtitle(textKey, atSeconds);
        }
    }
}
