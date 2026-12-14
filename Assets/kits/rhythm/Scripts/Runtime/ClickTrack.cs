using System;
using GameKit.Core;
using UnityEngine;

namespace Rhythm.Runtime
{
    // 曲の音が空のときの仮の曲。テンポ表の拍ごとにクリックを置き、小節の頭だけ高い音にする。
    // 音のファイルを同梱しないのは、キットにゲームの素材を持たせず、どの譜面のテンポにも合う曲を作れるようにするため。
    public static class ClickTrack
    {
        public const string ClipName = "RhythmClicks";

        public const int DefaultSampleRate = 44100;

        public const float ClickSeconds = 0.03f;
        public const float BeatFrequency = 1000f;
        public const float BarFrequency = 1500f;
        public const float BeatAmplitude = 0.4f;
        public const float BarAmplitude = 0.6f;

        // 1 つのクリップに持つ長さの上限。全部の拍を 1 つの配列に書くので、長すぎる譜面で大きな配列を作らないよう断る。
        public const double MaxSeconds = 1200.0;

        // 譜面の最後のノーツの後に 1 小節足し、最後の長押しを離すまで鳴らし続ける。
        public static AudioClip For(Chart chart)
        {
            if (chart == null)
            {
                throw new ArgumentNullException(nameof(chart));
            }

            var end = chart.EndBeat;
            return Build(chart.Tempo, end + chart.Tempo.BeatsPerBarAt(end));
        }

        // 曲の 0 秒から endBeat までの拍にクリックを置く。拍 0 が曲の頭より後にあれば、その前の拍 (負の拍) にも置く。
        public static AudioClip Build(TempoMap tempo, double endBeat, int sampleRate = DefaultSampleRate)
        {
            if (tempo == null)
            {
                throw new ArgumentNullException(nameof(tempo));
            }

            if (!(SpecGuard.IsFinite(endBeat) && endBeat >= 0.0))
            {
                throw new ArgumentOutOfRangeException(nameof(endBeat), endBeat, "endBeat must be a finite beat, 0 or more");
            }

            if (sampleRate < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(sampleRate), sampleRate, "sampleRate must be 1 or more");
            }

            var endSeconds = Math.Max(tempo.SecondsAt(endBeat), 0.0) + ClickSeconds;
            if (endSeconds > MaxSeconds)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(endBeat), endBeat, "the click track would be " + JsonWriter.DoubleText(endSeconds) + " seconds long, over the " + JsonWriter.DoubleText(MaxSeconds) + " allowed");
            }

            var samples = new float[Math.Max(1, (int)Math.Ceiling(endSeconds * sampleRate))];
            var first = (long)Math.Ceiling(tempo.BeatAt(0.0) - TempoMap.BeatTolerance);
            var last = (long)Math.Floor(endBeat + TempoMap.BeatTolerance);
            for (var beat = first; beat <= last; beat++)
            {
                var start = ClickStart(tempo, beat, sampleRate);
                if (start < 0)
                {
                    continue;
                }

                var bar = IsBarStart(tempo, beat);
                Write(samples, start, sampleRate, bar ? BarFrequency : BeatFrequency, bar ? BarAmplitude : BeatAmplitude);
            }

            var clip = AudioClip.Create(ClipName, samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            clip.hideFlags = HideFlags.DontSave;
            return clip;
        }

        // 拍のクリックが鳴り始めるサンプルの位置。曲の頭より前の拍は負になる。
        public static long ClickStart(TempoMap tempo, double beat, int sampleRate = DefaultSampleRate)
        {
            if (tempo == null)
            {
                throw new ArgumentNullException(nameof(tempo));
            }

            return (long)Math.Round(tempo.SecondsAt(beat) * sampleRate, MidpointRounding.AwayFromZero);
        }

        public static bool IsBarStart(TempoMap tempo, double beat)
        {
            if (tempo == null)
            {
                throw new ArgumentNullException(nameof(tempo));
            }

            return Math.Abs(tempo.BarStartBeat(tempo.BarAt(beat)) - beat) <= TempoMap.BeatTolerance;
        }

        // 終わりで音が切れてぷつっと鳴らないよう、線形に小さくしていく。
        private static void Write(float[] samples, long start, int sampleRate, float frequency, float amplitude)
        {
            var count = Math.Max(1, (int)Math.Round(ClickSeconds * sampleRate));
            for (var i = 0; i < count && start + i < samples.Length; i++)
            {
                var fade = 1f - ((float)i / count);
                samples[start + i] += Mathf.Sin(2f * Mathf.PI * frequency * i / sampleRate) * amplitude * fade;
            }
        }
    }
}
