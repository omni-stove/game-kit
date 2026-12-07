using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace GameKit.Cloth.Tests
{
    public sealed class ClothReductionTests
    {
        private const int _segments = 32;
        private const int _rings = 12;
        private const int _skirtParticles = _segments * (_rings + 1);
        private const int _skirtVertices = (_segments + 1) * (_rings + 1);
        private const float _tolerance = 1e-4f;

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
        public void TheSkirtKeepsTheDefaultRatioOfItsParticles()
        {
            var setting = Setting(new ClothPart("skirt") { Reduction = ClothReductionKind.Reduction });

            ClothCooker.Cook(setting);

            var cooked = setting.FindCooked("skirt");
            Assert.That(_skirtParticles, Is.EqualTo(416));
            Assert.That(cooked.ParticleCount, Is.EqualTo(291));
            Assert.That(cooked.SourceVertexCount, Is.EqualTo(_skirtVertices));
            Assert.That(cooked.BoundVertices.Count, Is.EqualTo(_skirtVertices));
        }

        [Test]
        public void TheRatioIsReadFromThePart()
        {
            var setting = Setting(new ClothPart("skirt") { Reduction = ClothReductionKind.Reduction, ReductionRatio = 0.5f });

            ClothCooker.Cook(setting);

            Assert.That(setting.FindCooked("skirt").ParticleCount, Is.EqualTo(208));
        }

        [Test]
        public void EveryVertexOfTheReducedSkirtIsRebuiltWhereItWasAtRest()
        {
            var part = new ClothPart("skirt") { Reduction = ClothReductionKind.Reduction };
            part.SetPinWeights(RingWeights(ring => ring <= 1 ? ClothPart.FixedWeight : ClothPart.FreeWeight));
            var setting = Setting(part);

            ClothCooker.Cook(setting);

            var cooked = setting.FindCooked("skirt");
            Assert.That(cooked.ParticleCount, Is.LessThan(_skirtParticles));
            var vertices = setting.Mesh.vertices;
            for (var i = 0; i < cooked.BoundVertices.Count; i++)
            {
                var rebuilt = ClothVertexBinder.Reconstruct(cooked.VertexBindings[i], cooked.ParticlePositions);
                var original = vertices[cooked.BoundVertices[i]];
                Assert.That(Vector3.Distance(rebuilt, original), Is.LessThanOrEqualTo(_tolerance), $"vertex {cooked.BoundVertices[i]}");
            }
        }

        [Test]
        public void TheOpenEdgesAndThePinBorderKeepTheirParticles()
        {
            var part = new ClothPart("skirt") { Reduction = ClothReductionKind.Reduction };
            part.SetPinWeights(RingWeights(ring => ring <= 1 ? ClothPart.FixedWeight : ClothPart.FreeWeight));
            var setting = Setting(part);

            ClothCooker.Cook(setting);

            var cooked = setting.FindCooked("skirt");
            Assert.That(cooked.ParticleCount, Is.EqualTo(291));
            foreach (var ring in new[] { 0, 1, 2, _rings })
            {
                for (var column = 0; column <= _segments; column++)
                {
                    var vertex = ClothTestMeshes.VertexIndex(ring, column, _segments);
                    var binding = cooked.VertexBindings[IndexOf(cooked.BoundVertices, vertex)];
                    Assert.That(binding.ParticleB, Is.EqualTo(binding.ParticleA), $"ring {ring} column {column}");
                    Assert.That(binding.ParticleC, Is.EqualTo(binding.ParticleA), $"ring {ring} column {column}");
                }
            }

            var fixedCount = 0;
            foreach (var pin in cooked.ParticlePinWeights)
            {
                if (pin <= ClothPart.FixedWeight)
                {
                    fixedCount++;
                }
            }

            Assert.That(fixedCount, Is.EqualTo(_segments * 2));
        }

        [Test]
        public void KeptParticlesStayWhereTheyWereAndPointAtTheirWeldedParticle()
        {
            var weld = WeldedSkirt();
            var welded = weld.Mesh;

            var reduced = Reduce(ClothReduction.Instance, weld, new ClothPart("skirt"));

            Assert.That(reduced.ParticleCount, Is.EqualTo(291));
            var previous = -1;
            for (var i = 0; i < reduced.ParticleCount; i++)
            {
                var source = reduced.Sources[i];
                Assert.That(source, Is.GreaterThan(previous));
                Assert.That(reduced.Positions[i], Is.EqualTo(welded.Positions[source]));
                previous = source;
            }

            Assert.That(reduced.TriangleCount, Is.GreaterThan(0));
            Assert.That(reduced.TriangleCount, Is.LessThan(welded.TriangleCount));
        }

        [Test]
        public void ARatioOfOneKeepsEveryParticle()
        {
            var weld = WeldedSkirt();
            var welded = weld.Mesh;

            var reduced = Reduce(ClothReduction.Instance, weld, new ClothPart("skirt") { ReductionRatio = 1f });

            Assert.That(reduced.ParticleCount, Is.EqualTo(welded.ParticleCount));
            Assert.That(reduced.Triangles, Is.EqualTo(welded.Triangles));
        }

        [Test]
        public void ReducingTheSameInputTwiceGivesTheSameOutput()
        {
            var weld = WeldedSkirt();
            var part = new ClothPart("skirt");

            var first = Reduce(ClothReduction.Instance, weld, part);
            var second = Reduce(ClothReduction.Instance, weld, part);

            Assert.That(second.Sources, Is.EqualTo(first.Sources));
            Assert.That(second.Triangles, Is.EqualTo(first.Triangles));
        }

        [Test]
        public void TheTargetIsTheRoundedRatioButNeverBelowATriangle()
        {
            Assert.That(ClothReduction.TargetCount(416, 0.7f), Is.EqualTo(291));
            Assert.That(ClothReduction.TargetCount(10000, ClothPart.DefaultReductionRatio), Is.EqualTo(7000));
            Assert.That(ClothReduction.TargetCount(100, 0.01f), Is.EqualTo(ClothReduction.MinParticleCount));
            Assert.That(ClothReduction.TargetCount(2, 0.01f), Is.EqualTo(2));
            Assert.That(ClothReduction.TargetCount(0, 0.5f), Is.EqualTo(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => ClothReduction.TargetCount(10, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => ClothReduction.TargetCount(10, 1.5f));
            Assert.Throws<ArgumentOutOfRangeException>(() => ClothReduction.TargetCount(-1, 0.5f));
        }

        [Test]
        public void TheCookerPicksTheReducerByTheKindOfThePart()
        {
            Assert.That(ClothCooker.ReducerFor(new ClothPart("skirt")), Is.SameAs(ClothNoReducer.Instance));
            Assert.That(ClothCooker.ReducerFor(new ClothPart("skirt") { Reduction = ClothReductionKind.Reduction }), Is.TypeOf<ClothReduction>());
            Assert.That(ClothCooker.ReducerFor(new ClothPart("skirt") { Reduction = ClothReductionKind.Remesh }), Is.TypeOf<ClothRemesh>());
            Assert.Throws<ArgumentNullException>(() => ClothCooker.ReducerFor(null));
        }

        [Test]
        public void TheCookerMakesTheReducerWithTheSettingsOfThePart()
        {
            var part = new ClothPart("skirt")
            {
                Reduction = ClothReductionKind.Reduction,
                ReductionBoundaryWeight = 5f,
                ReductionMinNormalDot = -0.5f,
            };

            var reducer = (ClothReduction)ClothCooker.ReducerFor(part);

            Assert.That(reducer.BoundaryWeight, Is.EqualTo(5f));
            Assert.That(reducer.MinNormalDot, Is.EqualTo(-0.5f));
        }

        [Test]
        public void AParticlePinnedOnlyOnTheFarSideOfTheSeamIsKept()
        {
            var part = new ClothPart("skirt") { Reduction = ClothReductionKind.Reduction, ReductionRatio = 0.1f };
            var pins = RingWeights(_ => ClothPart.FreeWeight);
            var seam = ClothTestMeshes.VertexIndex(0, _segments, _segments);
            pins[seam] = ClothPart.FixedWeight;
            part.SetPinWeights(pins);
            var setting = Setting(part);

            ClothCooker.Cook(setting);

            var cooked = setting.FindCooked("skirt");
            AssertKeptFixedAtItsVertex(cooked, setting.Mesh.vertices, seam);
            AssertKeptFixedAtItsVertex(cooked, setting.Mesh.vertices, ClothTestMeshes.VertexIndex(0, 0, _segments));
        }

        [Test]
        public void AParticleLeftOutOfTheSimulationOnlyOnTheFarSideOfTheSeamIsKept()
        {
            var part = new ClothPart("skirt") { Reduction = ClothReductionKind.Reduction, ReductionRatio = 0.1f };
            var simulation = RingWeights(_ => ClothPart.FreeWeight);
            var seam = ClothTestMeshes.VertexIndex(0, _segments, _segments);
            simulation[seam] = 0f;
            part.SetSimulationWeights(simulation);
            var setting = Setting(part);

            ClothCooker.Cook(setting);

            AssertKeptFixedAtItsVertex(setting.FindCooked("skirt"), setting.Mesh.vertices, seam);
        }

        [Test]
        public void APartWithoutReductionKeepsEveryParticleEvenWithARatio()
        {
            var setting = Setting(new ClothPart("skirt") { ReductionRatio = 0.5f });

            ClothCooker.Cook(setting);

            Assert.That(setting.FindCooked("skirt").ParticleCount, Is.EqualTo(_skirtParticles));
        }

        [Test]
        public void BadSettingsAreRefused()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ClothReduction(-1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ClothReduction(float.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ClothReduction(ClothReduction.DefaultBoundaryWeight, 1.5f));
            var part = new ClothPart("skirt");
            var weld = WeldedSkirt();
            var pins = ClothCooker.WeldedPins(weld, part);
            Assert.Throws<ArgumentNullException>(() => ClothReduction.Instance.Reduce(null, pins, part));
            Assert.Throws<ArgumentNullException>(() => ClothReduction.Instance.Reduce(weld.Mesh, null, part));
            Assert.Throws<ArgumentNullException>(() => ClothReduction.Instance.Reduce(weld.Mesh, pins, null));
            Assert.Throws<ArgumentException>(() => ClothReduction.Instance.Reduce(weld.Mesh, new float[1], part));
            Assert.Throws<ArgumentNullException>(() => ClothReduction.For(null));
            Assert.Throws<ArgumentOutOfRangeException>(() => part.ReductionBoundaryWeight = -1f);
            Assert.Throws<ArgumentOutOfRangeException>(() => part.ReductionBoundaryWeight = float.PositiveInfinity);
            Assert.Throws<ArgumentOutOfRangeException>(() => part.ReductionMinNormalDot = 1.5f);
            Assert.Throws<ArgumentOutOfRangeException>(() => part.ReductionMinNormalDot = float.NaN);
            Assert.That(part.ReductionBoundaryWeight, Is.EqualTo(ClothReduction.DefaultBoundaryWeight));
            Assert.That(part.ReductionMinNormalDot, Is.EqualTo(ClothReduction.DefaultMinNormalDot));
        }

        private ClothSetting Setting(ClothPart part)
        {
            var mesh = Track(ClothTestMeshes.CreateSkirt(_segments, _rings));
            var setting = Track(ScriptableObject.CreateInstance<ClothSetting>());
            setting.Mesh = mesh;
            setting.SetParts(new[] { part });
            return setting;
        }

        private ClothWeldResult WeldedSkirt()
        {
            var mesh = Track(ClothTestMeshes.CreateSkirt(_segments, _rings));
            return ClothWeld.Weld(mesh.vertices, mesh.triangles, ClothPart.DefaultWeldDistance);
        }

        private static ClothParticleMesh Reduce(IClothReducer reducer, ClothWeldResult weld, ClothPart part)
        {
            return reducer.Reduce(weld.Mesh, ClothCooker.WeldedPins(weld, part), part);
        }

        private static void AssertKeptFixedAtItsVertex(ClothCookedData cooked, Vector3[] vertices, int vertex)
        {
            var binding = cooked.VertexBindings[IndexOf(cooked.BoundVertices, vertex)];
            Assert.That(binding.ParticleB, Is.EqualTo(binding.ParticleA), $"vertex {vertex}");
            Assert.That(binding.ParticleC, Is.EqualTo(binding.ParticleA), $"vertex {vertex}");
            Assert.That(cooked.ParticlePinWeights[binding.ParticleA], Is.EqualTo(ClothPart.FixedWeight), $"vertex {vertex}");
            Assert.That(Vector3.Distance(cooked.ParticlePositions[binding.ParticleA], vertices[vertex]), Is.LessThanOrEqualTo(_tolerance), $"vertex {vertex}");
        }

        private T Track<T>(T created) where T : UnityEngine.Object
        {
            _created.Add(created);
            return created;
        }

        private static float[] RingWeights(Func<int, float> weightAtRing)
        {
            var weights = new float[_skirtVertices];
            for (var i = 0; i < weights.Length; i++)
            {
                weights[i] = weightAtRing(i / (_segments + 1));
            }

            return weights;
        }

        private static int IndexOf(IReadOnlyList<int> list, int value)
        {
            for (var i = 0; i < list.Count; i++)
            {
                if (list[i] == value)
                {
                    return i;
                }
            }

            Assert.Fail($"vertex {value} is not bound");
            return -1;
        }
    }
}
