using System;
using UnityEngine;

namespace GameKit.Samples.Minimal
{
    // 差し替えの音が空のときの仮の音。音のファイルを同梱しないのは、core のサンプルにゲームの素材を持たせないため。
    public static class MinimalSounds
    {
        public const int SampleRate = 44100;

        public const float HitFrequency = 660f;

        public const float HitSeconds = 0.08f;

        public const float HitAmplitude = 0.4f;

        private static AudioClip _hit;

        public static AudioClip Hit()
        {
            if (_hit != null)
            {
                return _hit;
            }

            _hit = Tone("MinimalHit", HitFrequency, HitSeconds, HitAmplitude);
            return _hit;
        }

        // 終わりで音が切れてぷつっと鳴らないよう、線形に小さくしていく。
        public static AudioClip Tone(string name, float frequency, float seconds, float amplitude)
        {
            if (!(frequency > 0f) || float.IsInfinity(frequency))
            {
                throw new ArgumentOutOfRangeException(nameof(frequency), frequency, "frequency must be positive and finite");
            }

            if (!(seconds > 0f) || float.IsInfinity(seconds))
            {
                throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "seconds must be positive and finite");
            }

            var count = Mathf.Max(1, Mathf.RoundToInt(seconds * SampleRate));
            var samples = new float[count];
            for (var i = 0; i < count; i++)
            {
                var fade = 1f - ((float)i / count);
                samples[i] = Mathf.Sin(2f * Mathf.PI * frequency * i / SampleRate) * Mathf.Clamp01(amplitude) * fade;
            }

            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(samples, 0);
            clip.hideFlags = HideFlags.DontSave;
            return clip;
        }
    }
}
