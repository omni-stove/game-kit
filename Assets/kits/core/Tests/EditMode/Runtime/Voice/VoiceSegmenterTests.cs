using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Runtime.Tests
{
    public sealed class VoiceSegmenterTests
    {
        private const int _rate = VoiceUtterance.SampleRate;

        private readonly List<VoiceUtterance> _ended = new List<VoiceUtterance>();
        private readonly List<KeyValuePair<VoiceCaptureEnd, float>> _discarded = new List<KeyValuePair<VoiceCaptureEnd, float>>();

        private VoiceSegmenter Segmenter(VoiceCaptureSpec spec, VoiceCaptureMode mode)
        {
            var segmenter = new VoiceSegmenter(spec, mode);
            segmenter.Ended += _ended.Add;
            segmenter.Discarded += (end, seconds) => _discarded.Add(new KeyValuePair<VoiceCaptureEnd, float>(end, seconds));
            return segmenter;
        }

        private static float[] Tone(float seconds, float amplitude)
        {
            var samples = new float[(int)Math.Round(seconds * _rate)];
            for (var i = 0; i < samples.Length; i++)
            {
                samples[i] = (i & 1) == 0 ? amplitude : -amplitude;
            }

            return samples;
        }

        private static void Feed(VoiceSegmenter segmenter, float seconds, float amplitude)
        {
            var samples = Tone(seconds, amplitude);
            segmenter.Push(samples, 0, samples.Length);
        }

        [SetUp]
        public void SetUp()
        {
            _ended.Clear();
            _discarded.Clear();
        }

        [Test]
        public void PushToTalkKeepsWhatWasHeardWhileTheKeyWasDown()
        {
            var segmenter = Segmenter(new VoiceCaptureSpec(preRollSeconds: 0f), VoiceCaptureMode.PushToTalk);

            Feed(segmenter, 0.5f, 0.3f);
            segmenter.Press();
            Feed(segmenter, 1f, 0.3f);
            segmenter.Release();
            Feed(segmenter, 0.5f, 0.3f);

            Assert.That(_ended.Count, Is.EqualTo(1));
            Assert.That(_ended[0].Samples.Length, Is.EqualTo(_rate));
            Assert.That(_ended[0].End, Is.EqualTo(VoiceCaptureEnd.Released));
            Assert.That(segmenter.IsCapturing, Is.False);
        }

        [Test]
        public void PushToTalkAddsThePreRollBeforeTheKey()
        {
            var segmenter = Segmenter(new VoiceCaptureSpec(preRollSeconds: 0.25f), VoiceCaptureMode.PushToTalk);

            Feed(segmenter, 1f, 0.3f);
            segmenter.Press();
            Feed(segmenter, 0.5f, 0.3f);
            segmenter.Release();

            Assert.That(_ended[0].Samples.Length, Is.EqualTo((int)(0.75f * _rate)));
        }

        [Test]
        public void ATapShorterThanMinSecondsIsDiscarded()
        {
            var segmenter = Segmenter(new VoiceCaptureSpec(minSeconds: 0.25f, preRollSeconds: 0f), VoiceCaptureMode.PushToTalk);

            segmenter.Press();
            Feed(segmenter, 0.1f, 0.3f);
            segmenter.Release();

            Assert.That(_ended, Is.Empty);
            Assert.That(_discarded.Count, Is.EqualTo(1));
            Assert.That(_discarded[0].Key, Is.EqualTo(VoiceCaptureEnd.Released));
            Assert.That(_discarded[0].Value, Is.EqualTo(0.1f).Within(0.001f));
        }

        [Test]
        public void HoldingPastMaxSecondsCutsOnceAndWaitsForTheRelease()
        {
            var segmenter = Segmenter(new VoiceCaptureSpec(maxSeconds: 1f, preRollSeconds: 0f), VoiceCaptureMode.PushToTalk);

            segmenter.Press();
            Feed(segmenter, 2.5f, 0.3f);
            segmenter.Release();

            Assert.That(_ended.Count, Is.EqualTo(1));
            Assert.That(_ended[0].Samples.Length, Is.EqualTo(_rate));
            Assert.That(_ended[0].End, Is.EqualTo(VoiceCaptureEnd.MaxLength));
            Assert.That(_discarded, Is.Empty);
        }

        [Test]
        public void VoiceActivityStartsOnALoudFrameAndEndsAfterSilence()
        {
            var spec = new VoiceCaptureSpec(startLevel: 0.05f, silenceSeconds: 0.5f, preRollSeconds: 0.1f);
            var segmenter = Segmenter(spec, VoiceCaptureMode.VoiceActivity);
            var started = 0;
            segmenter.Started += () => started++;

            Feed(segmenter, 1f, 0.001f);
            Feed(segmenter, 1f, 0.3f);
            Feed(segmenter, 0.4f, 0.001f);
            Assert.That(_ended, Is.Empty);
            Feed(segmenter, 0.2f, 0.001f);

            Assert.That(started, Is.EqualTo(1));
            Assert.That(_ended.Count, Is.EqualTo(1));
            Assert.That(_ended[0].End, Is.EqualTo(VoiceCaptureEnd.Silence));

            // 前の 0.1 秒と、話し始めと決めた 20 ms を足し、後ろの無音は落とす。
            var expected = (int)(0.1f * _rate) + VoiceSegmenter.FrameSamples + _rate - VoiceSegmenter.FrameSamples;
            Assert.That(_ended[0].Samples.Length, Is.EqualTo(expected).Within(VoiceSegmenter.FrameSamples));
        }

        [Test]
        public void VoiceActivityIgnoresQuietNoise()
        {
            var segmenter = Segmenter(new VoiceCaptureSpec(startLevel: 0.05f), VoiceCaptureMode.VoiceActivity);

            Feed(segmenter, 3f, 0.01f);

            Assert.That(segmenter.IsCapturing, Is.False);
            Assert.That(_ended, Is.Empty);
            Assert.That(_discarded, Is.Empty);
        }

        [Test]
        public void VoiceActivityIgnoresTheKey()
        {
            var segmenter = Segmenter(new VoiceCaptureSpec(startLevel: 0.05f), VoiceCaptureMode.VoiceActivity);

            segmenter.Press();
            Feed(segmenter, 1f, 0.001f);
            segmenter.Release();

            Assert.That(segmenter.IsHeld, Is.False);
            Assert.That(_ended, Is.Empty);
        }

        [Test]
        public void SwitchingTheModeDropsTheUnfinishedUtterance()
        {
            var segmenter = Segmenter(new VoiceCaptureSpec(preRollSeconds: 0f), VoiceCaptureMode.PushToTalk);

            segmenter.Press();
            Feed(segmenter, 1f, 0.3f);
            segmenter.Mode = VoiceCaptureMode.VoiceActivity;
            segmenter.Release();

            Assert.That(segmenter.IsCapturing, Is.False);
            Assert.That(_ended, Is.Empty);
        }

        [Test]
        public void InterruptSendsTheUnfinishedUtterance()
        {
            var segmenter = Segmenter(new VoiceCaptureSpec(preRollSeconds: 0f), VoiceCaptureMode.PushToTalk);

            segmenter.Press();
            Feed(segmenter, 1f, 0.3f);
            segmenter.Interrupt();

            Assert.That(_ended.Count, Is.EqualTo(1));
            Assert.That(_ended[0].End, Is.EqualTo(VoiceCaptureEnd.Interrupted));
            Assert.That(segmenter.IsHeld, Is.False);
        }

        [Test]
        public void ArgumentsAreChecked()
        {
            var segmenter = new VoiceSegmenter(VoiceCaptureSpec.Default);

            Assert.Throws<ArgumentNullException>(() => new VoiceSegmenter(null));
            Assert.Throws<ArgumentOutOfRangeException>(() => new VoiceSegmenter(VoiceCaptureSpec.Default, (VoiceCaptureMode)9));
            Assert.Throws<ArgumentNullException>(() => segmenter.Push(null, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => segmenter.Push(new float[4], 2, 4));
        }
    }
}
