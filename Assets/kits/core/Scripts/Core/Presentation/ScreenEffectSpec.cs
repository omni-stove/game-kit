using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class ScreenEffectSpec
    {
        public const string HitId = "hit";
        public const string ExplosionId = "explosion";
        public const string SpecialId = "special";

        public const float DefaultMotionBlurDecay = 3f;
        public const float DefaultRadialBlurDecay = 3f;
        public const float DefaultChromaticAberrationDecay = 2.5f;
        public const float DefaultVignetteDecay = 1.5f;
        public const float DefaultLensDistortionDecay = 3f;
        public const float DefaultFlashDecay = 4f;
        public const float DefaultDepthOfFieldDecay = 1f;

        public static IReadOnlyList<ScreenEffectPulse> DefaultPulses { get; } = new[]
        {
            new ScreenEffectPulse(HitId, chromaticAberration: 0.6f, vignette: 0.4f),
            new ScreenEffectPulse(ExplosionId, radialBlur: 0.5f, chromaticAberration: 0.5f, lensDistortion: 0.4f, flash: 0.8f),
            new ScreenEffectPulse(SpecialId, radialBlur: 0.7f, chromaticAberration: 0.3f, flash: 0.5f),
        };

        public static ScreenEffectSpec Default { get; } = new ScreenEffectSpec();

        private readonly float[] _decays;

        public ScreenEffectSpec(
            IReadOnlyList<ScreenEffectPulse> pulses = null,
            float motionBlurDecay = DefaultMotionBlurDecay,
            float radialBlurDecay = DefaultRadialBlurDecay,
            float chromaticAberrationDecay = DefaultChromaticAberrationDecay,
            float vignetteDecay = DefaultVignetteDecay,
            float lensDistortionDecay = DefaultLensDistortionDecay,
            float flashDecay = DefaultFlashDecay,
            float depthOfFieldDecay = DefaultDepthOfFieldDecay)
        {
            Pulses = SpecLists.UniqueById(pulses ?? DefaultPulses, p => p.Id, nameof(pulses));

            // 減衰が 0 だと pulse がいつまでも残って画面が戻らないので、正の値だけを受ける。
            _decays = new[]
            {
                SpecGuard.PositiveFinite(motionBlurDecay, nameof(motionBlurDecay)),
                SpecGuard.PositiveFinite(radialBlurDecay, nameof(radialBlurDecay)),
                SpecGuard.PositiveFinite(chromaticAberrationDecay, nameof(chromaticAberrationDecay)),
                SpecGuard.PositiveFinite(vignetteDecay, nameof(vignetteDecay)),
                SpecGuard.PositiveFinite(lensDistortionDecay, nameof(lensDistortionDecay)),
                SpecGuard.PositiveFinite(flashDecay, nameof(flashDecay)),
                SpecGuard.PositiveFinite(depthOfFieldDecay, nameof(depthOfFieldDecay)),
            };
        }

        public IReadOnlyList<ScreenEffectPulse> Pulses { get; }

        public float DecayPerSecond(ScreenEffectKind kind)
        {
            return _decays[ScreenEffectWeights.IndexOf(kind)];
        }

        public ScreenEffectPulse Find(string id)
        {
            return SpecLists.FindById(Pulses, p => p.Id, id);
        }
    }

    public sealed class ScreenEffectPulse
    {
        private readonly float[] _strengths;

        // pulse ごとに動かす効果は一部だけなので、書かない効果は 0 (動かさない) にする。
        public ScreenEffectPulse(
            string id,
            float motionBlur = 0f,
            float radialBlur = 0f,
            float chromaticAberration = 0f,
            float vignette = 0f,
            float lensDistortion = 0f,
            float flash = 0f,
            float depthOfField = 0f)
        {
            Id = SpecLists.Id(id, nameof(id));
            _strengths = new[]
            {
                SpecGuard.Fraction(motionBlur, nameof(motionBlur)),
                SpecGuard.Fraction(radialBlur, nameof(radialBlur)),
                SpecGuard.Fraction(chromaticAberration, nameof(chromaticAberration)),
                SpecGuard.Fraction(vignette, nameof(vignette)),
                SpecGuard.Fraction(lensDistortion, nameof(lensDistortion)),
                SpecGuard.Fraction(flash, nameof(flash)),
                SpecGuard.Fraction(depthOfField, nameof(depthOfField)),
            };
        }

        public string Id { get; }

        public float Strength(ScreenEffectKind kind)
        {
            return _strengths[ScreenEffectWeights.IndexOf(kind)];
        }
    }
}
