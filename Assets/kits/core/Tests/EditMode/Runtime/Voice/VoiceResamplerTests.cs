using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Runtime.Tests
{
    public sealed class VoiceResamplerTests
    {
        private static float[] Sine(int rate, int channels, float seconds, float frequency)
        {
            var frames = (int)(rate * seconds);
            var samples = new float[frames * channels];
            for (var i = 0; i < frames; i++)
            {
                var value = (float)Math.Sin(2d * Math.PI * frequency * i / rate) * 0.5f;
                for (var c = 0; c < channels; c++)
                {
                    samples[(i * channels) + c] = value;
                }
            }

            return samples;
        }

        private static float Rms(List<float> samples, int skip)
        {
            var sum = 0d;
            for (var i = skip; i < samples.Count; i++)
            {
                sum += samples[i] * (double)samples[i];
            }

            return (float)Math.Sqrt(sum / (samples.Count - skip));
        }

        [Test]
        public void SixteenKilohertzMonoPassesThroughUnchanged()
        {
            var resampler = new VoiceResampler(VoiceUtterance.SampleRate, 1);
            var input = new[] { 0.1f, -0.2f, 0.3f, -0.4f };
            var output = new List<float>();

            resampler.Convert(input, input.Length, output);

            Assert.That(output, Is.EqualTo(input));
        }

        [TestCase(48000)]
        [TestCase(44100)]
        [TestCase(8000)]
        public void OneSecondBecomesSixteenThousandSamples(int rate)
        {
            var resampler = new VoiceResampler(rate, 1);
            var output = new List<float>();
            var input = Sine(rate, 1, 1f, 440f);

            resampler.Convert(input, input.Length, output);

            Assert.That(output.Count, Is.EqualTo(VoiceUtterance.SampleRate).Within(2));
        }

        [Test]
        public void ChunksJoinAsIfConvertedAtOnce()
        {
            var input = Sine(48000, 1, 0.5f, 300f);
            var whole = new List<float>();
            new VoiceResampler(48000, 1).Convert(input, input.Length, whole);

            var pieces = new List<float>();
            var chunked = new VoiceResampler(48000, 1);
            var offset = 0;
            foreach (var size in new[] { 1, 511, 1000, 7, input.Length })
            {
                var count = Math.Min(size, input.Length - offset);
                var chunk = new float[count];
                Array.Copy(input, offset, chunk, 0, count);
                chunked.Convert(chunk, count, pieces);
                offset += count;
            }

            Assert.That(pieces.Count, Is.EqualTo(whole.Count));
            for (var i = 0; i < whole.Count; i++)
            {
                Assert.That(pieces[i], Is.EqualTo(whole[i]).Within(1e-5f));
            }
        }

        [Test]
        public void StereoIsMixedToMono()
        {
            var resampler = new VoiceResampler(VoiceUtterance.SampleRate, 2);
            var output = new List<float>();

            resampler.Convert(new[] { 0.2f, 0.4f, -1f, 1f }, 2, output);

            Assert.That(output[0], Is.EqualTo(0.3f).Within(1e-6f));
            Assert.That(output[1], Is.EqualTo(0f).Within(1e-6f));
        }

        [Test]
        public void SpeechBandSurvivesAndToneAboveEightKilohertzIsCut()
        {
            var speech = new List<float>();
            var shrill = new List<float>();
            var input = Sine(48000, 1, 0.5f, 1000f);
            new VoiceResampler(48000, 1).Convert(input, input.Length, speech);
            input = Sine(48000, 1, 0.5f, 12000f);
            new VoiceResampler(48000, 1).Convert(input, input.Length, shrill);

            // 振幅 0.5 の正弦波の RMS は約 0.354。フィルターが落ち着くまでの頭は数えない。
            Assert.That(Rms(speech, 400), Is.EqualTo(0.354f).Within(0.03f));
            Assert.That(Rms(shrill, 400), Is.LessThan(0.05f));
        }

        [Test]
        public void ArgumentsAreChecked()
        {
            var resampler = new VoiceResampler(48000, 2);

            Assert.Throws<ArgumentOutOfRangeException>(() => new VoiceResampler(0, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new VoiceResampler(16000, 0));
            Assert.Throws<ArgumentNullException>(() => resampler.Convert(null, 0, new List<float>()));
            Assert.Throws<ArgumentNullException>(() => resampler.Convert(new float[2], 1, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => resampler.Convert(new float[2], 2, new List<float>()));
        }
    }
}
