using System;
using GameKit.Meshes;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace GameKit.Cloth.Tests
{
    public sealed class ClothBakedLodTests
    {
        // ClothBakedTestClip の 4 頂点の四角形を、2 枚の三角形のまま (LOD0) と 1 枚に減らしたもの (LOD1)。
        private static readonly int[] FullQuad = { 0, 2, 1, 1, 2, 3 };
        private static readonly int[] HalfQuad = { 0, 2, 3 };

        private ClothBakedTestClip _baked;

        [SetUp]
        public void SetUp()
        {
            _baked = new ClothBakedTestClip();
        }

        [TearDown]
        public void TearDown()
        {
            _baked.Dispose();
        }

        private static ClothBakedLod[] TwoLevels()
        {
            return new[]
            {
                new ClothBakedLod(new[] { FullQuad }, 2, 0f, 1f),
                new ClothBakedLod(new[] { HalfQuad }, 1, 0.25f, 0.5f),
            };
        }

        [Test]
        public void ABakeSpecMakesNoLodsByDefault()
        {
            var spec = new ClothBakeSpec();

            Assert.That(spec.Lod.IsEmpty, Is.True);
            Assert.That(spec.MakesLods, Is.False);
            Assert.DoesNotThrow(spec.Validate);
        }

        [Test]
        public void TheLodFieldIsReadFromJsonAndKeepsTheDefaultsItDoesNotName()
        {
            var spec = new ClothBakeSpec();
            JsonUtility.FromJsonOverwrite(
                "{\"_frameRate\":24,\"_lod\":{\"_levels\":[{\"_ratio\":0.5,\"_maxError\":0.02},{\"_ratio\":0.2,\"_maxError\":0.05}],\"_lockBorder\":true}}",
                spec);

            Assert.DoesNotThrow(spec.Validate);
            Assert.That(spec.FrameRate, Is.EqualTo(24f));
            Assert.That(spec.MakesLods, Is.True);
            Assert.That(spec.Lod.Levels, Has.Count.EqualTo(2));
            Assert.That(spec.Lod.Levels[0].Ratio, Is.EqualTo(0.5f));
            Assert.That(spec.Lod.Levels[0].MaxError, Is.EqualTo(0.02f));
            Assert.That(spec.Lod.Levels[1].Ratio, Is.EqualTo(0.2f));
            Assert.That(spec.Lod.Levels[1].MaxError, Is.EqualTo(0.05f));
            Assert.That(spec.Lod.LockBorder, Is.True);
            Assert.That(spec.Lod.OptimizeVertexFetch, Is.False);
            Assert.That(spec.Lod.LibraryFolder, Is.EqualTo(MeshLodSpec.DefaultLibraryFolder));
        }

        [Test]
        public void ALodThatReordersTheVerticesIsRejected()
        {
            var lod = new MeshLodSpec { OptimizeVertexFetch = true };

            var e = Assert.Throws<ArgumentException>(() => new ClothBakeSpec { Lod = lod });
            StringAssert.Contains(nameof(MeshLodSpec.OptimizeVertexFetch), e.Message);

            var spec = new ClothBakeSpec();
            JsonUtility.FromJsonOverwrite("{\"_lod\":{\"_levels\":[{\"_ratio\":0.5,\"_maxError\":0.01}],\"_optimizeVertexFetch\":true}}", spec);
            Assert.Throws<ArgumentException>(spec.Validate);
        }

        [TestCase("{\"_lod\":{\"_levels\":[{\"_ratio\":0,\"_maxError\":0.01}]}}")]
        [TestCase("{\"_lod\":{\"_levels\":[{\"_ratio\":0.5,\"_maxError\":2}]}}")]
        [TestCase("{\"_lod\":{\"_levels\":[{\"_ratio\":0.5,\"_maxError\":0.01}],\"_libraryFolder\":\"\"}}")]
        public void ALodOutOfRangeIsRejected(string json)
        {
            var spec = new ClothBakeSpec();
            JsonUtility.FromJsonOverwrite(json, spec);

            var e = Assert.Throws<ArgumentException>(spec.Validate);
            StringAssert.StartsWith(nameof(ClothBakeSpec.Lod), e.Message);
        }

        [Test]
        public void TheCloneHoldsItsOwnLod()
        {
            var spec = new ClothBakeSpec { Lod = new MeshLodSpec() };
            var clone = spec.Clone();
            clone.Lod.SetLevels(new[] { new MeshLodLevel(0.9f, 0f) });

            Assert.That(spec.Lod.Levels, Has.Count.EqualTo(3));
            Assert.That(clone.Lod.Levels, Has.Count.EqualTo(1));
        }

        [Test]
        public void ALodKeepsEachSubMeshApart()
        {
            var lod = new ClothBakedLod(new[] { new[] { 0, 1, 2 }, Array.Empty<int>(), new[] { 2, 1, 3, 3, 1, 0 } }, 3, 0.1f, 0.5f);

            Assert.That(lod.SubMeshCount, Is.EqualTo(3));
            Assert.That(lod.IndexCount, Is.EqualTo(9));
            Assert.That(lod.CopySubMeshIndices(0), Is.EqualTo(new[] { 0, 1, 2 }));
            Assert.That(lod.CopySubMeshIndices(1), Is.Empty);
            Assert.That(lod.CopySubMeshIndices(2), Is.EqualTo(new[] { 2, 1, 3, 3, 1, 0 }));
            Assert.That(lod.TriangleCount, Is.EqualTo(3));
            Assert.That(lod.Error, Is.EqualTo(0.1f));
            Assert.That(lod.TargetRatio, Is.EqualTo(0.5f));
            Assert.Throws<ArgumentOutOfRangeException>(() => lod.CopySubMeshIndices(3));
        }

        [Test]
        public void ALodRejectsBadValues()
        {
            Assert.Throws<ArgumentNullException>(() => new ClothBakedLod(null, 0, 0f, 1f));
            Assert.Throws<ArgumentException>(() => new ClothBakedLod(new int[][] { null }, 0, 0f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ClothBakedLod(new[] { FullQuad }, -1, 0f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ClothBakedLod(new[] { FullQuad }, 2, float.NaN, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ClothBakedLod(new[] { FullQuad }, 2, 0f, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ClothBakedLod(new[] { FullQuad }, 2, 0f, 1.5f));
        }

        [Test]
        public void TheClipKeepsLodsWhoseIndicesStayWithinTheVertices()
        {
            _baked.Clip.SetLods(TwoLevels());

            Assert.That(_baked.Clip.Lods, Has.Count.EqualTo(2));
            Assert.That(_baked.Clip.Lods[0].CopySubMeshIndices(0), Is.EqualTo(FullQuad));
            Assert.That(_baked.Clip.Lods[1].CopySubMeshIndices(0), Is.EqualTo(HalfQuad));
            Assert.DoesNotThrow(_baked.Clip.Validate);
        }

        [TestCase(4)]
        [TestCase(-1)]
        public void AnIndexOutsideTheVerticesIsRejectedAndKeepsTheClip(int index)
        {
            _baked.Clip.SetLods(TwoLevels());
            var bad = new ClothBakedLod(new[] { new[] { 0, 1, index } }, 1, 0f, 0.5f);

            var e = Assert.Throws<ArgumentException>(() => _baked.Clip.SetLods(new[] { TwoLevels()[0], bad }));

            StringAssert.Contains("LOD 1", e.Message);
            StringAssert.Contains($"index {index}", e.Message);
            Assert.That(_baked.Clip.Lods, Has.Count.EqualTo(2));
            Assert.That(_baked.Clip.Lods[1].CopySubMeshIndices(0), Is.EqualTo(HalfQuad));
        }

        [Test]
        public void ALodWithAnotherSubMeshCountIsRejected()
        {
            var twoSubMeshes = new ClothBakedLod(new[] { FullQuad, HalfQuad }, 3, 0f, 1f);

            var e = Assert.Throws<ArgumentException>(() => _baked.Clip.SetLods(new[] { twoSubMeshes }));

            StringAssert.Contains("2 sub-meshes", e.Message);
            Assert.That(_baked.Clip.Lods, Is.Empty);
        }

        [Test]
        public void TheClipCopiesTheLods()
        {
            var lods = TwoLevels();
            _baked.Clip.SetLods(lods);

            Assert.That(_baked.Clip.Lods[0], Is.Not.SameAs(lods[0]));
            Assert.That(() => _baked.Clip.SetLods(null), Throws.TypeOf<ArgumentNullException>());
            Assert.That(() => _baked.Clip.SetLods(new ClothBakedLod[] { null }), Throws.ArgumentException);
        }

        [Test]
        public void AnEmptyListTakesTheLodsAway()
        {
            _baked.Clip.SetLods(TwoLevels());
            _baked.Clip.SetLods(Array.Empty<ClothBakedLod>());

            Assert.That(_baked.Clip.Lods, Is.Empty);
        }

        [Test]
        public void ValidateNoticesAMeshWhoseSubMeshesChangedAfterTheLodsWereMade()
        {
            _baked.Clip.SetLods(TwoLevels());
            _baked.Mesh.subMeshCount = 2;

            Assert.Throws<InvalidOperationException>(_baked.Clip.Validate);
        }

        [Test]
        public void TheCompressedClipCarriesTheLods()
        {
            _baked.Clip.SetLods(TwoLevels());
            var compressed = _baked.Compress(1f);
            try
            {
                Assert.That(compressed.Lods, Has.Count.EqualTo(2));
                Assert.That(compressed.Clip.Lods, Has.Count.EqualTo(2));
                Assert.That(compressed.Clip.Lods[1].CopySubMeshIndices(0), Is.EqualTo(HalfQuad));
                Assert.DoesNotThrow(compressed.Validate);
            }
            finally
            {
                Object.DestroyImmediate(compressed);
            }
        }

        [Test]
        public void TransitionHeightsComeFromThePlaybackSpecAndTheLastLevelIsNeverCulled()
        {
            var playback = new ClothPlaybackSpec();

            Assert.That(playback.LodTransitionHeights, Is.EqualTo(new[] { 0.5f, 0.25f, 0.1f }));
            Assert.That(playback.LodTransitionHeight(0, 2), Is.EqualTo(0.5f));
            Assert.That(playback.LodTransitionHeight(1, 2), Is.EqualTo(0f));
            Assert.That(playback.LodTransitionHeight(2, 4), Is.EqualTo(0.1f));
            Assert.That(playback.LodTransitionHeight(3, 4), Is.EqualTo(0f));
            Assert.That(playback.LodTransitionHeight(3, 6), Is.EqualTo(0.05f).Within(1e-6f));
            Assert.That(playback.LodTransitionHeight(4, 6), Is.EqualTo(0.025f).Within(1e-6f));
            Assert.That(playback.LodTransitionHeight(0, 1), Is.EqualTo(0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => playback.LodTransitionHeight(2, 2));
            Assert.Throws<ArgumentOutOfRangeException>(() => playback.LodTransitionHeight(0, 0));

            playback.SetLodTransitionHeights(Array.Empty<float>());
            Assert.That(playback.LodTransitionHeight(0, 3), Is.EqualTo(0.5f));
            Assert.That(playback.LodTransitionHeight(1, 3), Is.EqualTo(0.25f));
        }

        [Test]
        public void TransitionHeightsMustShrinkWithinZeroAndOne()
        {
            var playback = new ClothPlaybackSpec();

            Assert.Throws<ArgumentOutOfRangeException>(() => playback.SetLodTransitionHeights(new[] { 0.5f, 0.5f }));
            Assert.Throws<ArgumentOutOfRangeException>(() => playback.SetLodTransitionHeights(new[] { 1f }));
            Assert.Throws<ArgumentOutOfRangeException>(() => playback.SetLodTransitionHeights(new[] { 0.3f, 0f }));
            Assert.Throws<ArgumentOutOfRangeException>(() => playback.SetLodTransitionHeights(new[] { float.NaN }));
            Assert.That(playback.LodTransitionHeights, Is.EqualTo(ClothPlaybackSpec.DefaultLodTransitionHeights()));

            playback.SetLodTransitionHeights(new[] { 0.6f, 0.2f });
            var clone = playback.Clone();
            playback.SetLodTransitionHeights(new[] { 0.4f });

            Assert.That(clone.LodTransitionHeights, Is.EqualTo(new[] { 0.6f, 0.2f }));
        }

        [Test]
        public void ThePlayerSwitchesTheLodsByDistanceAndSendsEveryLevelTheSameFrame()
        {
            _baked.Clip.SetLods(TwoLevels());
            var gameObject = new GameObject("baked cloth with LODs");
            var player = gameObject.AddComponent<ClothBakedPlayer>();
            try
            {
                player.Clip = _baked.Clip;
                Assert.That(player.Play(), Is.True);
                player.Advance(0.5f / ClothBakedTestClip.FrameRate);

                Assert.That(player.LodCount, Is.EqualTo(2));
                Assert.That(player.LodRenderers, Has.Count.EqualTo(2));
                var group = player.LodGroup;
                Assert.That(group, Is.Not.Null);
                var lods = group.GetLODs();
                Assert.That(lods, Has.Length.EqualTo(2));
                Assert.That(lods[0].screenRelativeTransitionHeight, Is.EqualTo(0.5f));
                Assert.That(lods[1].screenRelativeTransitionHeight, Is.EqualTo(0f));
                Assert.That(lods[0].renderers, Is.EqualTo(new Renderer[] { player.LodRenderers[0] }));
                Assert.That(lods[1].renderers, Is.EqualTo(new Renderer[] { player.LodRenderers[1] }));

                var lod0 = player.LodRenderers[0].GetComponent<MeshFilter>().sharedMesh;
                var lod1 = player.LodRenderers[1].GetComponent<MeshFilter>().sharedMesh;
                Assert.That(lod0, Is.SameAs(player.PlaybackMesh));
                Assert.That(lod0.GetIndices(0), Is.EqualTo(FullQuad));
                Assert.That(lod1.GetIndices(0), Is.EqualTo(HalfQuad));
                Assert.That(lod1.vertexCount, Is.EqualTo(_baked.Mesh.vertexCount));
                Assert.That(lod1.HasVertexAttribute(VertexAttribute.TexCoord0 + player.TexelChannel), Is.True);
                Assert.That(lod1.bounds, Is.EqualTo(lod0.bounds));
                Assert.That(gameObject.GetComponent<MeshRenderer>().forceRenderingOff, Is.True);

                var own = new MaterialPropertyBlock();
                gameObject.GetComponent<MeshRenderer>().GetPropertyBlock(own);
                foreach (var lodRenderer in player.LodRenderers)
                {
                    var block = new MaterialPropertyBlock();
                    lodRenderer.GetPropertyBlock(block);
                    Assert.That(block.GetVector(ClothBakedPlayer.FramesId), Is.EqualTo(own.GetVector(ClothBakedPlayer.FramesId)));
                    Assert.That(block.GetTexture(ClothBakedPlayer.PositionsId), Is.SameAs(_baked.Texture));
                    Assert.That(lodRenderer.sharedMaterial, Is.SameAs(player.PlaybackMaterial));
                }

                Assert.That(own.GetVector(ClothBakedPlayer.FramesId), Is.EqualTo(new Vector4(0f, 1f, 0.5f, 0f)));
            }
            finally
            {
                player.Deactivate();
                Assert.That(player.LodGroup, Is.Null);
                Assert.That(player.LodRenderers, Is.Empty);
                Assert.That(player.LodCount, Is.EqualTo(0));
                Assert.That(gameObject.GetComponent<MeshRenderer>().forceRenderingOff, Is.False);
                Assert.That(gameObject.transform.childCount, Is.EqualTo(0));
                Object.DestroyImmediate(gameObject);
            }
        }

        [Test]
        public void APlayerOfAClipWithoutLodsDrawsTheWholeMeshItself()
        {
            var gameObject = new GameObject("baked cloth");
            var player = gameObject.AddComponent<ClothBakedPlayer>();
            try
            {
                player.Clip = _baked.Clip;
                Assert.That(player.Play(), Is.True);

                Assert.That(player.LodCount, Is.EqualTo(0));
                Assert.That(player.LodGroup, Is.Null);
                Assert.That(player.LodRenderers, Is.Empty);
                Assert.That(player.PlaybackMesh.GetIndices(0), Is.EqualTo(FullQuad));
                Assert.That(gameObject.GetComponent<MeshRenderer>().forceRenderingOff, Is.False);
                Assert.That(gameObject.transform.childCount, Is.EqualTo(0));
            }
            finally
            {
                player.Deactivate();
                Object.DestroyImmediate(gameObject);
            }
        }

        [Test]
        public void ThePlayerPlaysTheLodsOfACompressedClip()
        {
            _baked.Clip.SetLods(TwoLevels());
            var compressed = _baked.Compress(1f);
            var gameObject = new GameObject("compressed cloth with LODs");
            var player = gameObject.AddComponent<ClothBakedPlayer>();
            try
            {
                player.CompressedClip = compressed;
                Assert.That(player.Play(), Is.True);

                Assert.That(player.LodCount, Is.EqualTo(2));
                Assert.That(player.LodRenderers, Has.Count.EqualTo(2));
                Assert.That(player.LodRenderers[1].GetComponent<MeshFilter>().sharedMesh.GetIndices(0), Is.EqualTo(HalfQuad));
            }
            finally
            {
                player.Deactivate();
                Object.DestroyImmediate(gameObject);
                Object.DestroyImmediate(compressed);
            }
        }
    }
}
