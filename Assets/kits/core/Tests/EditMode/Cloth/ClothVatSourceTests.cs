using System;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using Object = UnityEngine.Object;

namespace GameKit.Cloth.Tests
{
    public sealed class ClothVatSourceTests
    {
        private const double HalfAFrame = 0.5d / ClothBakedTestClip.FrameRate;

        private ClothBakedTestClip _baked;
        private ClothVatSource _source;

        [SetUp]
        public void SetUp()
        {
            _baked = new ClothBakedTestClip();
            _source = new ClothVatSource(_baked.Clip);
        }

        [TearDown]
        public void TearDown()
        {
            _source.Dispose();
            _baked.Dispose();
        }

        [Test]
        public void ItReadsTheClipsPositionTexture()
        {
            Assert.That(_source.Clip, Is.SameAs(_baked.Clip));
            Assert.That(_source.PositionTexture, Is.SameAs(_baked.Texture));
        }

        [Test]
        public void ItNeedsAValidClipWithARawPositionTexture()
        {
            var empty = ScriptableObject.CreateInstance<ClothBakedClip>();
            var compressed = ScriptableObject.CreateInstance<ClothBakedClip>();
            try
            {
                compressed.Set(
                    ClothBakedTestClip.FrameRate,
                    ClothBakedTestClip.FrameCount,
                    ClothBakedTestClip.Texels.Length,
                    ClothBakedTestClip.Width,
                    ClothBakedTestClip.Height,
                    ClothBakedTestClip.BoundsMin,
                    ClothBakedTestClip.BoundsMax,
                    ClothBakedTestClip.Texels,
                    _baked.Mesh);

                Assert.Throws<ArgumentNullException>(() => new ClothVatSource(null));
                Assert.Throws<InvalidOperationException>(() => new ClothVatSource(empty));
                Assert.Throws<ArgumentException>(() => new ClothVatSource(compressed));
            }
            finally
            {
                Object.DestroyImmediate(empty);
                Object.DestroyImmediate(compressed);
            }
        }

        [Test]
        public void HalfAFrameInGivesBothFramesAtHalf()
        {
            Assert.That(_source.Sample(HalfAFrame, true), Is.EqualTo(new ClothBakedFrame(0, 1, 0.5f)));
            Assert.That(_source.Sample(HalfAFrame, false), Is.EqualTo(new ClothBakedFrame(0, 1, 0.5f)));
        }

        [Test]
        public void WithoutLoopItStopsOnTheLastFrame()
        {
            Assert.That(_source.Sample(10d, false), Is.EqualTo(new ClothBakedFrame(1, 1, 0f)));
        }

        [Test]
        public void WithLoopTheLastFrameBlendsBackToTheFirst()
        {
            Assert.That(_source.Sample(1.5d / ClothBakedTestClip.FrameRate, true), Is.EqualTo(new ClothBakedFrame(1, 0, 0.5f)));
        }

        [Test]
        public void FramesAreStackedUpwardInRowsOfTheFrameHeight()
        {
            Assert.That(ClothVatSource.Row(0, 1, ClothBakedTestClip.Height), Is.EqualTo(1));
            Assert.That(ClothVatSource.Row(1, 0, ClothBakedTestClip.Height), Is.EqualTo(2));
            Assert.That(ClothVatSource.Row(1, 1, ClothBakedTestClip.Height), Is.EqualTo(3));
        }

        [Test]
        public void PositionReadsEachFrameBackIntoTheBounds()
        {
            // 境界は 0..2 なので、正規化した値を 2 倍した位置に戻る。
            Assert.That(_source.Position(1, new ClothBakedFrame(0, 0, 0f)), Is.EqualTo(new Vector3(0.5f, 0f, 1f)));
            Assert.That(_source.Position(1, new ClothBakedFrame(1, 1, 0f)), Is.EqualTo(new Vector3(0.5f, 2f, 1f)));
            Assert.That(_source.Position(3, new ClothBakedFrame(1, 1, 0f)), Is.EqualTo(new Vector3(1.5f, 2f, 1f)));
        }

        [Test]
        public void PositionBlendsTheTwoFrames()
        {
            Assert.That(_source.Position(2, new ClothBakedFrame(0, 1, 0.5f)), Is.EqualTo(new Vector3(1f, 1f, 1f)));
            Assert.That(_source.Position(2, new ClothBakedFrame(0, 1, 0.25f)), Is.EqualTo(new Vector3(1f, 0.5f, 1f)));
        }

        [Test]
        public void PositionRejectsVerticesAndFramesOutsideTheClip()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _source.Position(-1, new ClothBakedFrame(0, 0, 0f)));
            Assert.Throws<ArgumentOutOfRangeException>(() => _source.Position(4, new ClothBakedFrame(0, 0, 0f)));
            Assert.Throws<ArgumentOutOfRangeException>(() => _source.Position(0, new ClothBakedFrame(0, 2, 0f)));
            Assert.Throws<ArgumentOutOfRangeException>(() => _source.Position(0, new ClothBakedFrame(-1, 0, 0f)));
        }

        [Test]
        public void WriteReturnsTheFramesItWrote()
        {
            var target = new RenderTexture(new RenderTextureDescriptor(
                ClothBakedTestClip.Width, ClothBakedTestClip.Height, ClothBakedClip.PositionFormat, 0));
            try
            {
                Assert.That(_source.Write(HalfAFrame, true, target), Is.EqualTo(new ClothBakedFrame(0, 1, 0.5f)));
                Assert.That(_source.Write(10d, false, target), Is.EqualTo(new ClothBakedFrame(1, 1, 0f)));
            }
            finally
            {
                Object.DestroyImmediate(target);
            }
        }

        [Test]
        public void WriteRejectsATargetOfAnotherSizeOrFormat()
        {
            var stacked = new RenderTexture(new RenderTextureDescriptor(
                ClothBakedTestClip.Width, ClothBakedTestClip.Height * ClothBakedTestClip.FrameCount, ClothBakedClip.PositionFormat, 0));
            var single = new RenderTexture(new RenderTextureDescriptor(
                ClothBakedTestClip.Width, ClothBakedTestClip.Height, GraphicsFormat.R32G32B32A32_SFloat, 0));
            try
            {
                Assert.Throws<ArgumentException>(() => _source.Write(0d, true, stacked));
                Assert.Throws<ArgumentException>(() => _source.Write(0d, true, single));
                Assert.Throws<ArgumentNullException>(() => _source.Write(0d, true, null));
            }
            finally
            {
                Object.DestroyImmediate(stacked);
                Object.DestroyImmediate(single);
            }
        }

        [Test]
        public void ReadingOnTheCpuNeedsAReadableTexture()
        {
            _baked.Texture.Apply(false, true);
            var target = new RenderTexture(new RenderTextureDescriptor(
                ClothBakedTestClip.Width, ClothBakedTestClip.Height, ClothBakedClip.PositionFormat, 0));
            try
            {
                Assert.Throws<InvalidOperationException>(() => _source.Position(0, new ClothBakedFrame(0, 0, 0f)));
                Assert.Throws<InvalidOperationException>(() => _source.Write(0d, true, target));
            }
            finally
            {
                Object.DestroyImmediate(target);
            }
        }
    }
}
