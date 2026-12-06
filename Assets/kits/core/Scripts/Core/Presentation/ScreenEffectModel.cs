using System;

namespace GameKit.Core
{
    public sealed class ScreenEffectModel
    {
        private readonly float[] _pulses = new float[ScreenEffectWeights.KindCount];
        private readonly float[] _levels = new float[ScreenEffectWeights.KindCount];

        // 毎フレーム呼ばれるので、配列を作り直さずに使い回す。
        private readonly float[] _weights = new float[ScreenEffectWeights.KindCount];

        public ScreenEffectModel(ScreenEffectSpec spec)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
        }

        public ScreenEffectSpec Spec { get; }

        public static bool FollowsMotionScale(ScreenEffectKind kind)
        {
            return kind == ScreenEffectKind.MotionBlur
                || kind == ScreenEffectKind.RadialBlur
                || kind == ScreenEffectKind.LensDistortion;
        }

        public float PulseOf(ScreenEffectKind kind)
        {
            return _pulses[ScreenEffectWeights.IndexOf(kind)];
        }

        public float LevelOf(ScreenEffectKind kind)
        {
            return _levels[ScreenEffectWeights.IndexOf(kind)];
        }

        // 知らない Id はゲームを止めず、その出来事の画面効果だけを出さない。
        public bool Pulse(string pulseId)
        {
            var pulse = Spec.Find(pulseId);
            if (pulse == null)
            {
                return false;
            }

            for (var i = 0; i < ScreenEffectWeights.KindCount; i++)
            {
                // 足した分を 1 で止めておかないと、続けて受けたときに 1 を超えた分だけ戻るのが遅れる。
                _pulses[i] = Math.Min(1f, _pulses[i] + pulse.Strength((ScreenEffectKind)i));
            }

            return true;
        }

        public void SetLevel(ScreenEffectKind kind, float level)
        {
            _levels[ScreenEffectWeights.IndexOf(kind)] = SpecGuard.Fraction(level, nameof(level));
        }

        public ScreenEffectWeights Tick(float deltaSeconds, float motionScale, float flashScale)
        {
            SpecGuard.NonNegativeFinite(deltaSeconds, nameof(deltaSeconds));
            SpecGuard.Fraction(motionScale, nameof(motionScale));
            SpecGuard.Fraction(flashScale, nameof(flashScale));

            var weights = _weights;
            for (var i = 0; i < weights.Length; i++)
            {
                var kind = (ScreenEffectKind)i;
                _pulses[i] = Math.Max(0f, _pulses[i] - (Spec.DecayPerSecond(kind) * deltaSeconds));
                weights[i] = Math.Min(1f, Math.Max(_pulses[i], _levels[i])) * ScaleOf(kind, motionScale, flashScale);
            }

            return new ScreenEffectWeights(
                weights[(int)ScreenEffectKind.MotionBlur],
                weights[(int)ScreenEffectKind.RadialBlur],
                weights[(int)ScreenEffectKind.ChromaticAberration],
                weights[(int)ScreenEffectKind.Vignette],
                weights[(int)ScreenEffectKind.LensDistortion],
                weights[(int)ScreenEffectKind.Flash],
                weights[(int)ScreenEffectKind.DepthOfField]);
        }

        public void Reset()
        {
            Array.Clear(_pulses, 0, _pulses.Length);
            Array.Clear(_levels, 0, _levels.Length);
        }

        private static float ScaleOf(ScreenEffectKind kind, float motionScale, float flashScale)
        {
            if (FollowsMotionScale(kind))
            {
                return motionScale;
            }

            return kind == ScreenEffectKind.Flash ? flashScale : 1f;
        }
    }
}
