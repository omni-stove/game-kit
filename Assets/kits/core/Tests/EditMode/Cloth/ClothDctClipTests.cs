using System;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace GameKit.Cloth.Tests
{
    public sealed class ClothDctClipTests
    {
        private const int Size = 10;
        private const int FrameCount = 4;
        private const float FrameRate = 30f;
        private const float ToleranceMillimeters = 5f;

        private ClothDctTestFrames _cloth;
        private Mesh _mesh;
        private ClothBakedClip _source;
        private ClothDctClip _clip;
        private RenderTexture _target;

        [SetUp]
        public void SetUp()
        {
            _cloth = ClothDctTestFrames.SineCloth(Size, FrameCount);
            _mesh = new Mesh { name = "mesh", vertices = new Vector3[Size * Size] };
            _source = ScriptableObject.CreateInstance<ClothBakedClip>();
            _source.name = "source";
            _source.Set(FrameRate, FrameCount, _cloth.BoundsMin, _cloth.BoundsMax, new ClothLinearTexelLayout().Place(_mesh), _mesh);
            _clip = ScriptableObject.CreateInstance<ClothDctClip>();
            _clip.name = "clip";
            _clip.Set(_source, _cloth.Encode(ToleranceMillimeters), ToleranceMillimeters);
        }

        [TearDown]
        public void TearDown()
        {
            if (_target != null)
            {
                _clip.Release(_target);
                _target.Release();
                UnityEngine.Object.DestroyImmediate(_target);
            }

            UnityEngine.Object.DestroyImmediate(_clip);
            UnityEngine.Object.DestroyImmediate(_source);
            UnityEngine.Object.DestroyImmediate(_mesh);
        }

        [Test]
        public void SetCopiesTheMetaOfTheSourceClip()
        {
            Assert.That(_clip.FrameRate, Is.EqualTo(FrameRate));
            Assert.That(_clip.FrameCount, Is.EqualTo(FrameCount));
            Assert.That(_clip.VertexCount, Is.EqualTo(Size * Size));
            Assert.That(_clip.TextureWidth, Is.EqualTo(_source.TextureWidth));
            Assert.That(_clip.TextureHeight, Is.EqualTo(_source.TextureHeight));
            Assert.That(_clip.BoundsMin, Is.EqualTo(_source.BoundsMin));
            Assert.That(_clip.BoundsMax, Is.EqualTo(_source.BoundsMax));
            Assert.That(_clip.Texels, Is.EqualTo(_source.Texels));
            Assert.That(_clip.SourceMesh, Is.SameAs(_mesh));
            Assert.That(_clip.BlocksX, Is.EqualTo(2));
            Assert.That(_clip.BlocksY, Is.EqualTo(2));
            Assert.That(_clip.ToleranceMillimeters, Is.EqualTo(ToleranceMillimeters));
            Assert.That(_clip.CompressedByteCount, Is.GreaterThan(0));
            Assert.DoesNotThrow(_clip.Validate);
        }

        [Test]
        public void TheStepsComeFromTheToleranceAndTheBounds()
        {
            var expected = _cloth.Tolerances(ToleranceMillimeters);

            Assert.That(_clip.Steps.x, Is.EqualTo(expected[0]));
            Assert.That(_clip.Steps.y, Is.EqualTo(expected[1]));
            Assert.That(_clip.Steps.z, Is.EqualTo(expected[2]));
        }

        [Test]
        public void TheFrameSourceClipHasTheSameMetaWithoutBeingSaved()
        {
            var clip = _clip.Clip;

            Assert.That(clip.FrameRate, Is.EqualTo(FrameRate));
            Assert.That(clip.FrameCount, Is.EqualTo(FrameCount));
            Assert.That(clip.TextureWidth, Is.EqualTo(_source.TextureWidth));
            Assert.That(clip.Texels, Is.EqualTo(_source.Texels));
            Assert.That(clip.SourceMesh, Is.SameAs(_mesh));
            Assert.That(clip.hideFlags & HideFlags.DontSave, Is.EqualTo(HideFlags.DontSave));
            Assert.That(((IClothBakedFrameSource)_clip).Clip, Is.SameAs(clip));
        }

        [Test]
        public void TheDecoderRestoresEveryFrameWithinTheTolerance()
        {
            var decoder = _clip.CreateDecoder();

            for (var f = 0; f < FrameCount; f++)
            {
                Assert.That(_cloth.FrameErrorMeters(decoder, f), Is.LessThanOrEqualTo(ToleranceMillimeters * 0.001d + 1e-6), $"frame {f}");
            }
        }

        [Test]
        public void SetRejectsAnEncodingOfAnotherSize()
        {
            var other = ClothDctTestFrames.SineCloth(Size + 8, FrameCount).Encode(ToleranceMillimeters);

            Assert.Throws<ArgumentException>(() => _clip.Set(_source, other, ToleranceMillimeters));
        }

        [Test]
        public void SetRejectsAnEncodingWithAnotherFrameCount()
        {
            var other = ClothDctTestFrames.SineCloth(Size, FrameCount + 1).Encode(ToleranceMillimeters);

            Assert.Throws<ArgumentException>(() => _clip.Set(_source, other, ToleranceMillimeters));
        }

        [Test]
        public void SetRejectsANegativeTolerance()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _clip.Set(_source, _cloth.Encode(ToleranceMillimeters), -1f));
        }

        [Test]
        public void BrokenFrameOffsetsFailValidation()
        {
            var serialized = new SerializedObject(_clip);
            var offsets = serialized.FindProperty("_frameOffsets");
            offsets.arraySize = FrameCount;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Assert.Throws<InvalidOperationException>(_clip.Validate);
        }

        [Test]
        public void BlocksThatDoNotMatchTheTextureFailValidation()
        {
            var serialized = new SerializedObject(_clip);
            serialized.FindProperty("_blocksX").intValue = 5;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Assert.Throws<InvalidOperationException>(_clip.Validate);
        }

        [Test]
        public void AnEmptyClipFailsValidation()
        {
            var empty = ScriptableObject.CreateInstance<ClothDctClip>();
            try
            {
                Assert.Throws<InvalidOperationException>(empty.Validate);
                Assert.Throws<InvalidOperationException>(() => _ = empty.Clip);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(empty);
            }
        }

        [Test]
        public void CopyFromTakesTheWholeEncoding()
        {
            var copy = ScriptableObject.CreateInstance<ClothDctClip>();
            try
            {
                copy.CopyFrom(_clip);

                Assert.That(copy.CompressedByteCount, Is.EqualTo(_clip.CompressedByteCount));
                Assert.That(copy.Steps, Is.EqualTo(_clip.Steps));
                Assert.That(copy.Texels, Is.EqualTo(_clip.Texels));
                Assert.That(copy.CreateDecoder().FrameCount, Is.EqualTo(FrameCount));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(copy);
            }
        }

        [Test]
        public void WriteReturnsTheFramesAndBlendOfTheTime()
        {
            _target = NewTarget(enableRandomWrite: false);

            var frame = _clip.Write(1.5d / FrameRate, false, _target);

            Assert.That(frame, Is.EqualTo(ClothBakedTime.Sample(1.5d / FrameRate, FrameRate, FrameCount, false)));
            Assert.That(frame.From, Is.EqualTo(1));
            Assert.That(frame.To, Is.EqualTo(2));
            Assert.That(frame.Blend, Is.EqualTo(0.5f).Within(1e-5f));
        }

        [Test]
        public void WriteRejectsATargetOfAnotherFormatOrSize()
        {
            var wrongFormat = new RenderTexture(_clip.TextureWidth, _clip.TextureHeight, 0, RenderTextureFormat.ARGB32);
            var wrongSize = new RenderTexture(_clip.TextureWidth + 1, _clip.TextureHeight, 0, ClothBakedClip.PositionFormat);
            try
            {
                Assert.Throws<ArgumentException>(() => _clip.Write(0d, true, wrongFormat));
                Assert.Throws<ArgumentException>(() => _clip.Write(0d, true, wrongSize));
                Assert.Throws<ArgumentNullException>(() => _clip.Write(0d, true, null));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(wrongFormat);
                UnityEngine.Object.DestroyImmediate(wrongSize);
            }
        }

        [Test]
        public void TheCpuPlaybackWritesTheBlendOfTheTwoRestoredFrames()
        {
            RequireReadback();
            _target = NewTarget(enableRandomWrite: false);
            using var playback = _clip.CreatePlayback(allowGpu: false);
            var frame = new ClothBakedFrame(1, 2, 0.25f);

            playback.Write(frame, _target);

            Assert.That(playback.UsesGpu, Is.False);
            AssertMatches(ReadBack(_target), Expected(frame));
        }

        [Test]
        public void TheLoopBackToTheFirstFrameBlendsTowardsTheFirstFrame()
        {
            RequireReadback();
            _target = NewTarget(enableRandomWrite: false);
            using var playback = _clip.CreatePlayback(allowGpu: false);
            var frame = new ClothBakedFrame(FrameCount - 1, 0, 0.5f);

            playback.Write(frame, _target);

            AssertMatches(ReadBack(_target), Expected(frame));
        }

        [Test]
        public void RewindingRebuildsFromTheFirstFrame()
        {
            RequireReadback();
            _target = NewTarget(enableRandomWrite: false);
            using var playback = _clip.CreatePlayback(allowGpu: false);

            playback.Write(new ClothBakedFrame(3, 3, 0f), _target);
            playback.Write(new ClothBakedFrame(1, 1, 0f), _target);

            Assert.That(playback.DecodedFrame, Is.EqualTo(1));
            AssertMatches(ReadBack(_target), Expected(new ClothBakedFrame(1, 1, 0f)));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void TheGpuPlaybackGivesTheSameShapeAsTheCpu(bool enableRandomWrite)
        {
            RequireReadback();
            if (!ClothDctPlayback.TryResolve(null, out _, out _))
            {
                Assert.Ignore("Compute Shader で展開できない環境では CPU の展開だけを使う");
            }

            _target = NewTarget(enableRandomWrite);
            using var playback = _clip.CreatePlayback(allowGpu: true);
            Assert.That(playback.UsesGpu, Is.True);

            // 前へ進む・飛ばす・巻き戻す・ループの頭へ戻る、の順に流して、どれも CPU で展開した形と同じになることを見る。
            var frames = new[]
            {
                new ClothBakedFrame(0, 1, 0.5f),
                new ClothBakedFrame(1, 2, 0f),
                new ClothBakedFrame(3, 0, 0.75f),
                new ClothBakedFrame(1, 2, 0.25f),
            };
            foreach (var frame in frames)
            {
                playback.Write(frame, _target);
                AssertMatches(ReadBack(_target), Expected(frame));
                Assert.That(playback.DecodedFrame, Is.EqualTo(frame.From));
            }
        }

        [Test]
        public void ReleasingTheTargetStartsOverOnTheNextWrite()
        {
            _target = NewTarget(enableRandomWrite: false);
            _clip.Write(2d / FrameRate, true, _target);

            _clip.Release(_target);

            Assert.That(_clip.UsesGpu(_target), Is.False);
            Assert.DoesNotThrow(() => _clip.Write(0d, true, _target));
        }

        private RenderTexture NewTarget(bool enableRandomWrite)
        {
            var target = new RenderTexture(_clip.TextureWidth, _clip.TextureHeight, 0, ClothBakedClip.PositionFormat)
            {
                enableRandomWrite = enableRandomWrite,
                filterMode = FilterMode.Point,
            };
            target.Create();
            return target;
        }

        private float[] Expected(ClothBakedFrame frame)
        {
            var from = _clip.CreateDecoder();
            from.Seek(frame.From);
            var to = new float[from.Grid.StateLength];
            from.Peek(frame.To, to);
            var grid = from.Grid;
            var expected = new float[grid.TexelLength];
            for (var y = 0; y < grid.Height; y++)
            {
                for (var x = 0; x < grid.Width; x++)
                {
                    for (var c = 0; c < 3; c++)
                    {
                        var a = from.ValueAt(x, y, c);
                        expected[grid.TexelIndex(x, y, c)] = a + (to[grid.StateIndex(x, y, c)] - a) * frame.Blend;
                    }
                }
            }

            return expected;
        }

        private static void RequireReadback()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null || !SystemInfo.supportsAsyncGPUReadback)
            {
                Assert.Ignore("GPU から読み戻せない環境では書き出した中身を確かめられない");
            }
        }

        private static float[] ReadBack(RenderTexture target)
        {
            var request = AsyncGPUReadback.Request(target);
            request.WaitForCompletion();
            Assert.That(request.hasError, Is.False);
            var halfs = request.GetData<ushort>();
            var values = new float[target.width * target.height * 3];
            for (var i = 0; i < target.width * target.height; i++)
            {
                for (var c = 0; c < 3; c++)
                {
                    values[i * 3 + c] = Mathf.HalfToFloat(halfs[i * 4 + c]);
                }

                Assert.That(Mathf.HalfToFloat(halfs[i * 4 + 3]), Is.EqualTo(1f), $"alpha of texel {i}");
            }

            return values;
        }

        // half に丸めた分だけずれてよい。0..1 に正規化した値では 1 刻みが 2^-11 以下になる。
        private static void AssertMatches(float[] actual, float[] expected)
        {
            Assert.That(actual.Length, Is.EqualTo(expected.Length));
            for (var i = 0; i < actual.Length; i++)
            {
                Assert.That(actual[i], Is.EqualTo(expected[i]).Within(1e-3f), $"value {i}");
            }
        }
    }
}
