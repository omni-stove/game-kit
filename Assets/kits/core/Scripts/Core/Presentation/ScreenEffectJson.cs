using System.Collections.Generic;

namespace GameKit.Core
{
    public static class ScreenEffectJson
    {
        public const string ResourcePath = "Tuning/screen-effects";

        public const string PulsesItem = "pulses";
        public const string MotionBlurDecayItem = "motionBlurDecay";
        public const string RadialBlurDecayItem = "radialBlurDecay";
        public const string ChromaticAberrationDecayItem = "chromaticAberrationDecay";
        public const string VignetteDecayItem = "vignetteDecay";
        public const string LensDistortionDecayItem = "lensDistortionDecay";
        public const string FlashDecayItem = "flashDecay";
        public const string DepthOfFieldDecayItem = "depthOfFieldDecay";

        public const string IdItem = "id";
        public const string MotionBlurItem = "motionBlur";
        public const string RadialBlurItem = "radialBlur";
        public const string ChromaticAberrationItem = "chromaticAberration";
        public const string VignetteItem = "vignette";
        public const string LensDistortionItem = "lensDistortion";
        public const string FlashItem = "flash";
        public const string DepthOfFieldItem = "depthOfField";

        private const string _kind = "screen effect JSON";

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[]
        {
            PulsesItem,
            MotionBlurDecayItem,
            RadialBlurDecayItem,
            ChromaticAberrationDecayItem,
            VignetteDecayItem,
            LensDistortionDecayItem,
            FlashDecayItem,
            DepthOfFieldDecayItem,
        };

        public static IReadOnlyList<string> PulseItemNames { get; } = new[]
        {
            IdItem,
            MotionBlurItem,
            RadialBlurItem,
            ChromaticAberrationItem,
            VignetteItem,
            LensDistortionItem,
            FlashItem,
            DepthOfFieldItem,
        };

        public static ScreenEffectSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var pulses = SpecJsonReader.ReadList(fields, PulsesItem, PulseItemNames, ReadPulse);
                var motionBlurDecay = fields.ReadFloat(MotionBlurDecayItem, ScreenEffectSpec.DefaultMotionBlurDecay);
                var radialBlurDecay = fields.ReadFloat(RadialBlurDecayItem, ScreenEffectSpec.DefaultRadialBlurDecay);
                var chromaticAberrationDecay = fields.ReadFloat(ChromaticAberrationDecayItem, ScreenEffectSpec.DefaultChromaticAberrationDecay);
                var vignetteDecay = fields.ReadFloat(VignetteDecayItem, ScreenEffectSpec.DefaultVignetteDecay);
                var lensDistortionDecay = fields.ReadFloat(LensDistortionDecayItem, ScreenEffectSpec.DefaultLensDistortionDecay);
                var flashDecay = fields.ReadFloat(FlashDecayItem, ScreenEffectSpec.DefaultFlashDecay);
                var depthOfFieldDecay = fields.ReadFloat(DepthOfFieldDecayItem, ScreenEffectSpec.DefaultDepthOfFieldDecay);
                return SpecJsonReader.Build(
                    fields,
                    ItemNames,
                    () => new ScreenEffectSpec(
                        pulses,
                        motionBlurDecay,
                        radialBlurDecay,
                        chromaticAberrationDecay,
                        vignetteDecay,
                        lensDistortionDecay,
                        flashDecay,
                        depthOfFieldDecay));
            });
        }

        private static ScreenEffectPulse ReadPulse(ServerDataJson.Fields entry)
        {
            var id = SpecJsonReader.RequireText(entry, IdItem);
            return new ScreenEffectPulse(
                id,
                entry.ReadFloat(MotionBlurItem, 0f),
                entry.ReadFloat(RadialBlurItem, 0f),
                entry.ReadFloat(ChromaticAberrationItem, 0f),
                entry.ReadFloat(VignetteItem, 0f),
                entry.ReadFloat(LensDistortionItem, 0f),
                entry.ReadFloat(FlashItem, 0f),
                entry.ReadFloat(DepthOfFieldItem, 0f));
        }
    }
}
