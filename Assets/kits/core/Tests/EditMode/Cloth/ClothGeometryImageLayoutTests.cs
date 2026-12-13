using System;
using System.Collections.Generic;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace GameKit.Cloth.Tests
{
    public sealed class ClothGeometryImageLayoutTests
    {
        // 16×16 個の頂点が並ぶ平らな布。升の数は頂点の数より 1 少ない。
        private const int PlaneVerticesPerSide = 16;
        private const int PlaneCells = PlaneVerticesPerSide - 1;

        private readonly List<Mesh> _meshes = new List<Mesh>();

        [TearDown]
        public void TearDown()
        {
            foreach (var mesh in _meshes)
            {
                if (mesh != null)
                {
                    UnityEngine.Object.DestroyImmediate(mesh);
                }
            }

            _meshes.Clear();
        }

        [Test]
        public void ItIsTheGeometryImageLayout()
        {
            Assert.That(new ClothGeometryImageLayout().Kind, Is.EqualTo(ClothTexelLayoutKind.GeometryImage));
        }

        [Test]
        public void TheDefaultsComeFromTheConstants()
        {
            var layout = new ClothGeometryImageLayout();

            Assert.That(layout.UvChannel, Is.EqualTo(ClothGeometryImageLayout.DefaultUvChannel));
            Assert.That(ClothGeometryImageLayout.DefaultUvChannel, Is.EqualTo(0));
            Assert.That(layout.MaxTextureSize, Is.EqualTo(ClothGeometryImageLayout.DefaultMaxTextureSize));
            Assert.That(layout.SeamDistance, Is.EqualTo(ClothGeometryImageLayout.DefaultSeamDistance));
            Assert.That(layout.MaxShiftTexels, Is.EqualTo(ClothGeometryImageLayout.DefaultMaxShiftTexels));
            Assert.That(layout.MaxTexelsPerVertex, Is.EqualTo(ClothGeometryImageLayout.DefaultMaxTexelsPerVertex));
        }

        [Test]
        public void AFlatGridPlaneKeepsItsGrid()
        {
            var plane = Track(ClothTestMeshes.CreatePlane(PlaneCells, PlaneCells));

            var placement = new ClothGeometryImageLayout().Place(plane);

            Assert.That(placement.Width, Is.EqualTo(PlaneVerticesPerSide));
            Assert.That(placement.Height, Is.EqualTo(PlaneVerticesPerSide));
            Assert.That(placement.VertexCount, Is.EqualTo(PlaneVerticesPerSide * PlaneVerticesPerSide));
            for (var row = 0; row <= PlaneCells; row++)
            {
                for (var column = 0; column <= PlaneCells; column++)
                {
                    // CreatePlane は上の行ほど v が大きいので、テクセルの行は下から数える。
                    var texel = placement.Texels[ClothTestMeshes.VertexIndex(row, column, PlaneCells)];
                    Assert.That(texel, Is.EqualTo(new int2(column, PlaneCells - row)), $"row {row} column {column}");
                }
            }

            Assert.That(placement.Fills, Is.Empty);
        }

        [Test]
        public void TheChosenUvChannelDecidesThePlacement()
        {
            var plane = Track(ClothTestMeshes.CreatePlane(PlaneCells, PlaneCells));
            var uvs = new List<Vector2>();
            plane.GetUVs(0, uvs);
            var swapped = new List<Vector2>(uvs.Count);
            foreach (var uv in uvs)
            {
                swapped.Add(new Vector2(uv.y, uv.x));
            }

            plane.SetUVs(1, swapped);

            var placement = new ClothGeometryImageLayout(uvChannel: 1).Place(plane);

            var texel = placement.Texels[ClothTestMeshes.VertexIndex(2, 5, PlaneCells)];
            Assert.That(texel, Is.EqualTo(new int2(PlaneCells - 2, 5)));
        }

        [Test]
        public void BothSidesOfATubeSeamShareATexel()
        {
            var segments = ClothTestMeshes.DefaultSkirtSegments;
            var tube = Track(ClothTestMeshes.CreateSkirt());

            var placement = new ClothGeometryImageLayout().Place(tube);

            for (var ring = 0; ring <= ClothTestMeshes.DefaultSkirtRings; ring++)
            {
                var start = placement.Texels[ClothTestMeshes.VertexIndex(ring, 0, segments)];
                var end = placement.Texels[ClothTestMeshes.VertexIndex(ring, segments, segments)];
                Assert.That(end, Is.EqualTo(start), $"ring {ring}");
            }
        }

        [Test]
        public void EveryTexelFitsAndOnlySeamVerticesShareOne()
        {
            var tube = Track(ClothTestMeshes.CreateSkirt());
            var positions = tube.vertices;

            var placement = new ClothGeometryImageLayout().Place(tube);

            var owners = new Dictionary<int2, int>();
            for (var vertex = 0; vertex < placement.VertexCount; vertex++)
            {
                var texel = placement.Texels[vertex];
                Assert.That(texel.x, Is.InRange(0, placement.Width - 1));
                Assert.That(texel.y, Is.InRange(0, placement.Height - 1));
                if (owners.TryGetValue(texel, out var owner))
                {
                    var gap = Vector3.Distance(positions[owner], positions[vertex]);
                    Assert.That(gap, Is.LessThanOrEqualTo(ClothGeometryImageLayout.DefaultSeamDistance), $"vertices {owner} and {vertex} share {texel}");
                }
                else
                {
                    owners.Add(texel, vertex);
                }
            }

            var seamPairs = ClothTestMeshes.DefaultSkirtRings + 1;
            Assert.That(owners.Count, Is.EqualTo(placement.VertexCount - seamPairs));
        }

        [Test]
        public void EveryEmptyTexelIsFilledFromAUsedTexel()
        {
            var tube = Track(ClothTestMeshes.CreateSkirt());

            var placement = new ClothGeometryImageLayout().Place(tube);

            var used = new HashSet<int2>(placement.Texels);
            var filled = new HashSet<int2>();
            foreach (var fill in placement.Fills)
            {
                Assert.That(used.Contains(fill.Source), Is.True, $"{fill} copies an empty texel");
                Assert.That(used.Contains(fill.Target), Is.False, $"{fill} overwrites a vertex");
                Assert.That(filled.Add(fill.Target), Is.True, $"{fill.Target} is filled twice");
            }

            Assert.That(used.Count + filled.Count, Is.EqualTo(placement.Width * placement.Height));
        }

        [Test]
        public void AnEmptyTexelIsFilledFromTheNearestUsedTexel()
        {
            var tube = Track(ClothTestMeshes.CreateSkirt());

            var placement = new ClothGeometryImageLayout().Place(tube);

            var used = new HashSet<int2>(placement.Texels);
            foreach (var fill in placement.Fills)
            {
                var reach = Chebyshev(fill.Target, fill.Source);
                foreach (var texel in used)
                {
                    Assert.That(Chebyshev(fill.Target, texel), Is.GreaterThanOrEqualTo(reach), $"{fill} skips the nearer {texel}");
                }
            }
        }

        [Test]
        public void AVertexLandingOnATakenTexelMovesToTheNearestFreeOne()
        {
            var positions = new[] { Vector3.zero, Vector3.right, Vector3.up, Vector3.forward };
            var uvs = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.zero };
            var triangles = new[] { 0, 1, 2 };

            var placement = new ClothGeometryImageLayout().Place(positions, uvs, triangles);

            Assert.That(placement.Width, Is.EqualTo(3));
            Assert.That(placement.Height, Is.EqualTo(3));
            Assert.That(placement.Texels[0], Is.EqualTo(new int2(0, 0)));
            Assert.That(placement.Texels[1], Is.EqualTo(new int2(2, 0)));
            Assert.That(placement.Texels[2], Is.EqualTo(new int2(0, 2)));
            Assert.That(placement.Texels[3], Is.EqualTo(new int2(1, 0)));
        }

        [Test]
        public void VerticesThatCannotBeKeptCloseGrowTheGrid()
        {
            var segments = ClothTestMeshes.DefaultSkirtSegments;
            var tube = Track(ClothTestMeshes.CreateSkirt());

            var loose = new ClothGeometryImageLayout().Place(tube);
            var strict = new ClothGeometryImageLayout(maxShiftTexels: 0).Place(tube);

            Assert.That(strict.Width * strict.Height, Is.GreaterThan(loose.Width * loose.Height));
            for (var ring = 0; ring <= ClothTestMeshes.DefaultSkirtRings; ring++)
            {
                for (var column = 1; column < segments; column++)
                {
                    var left = strict.Texels[ClothTestMeshes.VertexIndex(ring, column - 1, segments)];
                    var right = strict.Texels[ClothTestMeshes.VertexIndex(ring, column, segments)];
                    Assert.That(right.x, Is.GreaterThan(left.x), $"ring {ring} column {column}");
                    Assert.That(right.y, Is.EqualTo(left.y), $"ring {ring} column {column}");
                }
            }
        }

        [Test]
        public void TheWholeTextureStaysWithinTheLimit()
        {
            var plane = Track(ClothTestMeshes.CreatePlane(PlaneCells, PlaneCells));

            var placement = new ClothGeometryImageLayout(maxTextureSize: PlaneVerticesPerSide).Place(plane);

            Assert.That(placement.Width, Is.LessThanOrEqualTo(PlaneVerticesPerSide));
            Assert.That(placement.Height, Is.LessThanOrEqualTo(PlaneVerticesPerSide));
        }

        [Test]
        public void MoreVerticesThanTheLimitHoldsAreRejected()
        {
            var plane = Track(ClothTestMeshes.CreatePlane(PlaneCells, PlaneCells));

            Assert.Throws<ArgumentException>(() => new ClothGeometryImageLayout(maxTextureSize: PlaneVerticesPerSide - 1).Place(plane));
        }

        [Test]
        public void ThroughTheInterfaceItPlacesTheSameWay()
        {
            var plane = Track(ClothTestMeshes.CreatePlane(PlaneCells, PlaneCells));
            IClothTexelLayout layout = new ClothGeometryImageLayout();

            Assert.That(layout.Place(plane).Texels, Is.EqualTo(new ClothGeometryImageLayout().Place(plane).Texels));
        }

        [Test]
        public void AMeshWithoutUvsIsRejected()
        {
            var mesh = Track(new Mesh
            {
                vertices = new[] { Vector3.zero, Vector3.right, Vector3.up },
                triangles = new[] { 0, 1, 2 },
            });

            Assert.Throws<ArgumentException>(() => new ClothGeometryImageLayout().Place(mesh));
        }

        [Test]
        public void AMeshWithoutUvsInTheChosenChannelIsRejected()
        {
            var plane = Track(ClothTestMeshes.CreatePlane(PlaneCells, PlaneCells));

            Assert.Throws<ArgumentException>(() => new ClothGeometryImageLayout(uvChannel: 2).Place(plane));
        }

        [Test]
        public void UvsWithNoAreaAreRejected()
        {
            var mesh = Track(new Mesh
            {
                vertices = new[] { Vector3.zero, Vector3.right, Vector3.up },
                uv = new[] { new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f) },
                triangles = new[] { 0, 1, 2 },
            });
            var line = new[] { Vector2.zero, new Vector2(0.5f, 0f), Vector2.right };

            Assert.Throws<ArgumentException>(() => new ClothGeometryImageLayout().Place(mesh));
            Assert.Throws<ArgumentException>(() => new ClothGeometryImageLayout().Place(mesh.vertices, line, new[] { 0, 1, 2 }));
        }

        [Test]
        public void UvsWithoutTrianglesAreRejected()
        {
            var positions = new[] { Vector3.zero, Vector3.right, Vector3.up };
            var uvs = new[] { Vector2.zero, Vector2.right, Vector2.up };

            Assert.Throws<ArgumentException>(() => new ClothGeometryImageLayout().Place(positions, uvs, Array.Empty<int>()));
        }

        [Test]
        public void BrokenInputIsRejected()
        {
            var layout = new ClothGeometryImageLayout();
            var positions = new[] { Vector3.zero, Vector3.right, Vector3.up };
            var uvs = new[] { Vector2.zero, Vector2.right, Vector2.up };
            var triangles = new[] { 0, 1, 2 };

            Assert.Throws<ArgumentNullException>(() => layout.Place(null));
            Assert.Throws<ArgumentNullException>(() => layout.Place(null, uvs, triangles));
            Assert.Throws<ArgumentNullException>(() => layout.Place(positions, null, triangles));
            Assert.Throws<ArgumentNullException>(() => layout.Place(positions, uvs, null));
            Assert.Throws<ArgumentException>(() => layout.Place(Array.Empty<Vector3>(), Array.Empty<Vector2>(), Array.Empty<int>()));
            Assert.Throws<ArgumentException>(() => layout.Place(positions, new[] { Vector2.zero }, triangles));
            Assert.Throws<ArgumentException>(() => layout.Place(positions, uvs, new[] { 0, 1 }));
            Assert.Throws<ArgumentException>(() => layout.Place(positions, uvs, new[] { 0, 1, 3 }));
            Assert.Throws<ArgumentException>(() => layout.Place(positions, new[] { Vector2.zero, Vector2.right, new Vector2(float.NaN, 1f) }, triangles));
            Assert.Throws<ArgumentException>(() => layout.Place(new[] { Vector3.zero, Vector3.right, Vector3.positiveInfinity }, uvs, triangles));
        }

        [Test]
        public void OutOfRangeSettingsAreRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ClothGeometryImageLayout(uvChannel: -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ClothGeometryImageLayout(uvChannel: ClothGeometryImageLayout.MaxUvChannel + 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ClothGeometryImageLayout(maxTextureSize: 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ClothGeometryImageLayout(maxTextureSize: ClothLinearTexelLayout.MaxTextureSize + 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ClothGeometryImageLayout(seamDistance: -1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ClothGeometryImageLayout(seamDistance: float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ClothGeometryImageLayout(seamDistance: float.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ClothGeometryImageLayout(maxShiftTexels: -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ClothGeometryImageLayout(maxTexelsPerVertex: 0.5f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ClothGeometryImageLayout(maxTexelsPerVertex: float.NaN));
        }

        [Test]
        public void APlacementWithoutFillsHasNone()
        {
            Assert.That(new ClothTexelPlacement(2, 2, new[] { new int2(0, 0) }).Fills, Is.Empty);
        }

        [Test]
        public void APlacementKeepsACopyOfItsFills()
        {
            var fills = new[] { new ClothTexelFill(new int2(1, 0), new int2(0, 0)) };
            var placement = new ClothTexelPlacement(2, 1, new[] { new int2(0, 0) }, fills);

            fills[0] = new ClothTexelFill(new int2(1, 0), new int2(1, 0));

            Assert.That(placement.Fills, Is.EqualTo(new[] { new ClothTexelFill(new int2(1, 0), new int2(0, 0)) }));
        }

        [Test]
        public void APlacementRejectsFillsThatBreakTheTexture()
        {
            var texels = new[] { new int2(0, 0) };

            Assert.Throws<ArgumentException>(() => new ClothTexelPlacement(2, 2, texels, new[] { new ClothTexelFill(new int2(2, 0), new int2(0, 0)) }));
            Assert.Throws<ArgumentException>(() => new ClothTexelPlacement(2, 2, texels, new[] { new ClothTexelFill(new int2(1, 0), new int2(0, -1)) }));
            Assert.Throws<ArgumentException>(() => new ClothTexelPlacement(2, 2, texels, new[] { new ClothTexelFill(new int2(0, 0), new int2(0, 0)) }));
            Assert.Throws<ArgumentException>(() => new ClothTexelPlacement(2, 2, texels, new[] { new ClothTexelFill(new int2(1, 0), new int2(1, 1)) }));
            Assert.Throws<ArgumentException>(() => new ClothTexelPlacement(2, 2, texels, new[]
            {
                new ClothTexelFill(new int2(1, 0), new int2(0, 0)),
                new ClothTexelFill(new int2(1, 0), new int2(0, 0)),
            }));
        }

        private Mesh Track(Mesh mesh)
        {
            _meshes.Add(mesh);
            return mesh;
        }

        private static int Chebyshev(int2 a, int2 b)
        {
            var d = math.abs(a - b);
            return math.max(d.x, d.y);
        }
    }
}
