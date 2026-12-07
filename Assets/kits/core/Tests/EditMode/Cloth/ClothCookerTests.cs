using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace GameKit.Cloth.Tests
{
    public sealed class ClothCookerTests
    {
        private const float _tolerance = 1e-5f;
        private const int _columns = ClothTestMeshes.DefaultPlaneColumns;
        private const int _rows = ClothTestMeshes.DefaultPlaneRows;

        private readonly List<UnityEngine.Object> _created = new List<UnityEngine.Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var created in _created)
            {
                UnityEngine.Object.DestroyImmediate(created);
            }

            _created.Clear();
        }

        [Test]
        public void ThePlaneCooksIntoOneParticlePerVertexWithItsEdgesAndInnerEdges()
        {
            var setting = Setting(ClothTestMeshes.CreatePlane(), new ClothPart("plane"));

            ClothCooker.Cook(setting);

            var cooked = setting.FindCooked("plane");
            Assert.That(cooked.SourceVertexCount, Is.EqualTo(81));
            Assert.That(cooked.ParticleCount, Is.EqualTo(81));
            Assert.That(cooked.StretchConstraints.Count, Is.EqualTo(208));
            Assert.That(cooked.BendConstraints.Count, Is.EqualTo(176));
            Assert.That(cooked.BoundVertices.Count, Is.EqualTo(81));
            Assert.That(cooked.TriangleCount, Is.EqualTo(_columns * _rows * 2));
            Assert.That(cooked.IsCookedFor(setting.Mesh.vertexCount), Is.True);
        }

        [Test]
        public void TheCookedTrianglesCoverThePlaneAreaForSelfCollision()
        {
            var setting = Setting(ClothTestMeshes.CreatePlane(), new ClothPart("plane"));

            ClothCooker.Cook(setting);

            var cooked = setting.FindCooked("plane");
            var area = 0f;
            for (var t = 0; t < cooked.ParticleTriangles.Count; t += 3)
            {
                var a = cooked.ParticlePositions[cooked.ParticleTriangles[t]];
                var b = cooked.ParticlePositions[cooked.ParticleTriangles[t + 1]];
                var c = cooked.ParticlePositions[cooked.ParticleTriangles[t + 2]];
                area += Vector3.Cross(b - a, c - a).magnitude * 0.5f;
            }

            Assert.That(area, Is.EqualTo(ClothTestMeshes.DefaultPlaneWidth * ClothTestMeshes.DefaultPlaneHeight).Within(_tolerance));
        }

        [Test]
        public void EveryPlaneVertexIsRebuiltWhereItWasFromTheParticles()
        {
            var setting = Setting(ClothTestMeshes.CreatePlane(), new ClothPart("plane"));

            ClothCooker.Cook(setting);

            AssertBindingsRebuildTheMesh(setting.FindCooked("plane"), setting.Mesh.vertices, _tolerance);
        }

        [Test]
        public void ParticlesTakeTheSkinAndPinWeightsOfTheirVertices()
        {
            var part = new ClothPart("plane");
            part.SetPinWeights(RowWeights(row => row / (float)_rows));
            var setting = Setting(ClothTestMeshes.CreatePlane(), part);

            ClothCooker.Cook(setting);

            var cooked = setting.FindCooked("plane");
            var weights = setting.Mesh.boneWeights;
            for (var vertex = 0; vertex < 81; vertex++)
            {
                Assert.That(cooked.ParticlePinWeights[vertex], Is.EqualTo((vertex / (_columns + 1)) / (float)_rows).Within(_tolerance));
                Assert.That(cooked.ParticleSkinWeights[vertex], Is.EqualTo(weights[vertex]));
            }
        }

        [Test]
        public void PinnedRowsLoseTheConstraintsBetweenThemselves()
        {
            var part = new ClothPart("plane");
            part.SetPinWeights(RowWeights(row => row <= 1 ? ClothPart.FixedWeight : ClothPart.FreeWeight));
            var setting = Setting(ClothTestMeshes.CreatePlane(), part);

            ClothCooker.Cook(setting);

            var cooked = setting.FindCooked("plane");
            Assert.That(cooked.ParticleCount, Is.EqualTo(81));
            Assert.That(cooked.StretchConstraints.Count, Is.EqualTo(175));
            Assert.That(cooked.BendConstraints.Count, Is.EqualTo(161));
            AssertNoConstraintBetweenFixedParticles(cooked);
        }

        [Test]
        public void VerticesOutsideTheSimulatedRangeAreFixedAndTrianglesWithOnlyThoseAreLeftOut()
        {
            var part = new ClothPart("plane");
            part.SetSimulationWeights(RowWeights(row => row <= 1 ? 0f : 1f));
            var setting = Setting(ClothTestMeshes.CreatePlane(), part);

            ClothCooker.Cook(setting);

            var cooked = setting.FindCooked("plane");
            Assert.That(cooked.ParticleCount, Is.EqualTo(72));
            Assert.That(cooked.StretchConstraints.Count, Is.EqualTo(175));
            Assert.That(cooked.BendConstraints.Count, Is.EqualTo(153));
            Assert.That(cooked.BoundVertices[0], Is.EqualTo(ClothTestMeshes.VertexIndex(1, 0, _columns)));
            Assert.That(cooked.BoundVertices.Count, Is.EqualTo(72));
            for (var particle = 0; particle <= _columns; particle++)
            {
                Assert.That(cooked.ParticlePinWeights[particle], Is.EqualTo(ClothPart.FixedWeight));
            }

            Assert.That(cooked.ParticlePinWeights[_columns + 1], Is.EqualTo(ClothPart.FreeWeight));
            AssertNoConstraintBetweenFixedParticles(cooked);
            AssertBindingsRebuildTheMesh(cooked, setting.Mesh.vertices, _tolerance);
        }

        [Test]
        public void TheSkirtSeamIsWeldedButEveryVertexIsStillBound()
        {
            var setting = Setting(ClothTestMeshes.CreateSkirt(), new ClothPart("skirt"));

            ClothCooker.Cook(setting);

            var cooked = setting.FindCooked("skirt");
            Assert.That(cooked.ParticleCount, Is.EqualTo(16 * 7));
            Assert.That(cooked.StretchConstraints.Count, Is.EqualTo(16 * 7 + 16 * 6 + 16 * 6));
            Assert.That(cooked.BendConstraints.Count, Is.EqualTo(272));
            Assert.That(cooked.BoundVertices.Count, Is.EqualTo(17 * 7));
            Assert.That(cooked.VertexBindings[16].ParticleA, Is.EqualTo(cooked.VertexBindings[0].ParticleA));
            AssertBindingsRebuildTheMesh(cooked, setting.Mesh.vertices, ClothPart.DefaultWeldDistance);
        }

        [Test]
        public void TheWeldDistanceIsReadFromThePart()
        {
            var part = new ClothPart("skirt") { WeldDistance = 0f };
            var setting = Setting(ClothTestMeshes.CreateSkirt(), part);

            ClothCooker.Cook(setting);

            Assert.That(setting.FindCooked("skirt").ParticleCount, Is.EqualTo(17 * 7));
        }

        [Test]
        public void CookingTheSameInputTwiceGivesTheSameOutput()
        {
            var part = new ClothPart("skirt");
            part.SetPinWeights(SkirtRowWeights(ring => ring == 0 ? 0f : 1f));
            var setting = Setting(ClothTestMeshes.CreateSkirt(), part);

            ClothCooker.Cook(setting);
            var first = setting.FindCooked("skirt");
            ClothCooker.Cook(setting);
            var second = setting.FindCooked("skirt");

            Assert.That(second, Is.Not.SameAs(first));
            Assert.That(second.ParticlePositions, Is.EqualTo(first.ParticlePositions));
            Assert.That(second.ParticlePinWeights, Is.EqualTo(first.ParticlePinWeights));
            Assert.That(second.ParticleSkinWeights, Is.EqualTo(first.ParticleSkinWeights));
            Assert.That(second.StretchConstraints, Is.EqualTo(first.StretchConstraints));
            Assert.That(second.BendConstraints, Is.EqualTo(first.BendConstraints));
            Assert.That(second.BoundVertices, Is.EqualTo(first.BoundVertices));
            Assert.That(second.VertexBindings, Is.EqualTo(first.VertexBindings));
        }

        [Test]
        public void EveryPartIsCookedAndPartsThatWereRemovedLoseTheirOutput()
        {
            var setting = Setting(ClothTestMeshes.CreatePlane(), new ClothPart("front"), new ClothPart("back"));
            ClothCooker.Cook(setting);
            Assert.That(setting.Cooked.Count, Is.EqualTo(2));

            setting.SetParts(new[] { new ClothPart("front") });
            ClothCooker.Cook(setting);

            Assert.That(setting.Cooked.Count, Is.EqualTo(1));
            Assert.That(setting.FindCooked("back"), Is.Null);
        }

        [Test]
        public void AFailedCookKeepsTheEarlierOutput()
        {
            var setting = Setting(ClothTestMeshes.CreatePlane(), new ClothPart("front"));
            ClothCooker.Cook(setting);
            var earlier = setting.FindCooked("front");

            var empty = new ClothPart("back");
            empty.SetSimulationWeights(new float[81]);
            setting.SetParts(new[] { new ClothPart("front"), empty });

            Assert.Throws<InvalidOperationException>(() => ClothCooker.Cook(setting));
            Assert.That(setting.FindCooked("front"), Is.SameAs(earlier));
        }

        [Test]
        public void AMeshWithoutBoneWeightsIsRefused()
        {
            var mesh = Track(new Mesh
            {
                vertices = new[] { Vector3.zero, Vector3.right, Vector3.down },
                triangles = new[] { 0, 1, 2 },
            });

            Assert.Throws<InvalidOperationException>(() => ClothCooker.CookPart(mesh, new ClothPart("plane"), ClothNoReducer.Instance));
        }

        [Test]
        public void APartPaintedForAnotherMeshIsRefused()
        {
            var mesh = Track(ClothTestMeshes.CreatePlane(1, 1));
            var part = new ClothPart("plane");
            part.SetPinWeights(new float[9]);

            Assert.Throws<InvalidOperationException>(() => ClothCooker.CookPart(mesh, part, ClothNoReducer.Instance));
        }

        [Test]
        public void AReducerThatDropsAParticleBindsItsVertexToTheSurface()
        {
            var mesh = Track(ClothTestMeshes.CreatePlane(2, 2));
            var part = new ClothPart("plane");
            part.SetPinWeights(new[] { 0f, 0f, 0f, 0.5f, 0.5f, 0.5f, 1f, 1f, 1f });

            var cooked = ClothCooker.CookPart(mesh, part, new CornerReducer());

            Assert.That(cooked.ParticleCount, Is.EqualTo(5));
            Assert.That(cooked.ParticlePinWeights, Is.EqualTo(new[] { 0f, 0f, 1f, 1f, 0.5f }));
            Assert.That(cooked.ParticleSkinWeights[4], Is.EqualTo(mesh.boneWeights[4]));
            Assert.That(cooked.StretchConstraints.Count, Is.EqualTo(7));
            Assert.That(cooked.BendConstraints.Count, Is.EqualTo(4));
            Assert.That(cooked.BoundVertices.Count, Is.EqualTo(9));
            Assert.That(cooked.VertexBindings[0], Is.EqualTo(ClothVertexBinder.BindToParticle(0)));
            Assert.That(cooked.VertexBindings[1].ParticleA, Is.Not.EqualTo(cooked.VertexBindings[1].ParticleB));
            AssertBindingsRebuildTheMesh(cooked, mesh.vertices, _tolerance);
        }

        [Test]
        public void ANewParticleOnThePinBorderTakesItsPinFromTheSurfaceAroundIt()
        {
            var mesh = Track(ClothTestMeshes.CreatePlane(1, 1));
            var part = new ClothPart("plane");
            part.SetPinWeights(new[] { 0f, 0f, 1f, 1f });

            var cooked = ClothCooker.CookPart(mesh, part, new LeftEdgeSplitReducer());

            Assert.That(cooked.ParticleCount, Is.EqualTo(5));
            Assert.That(cooked.ParticlePinWeights[4], Is.EqualTo(0.5f).Within(_tolerance));
            Assert.That(cooked.ParticlePinWeights[0], Is.EqualTo(0f));
            Assert.That(cooked.ParticlePinWeights[2], Is.EqualTo(1f));
        }

        [Test]
        public void AReducerThatKeepsAParticleTwiceIsRefused()
        {
            var mesh = Track(ClothTestMeshes.CreatePlane(1, 1));

            Assert.Throws<InvalidOperationException>(() => ClothCooker.CookPart(mesh, new ClothPart("plane"), new DuplicatingReducer()));
        }

        [Test]
        public void AVertexOffTheSurfaceKeepsItsHeightAboveTheTriangle()
        {
            var mesh = new ClothParticleMesh(
                new[] { Vector3.zero, Vector3.right, Vector3.up },
                new[] { 0, 1, 2 },
                new[] { 0, 1, 2 });
            var vertex = new Vector3(0.25f, 0.25f, 0.1f);

            var binding = ClothVertexBinder.BindToSurface(vertex, mesh);

            Assert.That(binding.NormalOffset, Is.EqualTo(0.1f).Within(_tolerance));
            Assert.That(binding.Barycentric.x, Is.EqualTo(0.5f).Within(_tolerance));
            Assert.That(Vector3.Distance(ClothVertexBinder.Reconstruct(binding, mesh.Positions), vertex), Is.LessThan(_tolerance));
        }

        private ClothSetting Setting(Mesh mesh, params ClothPart[] parts)
        {
            Track(mesh);
            var setting = Track(ScriptableObject.CreateInstance<ClothSetting>());
            setting.Mesh = mesh;
            setting.SetParts(parts);
            return setting;
        }

        private T Track<T>(T created) where T : UnityEngine.Object
        {
            _created.Add(created);
            return created;
        }

        private static float[] RowWeights(Func<int, float> weightAtRow)
        {
            var weights = new float[(_columns + 1) * (_rows + 1)];
            for (var i = 0; i < weights.Length; i++)
            {
                weights[i] = weightAtRow(i / (_columns + 1));
            }

            return weights;
        }

        private static float[] SkirtRowWeights(Func<int, float> weightAtRing)
        {
            var stride = ClothTestMeshes.DefaultSkirtSegments + 1;
            var weights = new float[stride * (ClothTestMeshes.DefaultSkirtRings + 1)];
            for (var i = 0; i < weights.Length; i++)
            {
                weights[i] = weightAtRing(i / stride);
            }

            return weights;
        }

        private static void AssertBindingsRebuildTheMesh(ClothCookedData cooked, Vector3[] vertices, float tolerance)
        {
            Assert.That(cooked.VertexBindings.Count, Is.EqualTo(cooked.BoundVertices.Count));
            for (var i = 0; i < cooked.BoundVertices.Count; i++)
            {
                var rebuilt = ClothVertexBinder.Reconstruct(cooked.VertexBindings[i], cooked.ParticlePositions);
                var original = vertices[cooked.BoundVertices[i]];
                Assert.That(Vector3.Distance(rebuilt, original), Is.LessThanOrEqualTo(tolerance), $"vertex {cooked.BoundVertices[i]}");
            }
        }

        private static void AssertNoConstraintBetweenFixedParticles(ClothCookedData cooked)
        {
            var pins = cooked.ParticlePinWeights;
            foreach (var c in cooked.StretchConstraints)
            {
                Assert.That(pins[c.ParticleA] > 0f || pins[c.ParticleB] > 0f, Is.True);
            }

            foreach (var c in cooked.BendConstraints)
            {
                Assert.That(pins[c.ParticleA] > 0f || pins[c.ParticleB] > 0f || pins[c.ParticleC] > 0f || pins[c.ParticleD] > 0f, Is.True);
            }
        }

        [Test]
        public void AWeldedParticleTakesThePinClosestToFixedOfItsVertices()
        {
            var mesh = Track(ClothTestMeshes.CreateSkirt());
            var part = new ClothPart("skirt");
            var pins = SkirtRowWeights(_ => ClothPart.FreeWeight);
            var seam = ClothTestMeshes.VertexIndex(0, ClothTestMeshes.DefaultSkirtSegments, ClothTestMeshes.DefaultSkirtSegments);
            pins[seam] = 0.25f;
            pins[ClothTestMeshes.VertexIndex(1, 1, ClothTestMeshes.DefaultSkirtSegments)] = 0.75f;
            part.SetPinWeights(pins);
            var simulation = SkirtRowWeights(_ => ClothPart.FreeWeight);
            simulation[ClothTestMeshes.VertexIndex(2, ClothTestMeshes.DefaultSkirtSegments, ClothTestMeshes.DefaultSkirtSegments)] = 0f;
            part.SetSimulationWeights(simulation);
            var weld = ClothWeld.Weld(mesh.vertices, mesh.triangles, part.WeldDistance);

            var weldedPins = ClothCooker.WeldedPins(weld, part);

            Assert.That(weldedPins.Length, Is.EqualTo(weld.Mesh.ParticleCount));
            Assert.That(weldedPins[weld.VertexToParticle[ClothTestMeshes.VertexIndex(0, 0, ClothTestMeshes.DefaultSkirtSegments)]], Is.EqualTo(0.25f));
            Assert.That(weldedPins[weld.VertexToParticle[ClothTestMeshes.VertexIndex(1, 1, ClothTestMeshes.DefaultSkirtSegments)]], Is.EqualTo(0.75f));
            Assert.That(
                weldedPins[weld.VertexToParticle[ClothTestMeshes.VertexIndex(2, 0, ClothTestMeshes.DefaultSkirtSegments)]],
                Is.EqualTo(ClothPart.FixedWeight));
            Assert.That(weldedPins[weld.VertexToParticle[ClothTestMeshes.VertexIndex(3, 0, ClothTestMeshes.DefaultSkirtSegments)]], Is.EqualTo(ClothPart.FreeWeight));
        }

        [Test]
        public void TheReducerGetsThePinsOfTheWeldedParticles()
        {
            var mesh = Track(ClothTestMeshes.CreateSkirt());
            var part = new ClothPart("skirt");
            var pins = SkirtRowWeights(_ => ClothPart.FreeWeight);
            var seam = ClothTestMeshes.VertexIndex(0, ClothTestMeshes.DefaultSkirtSegments, ClothTestMeshes.DefaultSkirtSegments);
            pins[seam] = ClothPart.FixedWeight;
            part.SetPinWeights(pins);
            var reducer = new PinRecordingReducer();

            ClothCooker.CookPart(mesh, part, reducer);

            var weld = ClothWeld.Weld(mesh.vertices, mesh.triangles, part.WeldDistance);
            Assert.That(reducer.Pins, Is.EqualTo(ClothCooker.WeldedPins(weld, part)));
            Assert.That(reducer.Pins[weld.VertexToParticle[seam]], Is.EqualTo(ClothPart.FixedWeight));
        }

        private sealed class PinRecordingReducer : IClothReducer
        {
            public float[] Pins { get; private set; }

            public ClothParticleMesh Reduce(ClothParticleMesh welded, IReadOnlyList<float> weldedPins, ClothPart part)
            {
                Pins = new float[weldedPins.Count];
                for (var i = 0; i < Pins.Length; i++)
                {
                    Pins[i] = weldedPins[i];
                }

                return ClothNoReducer.Instance.Reduce(welded, weldedPins, part);
            }
        }

        private sealed class CornerReducer : IClothReducer
        {
            public ClothParticleMesh Reduce(ClothParticleMesh welded, IReadOnlyList<float> weldedPins, ClothPart part)
            {
                var positions = new[] { welded.Positions[0], welded.Positions[2], welded.Positions[6], welded.Positions[8], welded.Positions[4] };
                return new ClothParticleMesh(
                    positions,
                    new[] { 0, 1, 4, 1, 3, 4, 3, 2, 4, 2, 0, 4 },
                    new[] { 0, 2, 6, 8, ClothParticleMesh.NewParticle });
            }
        }

        private sealed class LeftEdgeSplitReducer : IClothReducer
        {
            public ClothParticleMesh Reduce(ClothParticleMesh welded, IReadOnlyList<float> weldedPins, ClothPart part)
            {
                var positions = new[]
                {
                    welded.Positions[0],
                    welded.Positions[1],
                    welded.Positions[2],
                    welded.Positions[3],
                    (welded.Positions[0] + welded.Positions[2]) * 0.5f,
                };
                return new ClothParticleMesh(
                    positions,
                    new[] { 0, 1, 3, 0, 3, 4, 4, 3, 2 },
                    new[] { 0, 1, 2, 3, ClothParticleMesh.NewParticle });
            }
        }

        private sealed class DuplicatingReducer : IClothReducer
        {
            public ClothParticleMesh Reduce(ClothParticleMesh welded, IReadOnlyList<float> weldedPins, ClothPart part)
            {
                return new ClothParticleMesh(welded.Positions, welded.Triangles, new[] { 0, 0, 2, 3 });
            }
        }
    }
}
