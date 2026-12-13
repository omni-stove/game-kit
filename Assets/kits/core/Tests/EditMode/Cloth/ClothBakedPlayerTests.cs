using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace GameKit.Cloth.Tests
{
    public sealed class ClothBakedPlayerTests
    {
        private const float FrameSeconds = 1f / ClothBakedTestClip.FrameRate;

        private ClothBakedTestClip _baked;
        private GameObject _gameObject;
        private ClothBakedPlayer _player;
        private MaterialPropertyBlock _block;

        [SetUp]
        public void SetUp()
        {
            _baked = new ClothBakedTestClip();
            _gameObject = new GameObject("baked cloth");
            _player = _gameObject.AddComponent<ClothBakedPlayer>();
            _player.Clip = _baked.Clip;
            _block = new MaterialPropertyBlock();
        }

        [TearDown]
        public void TearDown()
        {
            // 編集中は OnDestroy が呼ばれないので、作った複製をここで片付ける。
            _player.Deactivate();
            Object.DestroyImmediate(_gameObject);
            _baked.Dispose();
        }

        private Vector4 SentFrames()
        {
            _gameObject.GetComponent<MeshRenderer>().GetPropertyBlock(_block);
            return _block.GetVector(ClothBakedPlayer.FramesId);
        }

        [Test]
        public void DefaultsAreFixed()
        {
            Assert.That(ClothBakedPlayer.DefaultPlayOnEnable, Is.True);
            Assert.That(ClothBakedPlayer.ShaderResourcePath, Is.EqualTo("GameKitCloth/ClothBakedPlayback"));
            Assert.That(ClothBakedPlayer.FirstTexelChannel, Is.EqualTo(1));
            Assert.That(ClothBakedPlayer.LastTexelChannel, Is.EqualTo(7));
            Assert.That(_player.PlayOnEnable, Is.True);
            Assert.That(_player.IsActive, Is.False);
            Assert.That(_player.TexelChannel, Is.EqualTo(ClothBakedPlayer.NoTexelChannel));
            Assert.That(Resources.Load<Shader>(ClothBakedPlayer.ShaderResourcePath), Is.Not.Null);
        }

        [Test]
        public void HalfAFrameInSendsBothFramesAndHalf()
        {
            Assert.That(_player.Play(), Is.True);

            _player.PlaybackTime = 0.5d * FrameSeconds;

            Assert.That(_player.CurrentFrame, Is.EqualTo(new ClothBakedFrame(0, 1, 0.5f)));
            Assert.That(SentFrames(), Is.EqualTo(new Vector4(0f, 1f, 0.5f, 0f)));
        }

        [Test]
        public void AdvancingHalfAFrameSendsBothFramesAndHalf()
        {
            _player.Play();

            _player.Advance(0.5f * FrameSeconds);

            var frames = SentFrames();
            Assert.That(frames.x, Is.EqualTo(0f));
            Assert.That(frames.y, Is.EqualTo(1f));
            Assert.That(frames.z, Is.EqualTo(0.5f).Within(1e-5f));
        }

        [Test]
        public void ItSendsTheTextureLayoutAndBounds()
        {
            _player.Play();

            _gameObject.GetComponent<MeshRenderer>().GetPropertyBlock(_block);
            Assert.That(_block.GetTexture(ClothBakedPlayer.PositionsId), Is.SameAs(_baked.Texture));
            Assert.That(_block.GetVector(ClothBakedPlayer.LayoutId), Is.EqualTo(new Vector4(2f, 2f, 0f, 0f)));
            Assert.That(_block.GetVector(ClothBakedPlayer.BoundsMinId), Is.EqualTo(new Vector4(0f, 0f, 0f, 0f)));
            Assert.That(_block.GetVector(ClothBakedPlayer.BoundsSizeId), Is.EqualTo(new Vector4(2f, 2f, 2f, 0f)));
        }

        [Test]
        public void WithoutLoopItStopsOnTheLastFrame()
        {
            _player.Playback.Loop = false;
            _player.Play();

            _player.Advance(10f);

            Assert.That(_player.IsPlaying, Is.False);
            Assert.That(_player.PlaybackTime, Is.EqualTo(FrameSeconds).Within(1e-6));
            Assert.That(_player.CurrentFrame, Is.EqualTo(new ClothBakedFrame(1, 1, 0f)));
            Assert.That(SentFrames(), Is.EqualTo(new Vector4(1f, 1f, 0f, 0f)));
        }

        [Test]
        public void PlayingAgainAfterTheEndStartsOver()
        {
            _player.Playback.Loop = false;
            _player.Play();
            _player.Advance(10f);

            Assert.That(_player.Play(), Is.True);

            Assert.That(_player.IsPlaying, Is.True);
            Assert.That(_player.PlaybackTime, Is.EqualTo(0d));
            Assert.That(_player.CurrentFrame, Is.EqualTo(new ClothBakedFrame(0, 1, 0f)));
        }

        [Test]
        public void WithLoopItKeepsGoingPastTheLastFrame()
        {
            _player.Play();

            _player.PlaybackTime = 1.5d * FrameSeconds;

            Assert.That(_player.IsPlaying, Is.True);
            Assert.That(_player.CurrentFrame, Is.EqualTo(new ClothBakedFrame(1, 0, 0.5f)));
        }

        [Test]
        public void StopHoldsThePose()
        {
            _player.Play();
            _player.PlaybackTime = 0.5d * FrameSeconds;

            _player.Stop();
            _player.Advance(FrameSeconds);

            Assert.That(_player.IsPlaying, Is.False);
            Assert.That(_player.IsActive, Is.True);
            Assert.That(_player.CurrentFrame, Is.EqualTo(new ClothBakedFrame(0, 1, 0.5f)));
        }

        [Test]
        public void PlaybackTimeRejectsNegativeAndInfiniteValues()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => _player.PlaybackTime = -1d);
            Assert.Throws<System.ArgumentOutOfRangeException>(() => _player.PlaybackTime = double.NaN);
            Assert.Throws<System.ArgumentOutOfRangeException>(() => _player.Advance(float.PositiveInfinity));
        }

        [Test]
        public void TexelCoordinatesGoIntoTheFirstFreeUvChannel()
        {
            _player.Play();

            var uvs = new List<Vector2>();
            _player.PlaybackMesh.GetUVs(1, uvs);

            Assert.That(_player.TexelChannel, Is.EqualTo(1));
            Assert.That(uvs, Is.EqualTo(new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) }));
            Assert.That(_player.PlaybackMaterial.IsKeywordEnabled("_CLOTH_TEXEL_UV1"), Is.True);
            Assert.That(_player.PlaybackMaterial.IsKeywordEnabled("_CLOTH_TEXEL_UV2"), Is.False);
        }

        [Test]
        public void AUsedUvChannelIsSkipped()
        {
            _baked.Mesh.SetUVs(1, new[] { Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero });
            _player.Play();

            var uvs = new List<Vector2>();
            _player.PlaybackMesh.GetUVs(2, uvs);

            Assert.That(_player.TexelChannel, Is.EqualTo(2));
            Assert.That(uvs[3], Is.EqualTo(new Vector2(1f, 1f)));
            Assert.That(_player.PlaybackMaterial.IsKeywordEnabled("_CLOTH_TEXEL_UV2"), Is.True);
            Assert.That(_player.PlaybackMaterial.IsKeywordEnabled("_CLOTH_TEXEL_UV1"), Is.False);
        }

        [Test]
        public void TheSourceMeshIsLeftAsItWas()
        {
            _player.Play();

            Assert.That(_player.PlaybackMesh, Is.Not.SameAs(_baked.Mesh));
            Assert.That(_baked.Mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord1), Is.False);
            Assert.That(_gameObject.GetComponent<MeshFilter>().sharedMesh, Is.SameAs(_player.PlaybackMesh));
        }

        [Test]
        public void TheMeshBoundsCoverTheBakedRange()
        {
            _player.Play();

            Assert.That(_player.PlaybackMesh.bounds.min, Is.EqualTo(ClothBakedTestClip.BoundsMin));
            Assert.That(_player.PlaybackMesh.bounds.max, Is.EqualTo(ClothBakedTestClip.BoundsMax));
        }

        [Test]
        public void WithoutAMaterialItUsesTheResourcesShader()
        {
            _player.Play();

            var renderer = _gameObject.GetComponent<MeshRenderer>();
            Assert.That(_player.PlaybackMaterial.shader, Is.SameAs(Resources.Load<Shader>(ClothBakedPlayer.ShaderResourcePath)));
            Assert.That(renderer.sharedMaterial, Is.SameAs(_player.PlaybackMaterial));
        }

        [Test]
        public void AGivenMaterialIsCopiedAndLeftUntouched()
        {
            var shader = Resources.Load<Shader>(ClothBakedPlayer.ShaderResourcePath);
            var material = new Material(shader) { name = "custom", color = Color.red };
            try
            {
                _player.Material = material;
                _player.Play();

                Assert.That(_player.PlaybackMaterial, Is.Not.SameAs(material));
                Assert.That(_player.PlaybackMaterial.color, Is.EqualTo(Color.red));
                Assert.That(material.IsKeywordEnabled("_CLOTH_TEXEL_UV1"), Is.False);
            }
            finally
            {
                _player.Deactivate();
                Object.DestroyImmediate(material);
            }
        }

        [Test]
        public void DeactivatePutsBackTheRendererAsItWas()
        {
            var filter = _gameObject.GetComponent<MeshFilter>();
            var renderer = _gameObject.GetComponent<MeshRenderer>();
            var original = new Mesh { name = "original" };
            try
            {
                filter.sharedMesh = original;
                _player.Play();
                var playbackMesh = _player.PlaybackMesh;

                _player.Deactivate();

                Assert.That(_player.IsActive, Is.False);
                Assert.That(_player.IsPlaying, Is.False);
                Assert.That(_player.PlaybackMesh, Is.Null);
                Assert.That(filter.sharedMesh, Is.SameAs(original));
                Assert.That(playbackMesh == null, Is.True);
                Assert.That(renderer.HasPropertyBlock(), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(original);
            }
        }

        [Test]
        public void AnEmptyClipWarnsOnce()
        {
            _player.Clip = null;
            LogAssert.Expect(LogType.Warning, new Regex(@"^\[Cloth\] .*no baked clip"));

            Assert.That(_player.Play(), Is.False);
            Assert.That(_player.Play(), Is.False);

            Assert.That(_player.IsActive, Is.False);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void ABrokenClipWarnsOnce()
        {
            var broken = ScriptableObject.CreateInstance<ClothBakedClip>();
            broken.name = "broken";
            try
            {
                _player.Clip = broken;
                LogAssert.Expect(LogType.Warning, new Regex(@"^\[Cloth\] .*broken"));

                Assert.That(_player.Activate(), Is.False);
                Assert.That(_player.Play(), Is.False);

                LogAssert.NoUnexpectedReceived();
            }
            finally
            {
                Object.DestroyImmediate(broken);
            }
        }

        [Test]
        public void AClipWithoutARawPositionTextureWarnsOnce()
        {
            var compressed = ScriptableObject.CreateInstance<ClothBakedClip>();
            compressed.name = "compressed";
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
            try
            {
                _player.Clip = compressed;
                LogAssert.Expect(LogType.Warning, new Regex(@"^\[Cloth\] .*no raw position texture"));

                Assert.That(_player.Play(), Is.False);
                Assert.That(_player.Play(), Is.False);

                LogAssert.NoUnexpectedReceived();
            }
            finally
            {
                Object.DestroyImmediate(compressed);
            }
        }

        [Test]
        public void AClipDestroyedWhilePlayingStopsWithAWarning()
        {
            _player.Play();
            LogAssert.Expect(LogType.Warning, new Regex(@"^\[Cloth\] .*destroyed while playing"));

            Object.DestroyImmediate(_baked.Clip);
            _player.Advance(FrameSeconds);

            Assert.That(_player.IsActive, Is.False);
            Assert.That(_gameObject.GetComponent<MeshFilter>().sharedMesh, Is.Null);
        }

        [Test]
        public void TheRawClipIsReadOnTheCpuAtTheCurrentFrame()
        {
            _player.Play();
            _player.PlaybackTime = 0.5d * FrameSeconds;
            var positions = new List<Vector3>();

            _player.ReadPositions(positions);

            Assert.That(_player.IsCompressed, Is.False);
            Assert.That(_player.FrameSource, Is.InstanceOf<ClothVatSource>());
            Assert.That(_player.FrameSource.Clip, Is.SameAs(_baked.Clip));
            Assert.That(_player.PositionTexture, Is.SameAs(_baked.Texture));
            Assert.That(positions, Has.Count.EqualTo(ClothBakedTestClip.Texels.Length));
            for (var v = 0; v < positions.Count; v++)
            {
                var expected = ClothBakedTestClip.Position(v, new ClothBakedFrame(0, 1, 0.5f));
                Assert.That(Vector3.Distance(positions[v], expected), Is.LessThan(1e-5f), $"vertex {v}");
            }
        }

        [Test]
        public void ACompressedClipPlaysFromADecodedFrameTexture()
        {
            var compressed = _baked.Compress(0.1f);
            try
            {
                _player.CompressedClip = compressed;

                Assert.That(_player.Clip, Is.Null);
                Assert.That(_player.Play(), Is.True);
                _player.PlaybackTime = 0.5d * FrameSeconds;

                Assert.That(_player.IsCompressed, Is.True);
                Assert.That(_player.FrameSource, Is.SameAs(compressed));
                Assert.That(_player.CurrentFrame, Is.EqualTo(new ClothBakedFrame(0, 1, 0.5f)));
                var target = _player.PositionTexture as RenderTexture;
                Assert.That(target, Is.Not.Null);
                Assert.That(target.width, Is.EqualTo(ClothBakedTestClip.Width));
                Assert.That(target.height, Is.EqualTo(ClothBakedTestClip.Height));
                Assert.That(target.graphicsFormat, Is.EqualTo(ClothBakedClip.PositionFormat));

                _gameObject.GetComponent<MeshRenderer>().GetPropertyBlock(_block);
                Assert.That(_block.GetTexture(ClothBakedPlayer.PositionsId), Is.SameAs(target));
                // 書き出し先は混ぜ終えた 1 フレームだけを持つので、シェーダーには 0 番を引かせる。
                Assert.That(SentFrames(), Is.EqualTo(Vector4.zero));
                Assert.That(_block.GetVector(ClothBakedPlayer.LayoutId), Is.EqualTo(new Vector4(2f, 2f, 0f, 0f)));
                Assert.That(_block.GetVector(ClothBakedPlayer.BoundsSizeId), Is.EqualTo(new Vector4(2f, 2f, 2f, 0f)));
            }
            finally
            {
                _player.Deactivate();
                Object.DestroyImmediate(compressed);
            }
        }

        [Test]
        public void TheCompressedClipIsReadOnTheCpuWithinItsTolerance()
        {
            const float toleranceMillimeters = 0.1f;
            var compressed = _baked.Compress(toleranceMillimeters);
            try
            {
                _player.CompressedClip = compressed;
                _player.Play();
                var positions = new List<Vector3>();
                foreach (var time in new[] { 0d, 0.25d, 0.5d, 1d, 1.5d })
                {
                    _player.PlaybackTime = time * FrameSeconds;
                    _player.ReadPositions(positions);

                    Assert.That(positions, Has.Count.EqualTo(ClothBakedTestClip.Texels.Length));
                    for (var v = 0; v < positions.Count; v++)
                    {
                        var expected = ClothBakedTestClip.Position(v, _player.CurrentFrame);
                        Assert.That(Vector3.Distance(positions[v], expected), Is.LessThanOrEqualTo(toleranceMillimeters * 0.001f + 1e-5f), $"time {time} vertex {v}");
                    }
                }
            }
            finally
            {
                _player.Deactivate();
                Object.DestroyImmediate(compressed);
            }
        }

        [Test]
        public void DeactivatingACompressedClipDestroysItsFrameTexture()
        {
            var compressed = _baked.Compress(0.1f);
            try
            {
                _player.CompressedClip = compressed;
                _player.Play();
                var target = (RenderTexture)_player.PositionTexture;

                _player.Deactivate();

                Assert.That(target == null, Is.True);
                Assert.That(_player.PositionTexture, Is.Null);
                Assert.That(_player.FrameSource, Is.Null);
                Assert.That(compressed.UsesGpu(target), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(compressed);
            }
        }

        [Test]
        public void SettingOneClipEmptiesTheOther()
        {
            var compressed = _baked.Compress(0.1f);
            try
            {
                _player.CompressedClip = compressed;
                Assert.That(_player.Clip, Is.Null);

                _player.Clip = _baked.Clip;
                Assert.That(_player.CompressedClip, Is.Null);
                Assert.That(_player.Clip, Is.SameAs(_baked.Clip));
            }
            finally
            {
                Object.DestroyImmediate(compressed);
            }
        }

        [Test]
        public void BothClipsAtOnceWarnOnce()
        {
            var compressed = _baked.Compress(0.1f);
            try
            {
                // Inspector では 2 つの欄を両方埋められるので、setter を通さずに書く。
                var serialized = new UnityEditor.SerializedObject(_player);
                serialized.FindProperty("_compressedClip").objectReferenceValue = compressed;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                LogAssert.Expect(LogType.Warning, new Regex(@"^\[Cloth\] .*both raw clip"));

                Assert.That(_player.Play(), Is.False);
                Assert.That(_player.Play(), Is.False);

                LogAssert.NoUnexpectedReceived();
            }
            finally
            {
                Object.DestroyImmediate(compressed);
            }
        }

        [Test]
        public void ACompressedClipDestroyedWhilePlayingStopsWithAWarning()
        {
            var compressed = _baked.Compress(0.1f);
            _player.CompressedClip = compressed;
            _player.Play();
            LogAssert.Expect(LogType.Warning, new Regex(@"^\[Cloth\] .*destroyed while playing"));

            Object.DestroyImmediate(compressed);
            _player.Advance(FrameSeconds);

            Assert.That(_player.IsActive, Is.False);
        }

        [Test]
        public void ReadingPositionsNeedsAPlayingClip()
        {
            Assert.Throws<System.InvalidOperationException>(() => _player.ReadPositions(new List<Vector3>()));
            _player.Play();
            Assert.Throws<System.ArgumentNullException>(() => _player.ReadPositions(null));
        }

        [Test]
        public void ChangingTheClipWhilePlayingKeepsPlaying()
        {
            using var other = new ClothBakedTestClip();
            _player.Play();

            _player.Clip = other.Clip;

            Assert.That(_player.IsActive, Is.True);
            Assert.That(_player.IsPlaying, Is.True);
            _gameObject.GetComponent<MeshRenderer>().GetPropertyBlock(_block);
            Assert.That(_block.GetTexture(ClothBakedPlayer.PositionsId), Is.SameAs(other.Texture));
        }
    }
}
