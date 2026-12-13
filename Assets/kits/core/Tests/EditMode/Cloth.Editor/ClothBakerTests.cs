using System;
using System.Collections.Generic;
using GameKit.Cloth.Tests;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Cloth.Editor.Tests
{
    public sealed class ClothBakerTests
    {
        private const string PartId = "plane";
        private const int Columns = ClothTestMeshes.DefaultPlaneColumns;
        private const int Rows = ClothTestMeshes.DefaultPlaneRows;
        private const float FrameRate = 30f;
        private const float Duration = 1f;
        private const float LooseShapeCompliance = 1f;
        private const float MinimumDrop = 0.01f;
        // half は仮数が 10 ビットなので、0..1 に正規化した値の誤差は 2^-11 に収まる。丸めの向きの分だけ倍の幅を見る。
        private const float HalfTolerance = 1f / 1024f;

        private readonly List<Object> _created = new List<Object>();
        private ClothTestRig _rig;
        private ClothDeformer _deformer;

        [SetUp]
        public void SetUp()
        {
            var mesh = ClothTestMeshes.CreatePlane();
            _rig = ClothTestMeshes.CreateRig(mesh);
            // 縦に垂れた布は重力で伸びるだけなので、横に寝かせて上の辺だけを留め、落ちる向きに揺らす。
            _rig.Root.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            var pins = new float[mesh.vertexCount];
            for (var vertex = 0; vertex < pins.Length; vertex++)
            {
                pins[vertex] = vertex / (Columns + 1) == 0 ? ClothPart.FixedWeight : ClothPart.FreeWeight;
            }

            var part = new ClothPart(PartId);
            part.SetPinWeights(pins);
            part.Motion.ShapeCompliance = LooseShapeCompliance;
            var setting = Track(ScriptableObject.CreateInstance<ClothSetting>());
            setting.Mesh = mesh;
            setting.SetParts(new[] { part });
            ClothCooker.Cook(setting);

            _deformer = _rig.Root.AddComponent<ClothDeformer>();
            _deformer.Setting = setting;
        }

        [TearDown]
        public void TearDown()
        {
            // 編集中は OnDestroy が呼ばれないので、ソルバーの NativeArray をここで手放す。
            if (_deformer != null)
            {
                _deformer.Deactivate();
            }

            _rig?.Dispose();
            _rig = null;
            foreach (var created in _created)
            {
                if (created != null)
                {
                    Object.DestroyImmediate(created);
                }
            }

            _created.Clear();
        }

        [Test]
        public void ASecondOfThirtyFramesGivesEveryFrameAndATexelPerVertex()
        {
            var spec = Spec();
            using var result = ClothBaker.Bake(_deformer, spec);
            var clip = result.Clip;
            var vertexCount = _rig.Mesh.vertexCount;

            // ClothBakeSpec は始めと終わりの両方のフレームを数えるので、1 秒 30fps は 30 コマの間を挟む 31 枚になる。
            Assert.That(spec.FrameCount, Is.EqualTo(31));
            Assert.That(clip.FrameCount, Is.EqualTo(spec.FrameCount));
            Assert.That(clip.FrameRate, Is.EqualTo(FrameRate));
            Assert.That(clip.Duration(false), Is.EqualTo(Duration).Within(1e-6));
            Assert.That(clip.VertexCount, Is.EqualTo(vertexCount));
            Assert.That(clip.Texels, Has.Count.EqualTo(vertexCount));
            Assert.That(clip.TextureWidth * clip.TextureHeight, Is.GreaterThanOrEqualTo(vertexCount));
            Assert.That(clip.SourceMesh, Is.SameAs(_rig.Mesh));
            Assert.DoesNotThrow(clip.Validate);

            var texture = result.Positions;
            Assert.That(texture.format, Is.EqualTo(ClothBaker.PositionTextureFormat));
            Assert.That(texture.graphicsFormat, Is.EqualTo(ClothBakedClip.PositionFormat));
            Assert.That(texture.width, Is.EqualTo(clip.TextureWidth));
            Assert.That(texture.height, Is.EqualTo(clip.TextureHeight * clip.FrameCount));
            Assert.That(texture.mipmapCount, Is.EqualTo(1));
            Assert.That(texture.filterMode, Is.EqualTo(FilterMode.Point));
        }

        [Test]
        public void GravityLowersTheLastFrameBelowTheFirst()
        {
            using var result = ClothBaker.Bake(_deformer, Spec());
            var first = Decode(result, 0);
            var last = Decode(result, result.Clip.FrameCount - 1);
            var toWorld = _rig.Root.transform.localToWorldMatrix;

            Assert.That(AverageFreeHeight(last, toWorld), Is.LessThan(AverageFreeHeight(first, toWorld) - MinimumDrop));
        }

        [Test]
        public void DenormalizedTexelsMatchTheDeformedMeshWithinHalfPrecision()
        {
            var expected = new List<Vector3[]>();
            using var result = ClothBaker.Bake(_deformer, Spec(), (frame, mesh) =>
            {
                Assert.That(frame, Is.EqualTo(expected.Count));
                expected.Add(mesh.vertices);
            });
            var clip = result.Clip;
            var size = clip.BoundsMax - clip.BoundsMin;

            Assert.That(expected, Has.Count.EqualTo(clip.FrameCount));
            for (var frame = 0; frame < clip.FrameCount; frame++)
            {
                var decoded = Decode(result, frame);
                for (var v = 0; v < decoded.Length; v++)
                {
                    var difference = decoded[v] - expected[frame][v];
                    Assert.That(Mathf.Abs(difference.x), Is.LessThanOrEqualTo((size.x * HalfTolerance) + 1e-6f), $"frame {frame} vertex {v} x");
                    Assert.That(Mathf.Abs(difference.y), Is.LessThanOrEqualTo((size.y * HalfTolerance) + 1e-6f), $"frame {frame} vertex {v} y");
                    Assert.That(Mathf.Abs(difference.z), Is.LessThanOrEqualTo((size.z * HalfTolerance) + 1e-6f), $"frame {frame} vertex {v} z");
                }
            }
        }

        [Test]
        public void TheBoundsHoldEveryBakedPosition()
        {
            using var result = ClothBaker.Bake(_deformer, Spec());
            var clip = result.Clip;
            var pixels = result.Positions.GetPixelData<ushort>(0);

            for (var frame = 0; frame < clip.FrameCount; frame++)
            {
                for (var v = 0; v < clip.VertexCount; v++)
                {
                    var texel = clip.Texels[v];
                    var at = ClothBaker.PixelIndex(clip.TextureWidth, clip.TextureHeight, frame, texel.x, texel.y) * ClothBaker.ChannelsPerTexel;
                    for (var channel = 0; channel < 3; channel++)
                    {
                        Assert.That(Mathf.HalfToFloat(pixels[at + channel]), Is.InRange(0f, 1f));
                    }

                    Assert.That(Mathf.HalfToFloat(pixels[at + 3]), Is.EqualTo(ClothBaker.FilledAlpha));
                }
            }
        }

        [Test]
        public void BakingLeavesTheDeformerAndItsTransformsAsTheyWere()
        {
            var rotation = _rig.Root.transform.rotation;
            var lowerBone = _rig.Bones[1].localPosition;
            Assert.That(_deformer.SolverKind, Is.EqualTo(ClothDeformer.DefaultSolverKind));

            using (ClothBaker.Bake(_deformer, Spec()))
            {
            }

            Assert.That(_deformer.SolverKind, Is.EqualTo(ClothDeformer.DefaultSolverKind));
            Assert.That(_deformer.IsSimulating, Is.False);
            Assert.That(_rig.Renderer.forceRenderingOff, Is.False);
            Assert.That(_rig.Root.transform.rotation, Is.EqualTo(rotation));
            Assert.That(_rig.Bones[1].localPosition, Is.EqualTo(lowerBone));
        }

        [Test]
        public void AParentAnimationMovesTheClothAndIsPutBackAfterwards()
        {
            const float shift = 0.5f;
            var parent = new GameObject("Mover");
            Track(parent);
            _rig.Root.transform.SetParent(parent.transform, true);
            var clip = Track(new AnimationClip { legacy = true });
            clip.SetCurve(string.Empty, typeof(Transform), "localPosition.x", AnimationCurve.Linear(0f, 0f, Duration, shift));
            var animation = parent.AddComponent<Animation>();
            animation.clip = clip;

            using var result = ClothBaker.Bake(_deformer, Spec());

            Assert.That(parent.transform.localPosition, Is.EqualTo(Vector3.zero));
            var still = StillFrames();
            try
            {
                var moved = Decode(result, result.Clip.FrameCount - 1);
                var stillLast = Decode(still, still.Clip.FrameCount - 1);
                var hem = ClothTestMeshes.VertexIndex(Rows, Columns / 2, Columns);
                // 親だけが動くと布は慣性で後ろへ残るので、メッシュの空間では止まって焼いたときと違う位置になる。
                Assert.That(Vector3.Distance(moved[hem], stillLast[hem]), Is.GreaterThan(MinimumDrop));
            }
            finally
            {
                still.Dispose();
            }
        }

        [Test]
        public void EachTexelLayoutKindHasItsLayout()
        {
            Assert.That(ClothBaker.LayoutFor(ClothTexelLayoutKind.Linear), Is.InstanceOf<ClothLinearTexelLayout>());
            Assert.That(ClothBaker.LayoutFor(ClothTexelLayoutKind.GeometryImage), Is.InstanceOf<ClothGeometryImageLayout>());
            Assert.Throws<ArgumentOutOfRangeException>(() => ClothBaker.LayoutFor((ClothTexelLayoutKind)99));
        }

        [Test]
        public void TheGeometryImageLayoutPlacesVerticesByTheirUvs()
        {
            var spec = Spec();
            spec.TexelLayout = ClothTexelLayoutKind.GeometryImage;
            var placement = new ClothGeometryImageLayout().Place(_rig.Mesh);

            using var result = ClothBaker.Bake(_deformer, spec);
            var clip = result.Clip;

            Assert.That(clip.TextureWidth, Is.EqualTo(placement.Width));
            Assert.That(clip.TextureHeight, Is.EqualTo(placement.Height));
            Assert.That(clip.Texels, Is.EqualTo(placement.Texels));
            Assert.DoesNotThrow(clip.Validate);
            Assert.That(_deformer.IsSimulating, Is.False);
        }

        [Test]
        public void TheGeometryImageLayoutMatchesTheDeformedMeshWithinHalfPrecision()
        {
            var spec = Spec();
            spec.TexelLayout = ClothTexelLayoutKind.GeometryImage;
            var expected = new List<Vector3[]>();
            using var result = ClothBaker.Bake(_deformer, spec, (frame, mesh) => expected.Add(mesh.vertices));
            var clip = result.Clip;
            var size = clip.BoundsMax - clip.BoundsMin;

            for (var frame = 0; frame < clip.FrameCount; frame++)
            {
                var decoded = Decode(result, frame);
                for (var v = 0; v < decoded.Length; v++)
                {
                    var difference = decoded[v] - expected[frame][v];
                    Assert.That(Mathf.Abs(difference.x), Is.LessThanOrEqualTo((size.x * HalfTolerance) + 1e-6f), $"frame {frame} vertex {v} x");
                    Assert.That(Mathf.Abs(difference.y), Is.LessThanOrEqualTo((size.y * HalfTolerance) + 1e-6f), $"frame {frame} vertex {v} y");
                    Assert.That(Mathf.Abs(difference.z), Is.LessThanOrEqualTo((size.z * HalfTolerance) + 1e-6f), $"frame {frame} vertex {v} z");
                }
            }
        }

        [Test]
        public void EveryEmptyTexelIsFilledWithItsSourceTexelOnEveryFrame()
        {
            // 平らな布の UV はテクセルの格子にちょうど収まり空きが出ないので、縫い目でまとめた頂点の数が格子に合わないスカートで焼く。
            var mesh = ClothTestMeshes.CreateSkirt();
            using var rig = ClothTestMeshes.CreateRig(mesh);
            var stride = ClothTestMeshes.DefaultSkirtSegments + 1;
            var pins = new float[mesh.vertexCount];
            for (var vertex = 0; vertex < pins.Length; vertex++)
            {
                pins[vertex] = vertex < stride ? ClothPart.FixedWeight : ClothPart.FreeWeight;
            }

            var part = new ClothPart(PartId);
            part.SetPinWeights(pins);
            var setting = Track(ScriptableObject.CreateInstance<ClothSetting>());
            setting.Mesh = mesh;
            setting.SetParts(new[] { part });
            ClothCooker.Cook(setting);
            var deformer = rig.Root.AddComponent<ClothDeformer>();
            deformer.Setting = setting;
            var spec = Spec();
            spec.TexelLayout = ClothTexelLayoutKind.GeometryImage;
            var placement = new ClothGeometryImageLayout().Place(mesh);

            ClothBakeResult result = null;
            try
            {
                result = ClothBaker.Bake(deformer, spec);
            }
            finally
            {
                deformer.Deactivate();
            }

            using var owned = result;
            var clip = result.Clip;
            var pixels = result.Positions.GetPixelData<ushort>(0);

            Assert.That(placement.Fills, Is.Not.Empty);
            Assert.That(clip.Texels, Is.EqualTo(placement.Texels));
            for (var frame = 0; frame < clip.FrameCount; frame++)
            {
                foreach (var fill in placement.Fills)
                {
                    var to = ClothBaker.PixelIndex(clip.TextureWidth, clip.TextureHeight, frame, fill.Target.x, fill.Target.y) * ClothBaker.ChannelsPerTexel;
                    var from = ClothBaker.PixelIndex(clip.TextureWidth, clip.TextureHeight, frame, fill.Source.x, fill.Source.y) * ClothBaker.ChannelsPerTexel;
                    for (var channel = 0; channel < ClothBaker.ChannelsPerTexel; channel++)
                    {
                        Assert.That(pixels[to + channel], Is.EqualTo(pixels[from + channel]), $"frame {frame} fill {fill} channel {channel}");
                    }

                    Assert.That(Mathf.HalfToFloat(pixels[to + 3]), Is.EqualTo(ClothBaker.FilledAlpha));
                }
            }
        }

        [Test]
        public void TheClipPointsAtItsPositionTexture()
        {
            using var result = ClothBaker.Bake(_deformer, Spec());

            Assert.That(result.Clip.PositionTexture, Is.SameAs(result.Positions));
            Assert.DoesNotThrow(result.Clip.Validate);
        }

        [Test]
        public void AWarmUpSkipsItsFramesAndStartsWhereTheLongerBakeWas()
        {
            const float warmUp = 0.5f;
            var calls = 0;
            using var full = ClothBaker.Bake(_deformer, Spec());
            var spec = new ClothBakeSpec { FrameRate = FrameRate, Duration = Duration - warmUp, WarmUpSeconds = warmUp };
            using var warmed = ClothBaker.Bake(_deformer, spec, (frame, _) =>
            {
                Assert.That(frame, Is.EqualTo(calls));
                calls++;
            });

            Assert.That(warmed.Clip.FrameCount, Is.EqualTo(spec.FrameCount));
            Assert.That(calls, Is.EqualTo(spec.FrameCount));
            var skipped = spec.WarmUpFrameCount;
            Assert.That(skipped, Is.EqualTo(15));
            for (var frame = 0; frame < warmed.Clip.FrameCount; frame++)
            {
                var expected = Decode(full, frame + skipped);
                var actual = Decode(warmed, frame);
                for (var v = 0; v < actual.Length; v++)
                {
                    // 2 つの clip は焼いた範囲が違うので、正規化の丸めの分だけずれる。
                    Assert.That(Vector3.Distance(actual[v], expected[v]), Is.LessThan(0.002f), $"frame {frame} vertex {v}");
                }
            }
        }

        [Test]
        public void ADeformerThatCannotStartIsAnError()
        {
            _deformer.Setting = null;

            Assert.Throws<InvalidOperationException>(() => ClothBaker.Bake(_deformer, Spec()));
            Assert.That(_deformer.SolverKind, Is.EqualTo(ClothDeformer.DefaultSolverKind));
        }

        [Test]
        public void MissingArgumentsAreErrors()
        {
            Assert.Throws<ArgumentNullException>(() => ClothBaker.Bake(null, Spec()));
            Assert.Throws<ArgumentNullException>(() => ClothBaker.Bake(_deformer, null));
            Assert.Throws<ArgumentNullException>(() => ClothBaker.Save(null, "Assets/Baked.asset"));
        }

        [Test]
        public void ATooTallStackOfFramesIsRefusedBeforeSimulating()
        {
            var spec = new ClothBakeSpec { FrameRate = 1000f, Duration = 1000f };

            Assert.Throws<ArgumentException>(() => ClothBaker.Bake(_deformer, spec));
            Assert.That(_deformer.IsSimulating, Is.False);
        }

        [Test]
        public void SavingNeedsASavedSourceMesh()
        {
            using var result = ClothBaker.Bake(_deformer, Spec());

            Assert.Throws<ArgumentException>(() => ClothBaker.Save(result, "Assets/ClothBakerTests_never_written.asset"));
        }

        [Test]
        public void TheDefaultPathSitsInAssetsAndNamesTheMesh()
        {
            Assert.That(ClothBaker.DefaultPathFor(_deformer), Is.EqualTo("Assets/" + _rig.Mesh.name + "_" + ClothBaker.BakedFileSuffix + ".asset"));
        }

        [Test]
        public void PixelIndexStacksFramesUpward()
        {
            Assert.That(ClothBaker.PixelIndex(3, 2, 0, 0, 0), Is.EqualTo(0));
            Assert.That(ClothBaker.PixelIndex(3, 2, 0, 2, 1), Is.EqualTo(5));
            Assert.That(ClothBaker.PixelIndex(3, 2, 1, 0, 0), Is.EqualTo(6));
            Assert.That(ClothBaker.PixelIndex(3, 2, 2, 1, 1), Is.EqualTo(16));
        }

        private ClothBakeResult StillFrames()
        {
            var animation = _rig.Root.GetComponentInParent<Animation>();
            animation.enabled = false;
            try
            {
                return ClothBaker.Bake(_deformer, Spec());
            }
            finally
            {
                animation.enabled = true;
            }
        }

        private static ClothBakeSpec Spec()
        {
            return new ClothBakeSpec { FrameRate = FrameRate, Duration = Duration };
        }

        private static Vector3[] Decode(ClothBakeResult result, int frame)
        {
            var clip = result.Clip;
            var pixels = result.Positions.GetPixelData<ushort>(0);
            var positions = new Vector3[clip.VertexCount];
            for (var v = 0; v < positions.Length; v++)
            {
                var texel = clip.Texels[v];
                var at = ClothBaker.PixelIndex(clip.TextureWidth, clip.TextureHeight, frame, texel.x, texel.y) * ClothBaker.ChannelsPerTexel;
                positions[v] = clip.Denormalize(new Vector3(
                    Mathf.HalfToFloat(pixels[at]),
                    Mathf.HalfToFloat(pixels[at + 1]),
                    Mathf.HalfToFloat(pixels[at + 2])));
            }

            return positions;
        }

        private static float AverageFreeHeight(Vector3[] positions, Matrix4x4 toWorld)
        {
            var sum = 0f;
            var count = 0;
            for (var v = Columns + 1; v < positions.Length; v++)
            {
                sum += toWorld.MultiplyPoint3x4(positions[v]).y;
                count++;
            }

            return sum / count;
        }

        private T Track<T>(T created)
            where T : Object
        {
            _created.Add(created);
            return created;
        }
    }
}
