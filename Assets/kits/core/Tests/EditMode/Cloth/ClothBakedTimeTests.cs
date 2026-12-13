using System;
using NUnit.Framework;
using UnityEngine;

namespace GameKit.Cloth.Tests
{
    public sealed class ClothBakedTimeTests
    {
        private const float FrameRate = 10f;
        private const int FrameCount = 4;
        private const float Tolerance = 1e-5f;

        private static void AssertFrame(ClothBakedFrame frame, int from, int to, float blend)
        {
            Assert.That(frame.From, Is.EqualTo(from), "from");
            Assert.That(frame.To, Is.EqualTo(to), "to");
            Assert.That(frame.Blend, Is.EqualTo(blend).Within(Tolerance), "blend");
        }

        [Test]
        public void DurationOfALoopIncludesTheStepBackToTheFirstFrame()
        {
            Assert.That(ClothBakedTime.Duration(FrameRate, FrameCount, true), Is.EqualTo(0.4d).Within(1e-9d));
            Assert.That(ClothBakedTime.Duration(FrameRate, FrameCount, false), Is.EqualTo(0.3d).Within(1e-9d));
        }

        [Test]
        public void ALoopBlendsBetweenNeighbouringFrames()
        {
            AssertFrame(ClothBakedTime.Sample(0d, FrameRate, FrameCount, true), 0, 1, 0f);
            AssertFrame(ClothBakedTime.Sample(0.25d, FrameRate, FrameCount, true), 2, 3, 0.5f);
        }

        [Test]
        public void ALoopBlendsTheLastFrameIntoTheFirst()
        {
            AssertFrame(ClothBakedTime.Sample(0.35d, FrameRate, FrameCount, true), 3, 0, 0.5f);
        }

        [Test]
        public void ALoopWrapsPastItsDuration()
        {
            AssertFrame(ClothBakedTime.Sample(0.4d, FrameRate, FrameCount, true), 0, 1, 0f);
            AssertFrame(ClothBakedTime.Sample(1.25d, FrameRate, FrameCount, true), 0, 1, 0.5f);
        }

        [Test]
        public void ALoopWrapsANegativeTimeFromTheEnd()
        {
            AssertFrame(ClothBakedTime.Sample(-0.05d, FrameRate, FrameCount, true), 3, 0, 0.5f);
            AssertFrame(ClothBakedTime.Sample(-0.4d, FrameRate, FrameCount, true), 0, 1, 0f);
        }

        [Test]
        public void ALoopNeverReturnsAFrameOutsideTheClip()
        {
            var frame = ClothBakedTime.Sample(-1e-17d, FrameRate, FrameCount, true);

            Assert.That(frame.From, Is.InRange(0, FrameCount - 1));
            Assert.That(frame.To, Is.InRange(0, FrameCount - 1));
            Assert.That(frame.Blend, Is.InRange(0f, 1f));
        }

        [Test]
        public void ALongLoopKeepsItsPlace()
        {
            AssertFrame(ClothBakedTime.Sample(1000.25d, FrameRate, FrameCount, true), 2, 3, 0.5f);
        }

        [Test]
        public void AClipThatDoesNotLoopHoldsTheLastFrame()
        {
            AssertFrame(ClothBakedTime.Sample(0.25d, FrameRate, FrameCount, false), 2, 3, 0.5f);
            AssertFrame(ClothBakedTime.Sample(0.3d, FrameRate, FrameCount, false), 3, 3, 0f);
            AssertFrame(ClothBakedTime.Sample(0.35d, FrameRate, FrameCount, false), 3, 3, 0f);
            AssertFrame(ClothBakedTime.Sample(100d, FrameRate, FrameCount, false), 3, 3, 0f);
        }

        [Test]
        public void AClipThatDoesNotLoopHoldsTheFirstFrameBeforeItStarts()
        {
            AssertFrame(ClothBakedTime.Sample(-1d, FrameRate, FrameCount, false), 0, 1, 0f);
        }

        [Test]
        public void ASingleFrameClipAlwaysShowsThatFrame()
        {
            AssertFrame(ClothBakedTime.Sample(0.75d, FrameRate, 1, true), 0, 0, 0f);
            AssertFrame(ClothBakedTime.Sample(0.75d, FrameRate, 1, false), 0, 0, 0f);
            Assert.That(ClothBakedTime.Duration(FrameRate, 1, false), Is.EqualTo(0d));
        }

        [Test]
        public void SpeedScalesTheElapsedTime()
        {
            AssertFrame(ClothBakedTime.Evaluate(0.125d, 2f, FrameRate, FrameCount, true), 2, 3, 0.5f);
            AssertFrame(ClothBakedTime.Evaluate(0.5d, 0.5f, FrameRate, FrameCount, false), 2, 3, 0.5f);
        }

        [Test]
        public void ZeroSpeedStaysOnTheFirstFrame()
        {
            AssertFrame(ClothBakedTime.Evaluate(5d, 0f, FrameRate, FrameCount, true), 0, 1, 0f);
            AssertFrame(ClothBakedTime.Evaluate(5d, 0f, FrameRate, FrameCount, false), 0, 1, 0f);
        }

        [Test]
        public void ANegativeSpeedLoopsBackwards()
        {
            AssertFrame(ClothBakedTime.Evaluate(0.05d, -1f, FrameRate, FrameCount, true), 3, 0, 0.5f);
            AssertFrame(ClothBakedTime.Evaluate(0.15d, -1f, FrameRate, FrameCount, true), 2, 3, 0.5f);
        }

        [Test]
        public void ANegativeSpeedWithoutLoopPlaysFromTheEndAndHoldsTheFirstFrame()
        {
            AssertFrame(ClothBakedTime.Evaluate(0d, -1f, FrameRate, FrameCount, false), 3, 3, 0f);
            AssertFrame(ClothBakedTime.Evaluate(0.05d, -1f, FrameRate, FrameCount, false), 2, 3, 0.5f);
            AssertFrame(ClothBakedTime.Evaluate(1d, -1f, FrameRate, FrameCount, false), 0, 1, 0f);
        }

        [Test]
        public void ClipTimeScalesBySpeedAndStartsABackwardClipFromItsEnd()
        {
            Assert.That(ClothBakedTime.ClipTime(0.5d, 2f, FrameRate, FrameCount, true), Is.EqualTo(1d).Within(1e-9d));
            Assert.That(ClothBakedTime.ClipTime(0.05d, -1f, FrameRate, FrameCount, true), Is.EqualTo(-0.05d).Within(1e-9d));
            Assert.That(ClothBakedTime.ClipTime(0.05d, -1f, FrameRate, FrameCount, false), Is.EqualTo(0.25d).Within(1e-9d));
            Assert.Throws<ArgumentOutOfRangeException>(() => ClothBakedTime.ClipTime(0d, 1f, 0f, FrameCount, true));
            Assert.Throws<ArgumentOutOfRangeException>(() => ClothBakedTime.ClipTime(-1d, 1f, FrameRate, FrameCount, true));
        }

        [Test]
        public void EvaluateReadsThePlaybackSpecAndTheClip()
        {
            var clip = ScriptableObject.CreateInstance<ClothBakedClip>();
            var mesh = new Mesh { vertices = new Vector3[1] };
            try
            {
                clip.Set(FrameRate, FrameCount, Vector3.zero, Vector3.one, new ClothLinearTexelLayout().Place(1), mesh);
                var playback = new ClothPlaybackSpec { Speed = 2f, Loop = false };

                AssertFrame(ClothBakedTime.Evaluate(1d, playback, clip), 3, 3, 0f);
                Assert.That(ClothBakedTime.ClipTime(1d, playback, clip), Is.EqualTo(2d).Within(1e-9d));
                AssertFrame(clip.Sample(0.25d, true), 2, 3, 0.5f);
                Assert.That(clip.Duration(true), Is.EqualTo(0.4d).Within(1e-9d));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(clip);
                UnityEngine.Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void EvaluateRejectsMissingInputs()
        {
            var clip = ScriptableObject.CreateInstance<ClothBakedClip>();
            try
            {
                Assert.Throws<ArgumentNullException>(() => ClothBakedTime.Evaluate(0d, null, clip));
                Assert.Throws<ArgumentNullException>(() => ClothBakedTime.Evaluate(0d, new ClothPlaybackSpec(), null));
                Assert.Throws<ArgumentNullException>(() => ClothBakedTime.ClipTime(0d, null, clip));
                Assert.Throws<ArgumentNullException>(() => ClothBakedTime.ClipTime(0d, new ClothPlaybackSpec(), null));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(clip);
            }
        }

        [Test]
        public void BadTimesAndClipsAreRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => ClothBakedTime.Sample(double.NaN, FrameRate, FrameCount, true));
            Assert.Throws<ArgumentOutOfRangeException>(() => ClothBakedTime.Sample(double.PositiveInfinity, FrameRate, FrameCount, true));
            Assert.Throws<ArgumentOutOfRangeException>(() => ClothBakedTime.Sample(0d, 0f, FrameCount, true));
            Assert.Throws<ArgumentOutOfRangeException>(() => ClothBakedTime.Sample(0d, -10f, FrameCount, true));
            Assert.Throws<ArgumentOutOfRangeException>(() => ClothBakedTime.Sample(0d, float.PositiveInfinity, FrameCount, true));
            Assert.Throws<ArgumentOutOfRangeException>(() => ClothBakedTime.Sample(0d, FrameRate, 0, true));
            Assert.Throws<ArgumentOutOfRangeException>(() => ClothBakedTime.Evaluate(-0.1d, 1f, FrameRate, FrameCount, true));
            Assert.Throws<ArgumentOutOfRangeException>(() => ClothBakedTime.Evaluate(0d, float.NaN, FrameRate, FrameCount, true));
            Assert.Throws<ArgumentOutOfRangeException>(() => ClothBakedTime.Evaluate(0d, float.NegativeInfinity, FrameRate, FrameCount, true));
        }

        [Test]
        public void PlaybackDefaultsAreFixed()
        {
            Assert.That(ClothPlaybackSpec.DefaultSpeed, Is.EqualTo(1f));
            Assert.That(ClothPlaybackSpec.DefaultLoop, Is.True);

            var playback = new ClothPlaybackSpec();

            Assert.That(playback.Speed, Is.EqualTo(ClothPlaybackSpec.DefaultSpeed));
            Assert.That(playback.Loop, Is.EqualTo(ClothPlaybackSpec.DefaultLoop));
        }

        [Test]
        public void PlaybackSpeedMayBeZeroOrNegativeButNotNaN()
        {
            var playback = new ClothPlaybackSpec { Speed = 0f };
            playback.Speed = -2f;

            Assert.That(playback.Speed, Is.EqualTo(-2f));
            Assert.Throws<ArgumentOutOfRangeException>(() => playback.Speed = float.NaN);
            Assert.Throws<ArgumentOutOfRangeException>(() => playback.Speed = float.PositiveInfinity);
            Assert.That(playback.Speed, Is.EqualTo(-2f));
        }

        [Test]
        public void PlaybackCloneIsIndependent()
        {
            var playback = new ClothPlaybackSpec { Speed = 3f, Loop = false };
            var clone = playback.Clone();
            clone.Speed = 1f;

            Assert.That(playback.Speed, Is.EqualTo(3f));
            Assert.That(clone.Loop, Is.False);
            Assert.DoesNotThrow(playback.Validate);
        }
    }
}
