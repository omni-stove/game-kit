using System;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace GameKit.Cloth.Tests
{
    public sealed class ClothBakedClipTests
    {
        private ClothBakedClip _clip;
        private Mesh _mesh;

        [SetUp]
        public void SetUp()
        {
            _clip = ScriptableObject.CreateInstance<ClothBakedClip>();
            _clip.name = "clip";
            _mesh = new Mesh { name = "mesh", vertices = new Vector3[3] };
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(_clip);
            UnityEngine.Object.DestroyImmediate(_mesh);
        }

        private static int2[] ThreeTexels()
        {
            return new[] { new int2(0, 0), new int2(1, 0), new int2(0, 1) };
        }

        private void SetValid()
        {
            _clip.Set(30f, 5, 3, 2, 2, new Vector3(-1f, 0f, -2f), new Vector3(1f, 2f, 2f), ThreeTexels(), _mesh);
        }

        [Test]
        public void SetStoresTheBakedClip()
        {
            SetValid();

            Assert.That(_clip.FrameRate, Is.EqualTo(30f));
            Assert.That(_clip.FrameCount, Is.EqualTo(5));
            Assert.That(_clip.VertexCount, Is.EqualTo(3));
            Assert.That(_clip.TextureWidth, Is.EqualTo(2));
            Assert.That(_clip.TextureHeight, Is.EqualTo(2));
            Assert.That(_clip.BoundsMin, Is.EqualTo(new Vector3(-1f, 0f, -2f)));
            Assert.That(_clip.BoundsMax, Is.EqualTo(new Vector3(1f, 2f, 2f)));
            Assert.That(_clip.Texels, Is.EqualTo(ThreeTexels()));
            Assert.That(_clip.SourceMesh, Is.SameAs(_mesh));
            Assert.DoesNotThrow(_clip.Validate);
        }

        [Test]
        public void SetFromAPlacementTakesItsSizeAndTexels()
        {
            var placement = new ClothLinearTexelLayout().Place(_mesh);

            _clip.Set(24f, 2, Vector3.zero, Vector3.one, placement, _mesh);

            Assert.That(_clip.VertexCount, Is.EqualTo(3));
            Assert.That(_clip.TextureWidth, Is.EqualTo(placement.Width));
            Assert.That(_clip.TextureHeight, Is.EqualTo(placement.Height));
            Assert.That(_clip.Texels, Is.EqualTo(placement.Texels));
            Assert.DoesNotThrow(_clip.Validate);
        }

        [Test]
        public void SetCopiesTheTexels()
        {
            var texels = ThreeTexels();
            _clip.Set(30f, 1, 3, 2, 2, Vector3.zero, Vector3.one, texels, _mesh);

            texels[0] = new int2(1, 1);

            Assert.That(_clip.Texels[0], Is.EqualTo(new int2(0, 0)));
        }

        [Test]
        public void ANewClipIsNotValidUntilItIsBaked()
        {
            Assert.That(_clip.FrameCount, Is.EqualTo(0));
            Assert.That(_clip.Texels, Is.Empty);
            Assert.Throws<InvalidOperationException>(_clip.Validate);
        }

        [Test]
        public void ZeroFramesAreRejected()
        {
            Assert.Throws<ArgumentException>(() => _clip.Set(30f, 0, 3, 2, 2, Vector3.zero, Vector3.one, ThreeTexels(), _mesh));
        }

        [TestCase(0f)]
        [TestCase(-30f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void ABadFrameRateIsRejected(float frameRate)
        {
            Assert.Throws<ArgumentException>(() => _clip.Set(frameRate, 5, 3, 2, 2, Vector3.zero, Vector3.one, ThreeTexels(), _mesh));
        }

        [Test]
        public void TexelsMustMatchTheVertexCount()
        {
            var two = new[] { new int2(0, 0), new int2(1, 0) };

            Assert.Throws<ArgumentException>(() => _clip.Set(30f, 5, 3, 2, 2, Vector3.zero, Vector3.one, two, _mesh));
        }

        [TestCase(2, 0)]
        [TestCase(0, 2)]
        [TestCase(-1, 0)]
        [TestCase(0, -1)]
        public void TexelsMustFitTheTexture(int x, int y)
        {
            var texels = ThreeTexels();
            texels[2] = new int2(x, y);

            Assert.Throws<ArgumentException>(() => _clip.Set(30f, 5, 3, 2, 2, Vector3.zero, Vector3.one, texels, _mesh));
        }

        [Test]
        public void AnEmptyTextureIsRejected()
        {
            Assert.Throws<ArgumentException>(() => _clip.Set(30f, 5, 3, 0, 2, Vector3.zero, Vector3.one, ThreeTexels(), _mesh));
        }

        [Test]
        public void BoundsMustBeOrderedAndFinite()
        {
            Assert.Throws<ArgumentException>(() => _clip.Set(30f, 5, 3, 2, 2, Vector3.one, Vector3.zero, ThreeTexels(), _mesh));
            Assert.Throws<ArgumentException>(
                () => _clip.Set(30f, 5, 3, 2, 2, new Vector3(float.NaN, 0f, 0f), Vector3.one, ThreeTexels(), _mesh));
        }

        [Test]
        public void TheSourceMeshMustBeThereAndMatch()
        {
            var other = new Mesh { vertices = new Vector3[4] };
            try
            {
                Assert.Throws<ArgumentException>(() => _clip.Set(30f, 5, 3, 2, 2, Vector3.zero, Vector3.one, ThreeTexels(), null));
                Assert.Throws<ArgumentException>(() => _clip.Set(30f, 5, 3, 2, 2, Vector3.zero, Vector3.one, ThreeTexels(), other));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(other);
            }
        }

        [Test]
        public void ARejectedSetKeepsTheClipAsItWas()
        {
            SetValid();

            Assert.Throws<ArgumentException>(() => _clip.Set(60f, 0, 3, 2, 2, Vector3.zero, Vector3.one, ThreeTexels(), _mesh));

            Assert.That(_clip.FrameRate, Is.EqualTo(30f));
            Assert.That(_clip.FrameCount, Is.EqualTo(5));
            Assert.DoesNotThrow(_clip.Validate);
        }

        [Test]
        public void ValidateNoticesAMeshThatChangedAfterBaking()
        {
            SetValid();
            _mesh.vertices = new Vector3[4];

            Assert.Throws<InvalidOperationException>(_clip.Validate);
        }

        [Test]
        public void NormalizeMapsTheBoundsToZeroAndOne()
        {
            SetValid();

            Assert.That(_clip.Normalize(new Vector3(-1f, 0f, -2f)), Is.EqualTo(Vector3.zero));
            Assert.That(_clip.Normalize(new Vector3(1f, 2f, 2f)), Is.EqualTo(Vector3.one));
            Assert.That(_clip.Normalize(new Vector3(0f, 1f, 0f)), Is.EqualTo(new Vector3(0.5f, 0.5f, 0.5f)));
            Assert.That(_clip.Denormalize(new Vector3(0.5f, 0.5f, 0.5f)), Is.EqualTo(new Vector3(0f, 1f, 0f)));
        }

        [Test]
        public void NormalizeSendsAFlatAxisToZero()
        {
            _clip.Set(30f, 5, 3, 2, 2, new Vector3(0f, 1f, 0f), new Vector3(2f, 1f, 2f), ThreeTexels(), _mesh);

            var normalized = _clip.Normalize(new Vector3(1f, 1f, 1f));

            Assert.That(normalized, Is.EqualTo(new Vector3(0.5f, 0f, 0.5f)));
            Assert.That(_clip.Denormalize(normalized), Is.EqualTo(new Vector3(1f, 1f, 1f)));
        }

        [Test]
        public void CheckTargetWantsAHalfFloatTextureOfTheClipSize()
        {
            SetValid();
            var good = new RenderTexture(new RenderTextureDescriptor(2, 2, GraphicsFormat.R16G16B16A16_SFloat, 0));
            var wrongSize = new RenderTexture(new RenderTextureDescriptor(4, 2, GraphicsFormat.R16G16B16A16_SFloat, 0));
            var wrongFormat = new RenderTexture(new RenderTextureDescriptor(2, 2, GraphicsFormat.R32G32B32A32_SFloat, 0));
            try
            {
                Assert.That(ClothBakedClip.PositionFormat, Is.EqualTo(GraphicsFormat.R16G16B16A16_SFloat));
                Assert.DoesNotThrow(() => _clip.CheckTarget(good));
                Assert.Throws<ArgumentException>(() => _clip.CheckTarget(wrongSize));
                Assert.Throws<ArgumentException>(() => _clip.CheckTarget(wrongFormat));
                Assert.Throws<ArgumentNullException>(() => _clip.CheckTarget(null));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(good);
                UnityEngine.Object.DestroyImmediate(wrongSize);
                UnityEngine.Object.DestroyImmediate(wrongFormat);
            }
        }

        [Test]
        public void AClipWithoutAPositionTextureIsStillValid()
        {
            SetValid();

            Assert.That(_clip.PositionTexture, Is.Null);
            Assert.DoesNotThrow(_clip.Validate);
        }

        [Test]
        public void SetStoresAPositionTextureWithEveryFrameStacked()
        {
            var texture = new Texture2D(2, 10, GraphicsFormat.R16G16B16A16_SFloat, TextureCreationFlags.None);
            try
            {
                _clip.Set(30f, 5, 3, 2, 2, Vector3.zero, Vector3.one, ThreeTexels(), _mesh, texture);

                Assert.That(_clip.PositionTexture, Is.SameAs(texture));
                Assert.DoesNotThrow(_clip.Validate);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        [Test]
        public void SetFromAPlacementTakesThePositionTexture()
        {
            var placement = new ClothLinearTexelLayout().Place(_mesh);
            var texture = new Texture2D(placement.Width, placement.Height * 2, GraphicsFormat.R16G16B16A16_SFloat, TextureCreationFlags.None);
            try
            {
                _clip.Set(24f, 2, Vector3.zero, Vector3.one, placement, _mesh, texture);

                Assert.That(_clip.PositionTexture, Is.SameAs(texture));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        [TestCase(2, 2)]
        [TestCase(4, 10)]
        [TestCase(2, 8)]
        public void APositionTextureThatDoesNotStackEveryFrameIsRejected(int width, int height)
        {
            var texture = new Texture2D(width, height, GraphicsFormat.R16G16B16A16_SFloat, TextureCreationFlags.None);
            try
            {
                Assert.Throws<ArgumentException>(() => _clip.Set(30f, 5, 3, 2, 2, Vector3.zero, Vector3.one, ThreeTexels(), _mesh, texture));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        [Test]
        public void APositionTextureInAnotherFormatIsRejected()
        {
            var texture = new Texture2D(2, 10, GraphicsFormat.R32G32B32A32_SFloat, TextureCreationFlags.None);
            try
            {
                Assert.Throws<ArgumentException>(() => _clip.Set(30f, 5, 3, 2, 2, Vector3.zero, Vector3.one, ThreeTexels(), _mesh, texture));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        [Test]
        public void ValidateNoticesAPositionTextureThatChangedAfterBaking()
        {
            var texture = new Texture2D(2, 10, GraphicsFormat.R16G16B16A16_SFloat, TextureCreationFlags.None);
            try
            {
                _clip.Set(30f, 5, 3, 2, 2, Vector3.zero, Vector3.one, ThreeTexels(), _mesh, texture);
                texture.Reinitialize(2, 8);

                Assert.Throws<InvalidOperationException>(_clip.Validate);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        [Test]
        public void BakeDefaultsAreFixed()
        {
            Assert.That(ClothBakeSpec.DefaultFrameRate, Is.EqualTo(30f));
            Assert.That(ClothBakeSpec.DefaultDuration, Is.EqualTo(2f));
            Assert.That(ClothBakeSpec.DefaultToleranceMillimeters, Is.EqualTo(1f));
            Assert.That(ClothBakeSpec.DefaultTexelLayout, Is.EqualTo(ClothTexelLayoutKind.Linear));

            var bake = new ClothBakeSpec();

            Assert.That(bake.FrameRate, Is.EqualTo(ClothBakeSpec.DefaultFrameRate));
            Assert.That(bake.Duration, Is.EqualTo(ClothBakeSpec.DefaultDuration));
            Assert.That(bake.ToleranceMillimeters, Is.EqualTo(ClothBakeSpec.DefaultToleranceMillimeters));
            Assert.That(bake.TexelLayout, Is.EqualTo(ClothBakeSpec.DefaultTexelLayout));
            Assert.That(bake.FrameCount, Is.EqualTo(61));
            Assert.That(ClothBakeSpec.DefaultWarmUpSeconds, Is.EqualTo(0f));
            Assert.That(bake.WarmUpSeconds, Is.EqualTo(ClothBakeSpec.DefaultWarmUpSeconds));
            Assert.That(bake.WarmUpFrameCount, Is.EqualTo(0));
        }

        [TestCase(0f, 30f, 0)]
        [TestCase(3.2f, 30f, 96)]
        [TestCase(0.75f, 10f, 7)]
        public void BakeWarmUpFrameCountStepsAtTheFrameRate(float warmUp, float frameRate, int expected)
        {
            var bake = new ClothBakeSpec { FrameRate = frameRate, WarmUpSeconds = warmUp };

            Assert.That(bake.WarmUpFrameCount, Is.EqualTo(expected));
        }

        [TestCase(0f, 30f, 1)]
        [TestCase(0.7f, 30f, 22)]
        [TestCase(0.75f, 10f, 8)]
        public void BakeFrameCountIncludesBothEnds(float duration, float frameRate, int expected)
        {
            var bake = new ClothBakeSpec { FrameRate = frameRate, Duration = duration };

            Assert.That(bake.FrameCount, Is.EqualTo(expected));
        }

        [Test]
        public void BakeSpecRejectsValuesOutOfRange()
        {
            var bake = new ClothBakeSpec();

            Assert.Throws<ArgumentOutOfRangeException>(() => bake.FrameRate = 0.5f);
            Assert.Throws<ArgumentOutOfRangeException>(() => bake.FrameRate = float.PositiveInfinity);
            Assert.Throws<ArgumentOutOfRangeException>(() => bake.Duration = -1f);
            Assert.Throws<ArgumentOutOfRangeException>(() => bake.Duration = float.NaN);
            Assert.Throws<ArgumentOutOfRangeException>(() => bake.ToleranceMillimeters = -0.1f);
            Assert.Throws<ArgumentOutOfRangeException>(() => bake.WarmUpSeconds = -1f);
            Assert.Throws<ArgumentOutOfRangeException>(() => bake.WarmUpSeconds = float.PositiveInfinity);
            Assert.Throws<ArgumentOutOfRangeException>(() => bake.TexelLayout = (ClothTexelLayoutKind)99);
            bake.TexelLayout = ClothTexelLayoutKind.GeometryImage;

            Assert.That(bake.TexelLayout, Is.EqualTo(ClothTexelLayoutKind.GeometryImage));
            Assert.DoesNotThrow(bake.Validate);
        }

        [Test]
        public void BakeCloneIsIndependent()
        {
            var bake = new ClothBakeSpec { Duration = 5f };
            var clone = bake.Clone();
            clone.Duration = 1f;

            Assert.That(bake.Duration, Is.EqualTo(5f));
        }
    }
}
