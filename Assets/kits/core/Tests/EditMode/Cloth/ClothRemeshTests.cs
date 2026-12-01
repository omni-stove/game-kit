using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace GameKit.Cloth.Tests
{
    public sealed class ClothRemeshTests
    {
        private const int _segments = 32;
        private const int _rings = 12;
        private const int _skirtVertices = (_segments + 1) * (_rings + 1);
        private const float _tolerance = 1e-4f;
        private const float _maxEdgeVariation = 0.35f;
        private const float _maxSurfaceDistance = 0.005f;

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
        public void RemeshingLeavesFewerParticlesThanReduction()
        {
            var reduced = Setting(PinnedTopPart(ClothReductionKind.Reduction));
            var remeshed = Setting(PinnedTopPart(ClothReductionKind.Remesh));

            ClothCooker.Cook(reduced);
            ClothCooker.Cook(remeshed);

            Assert.That(reduced.FindCooked("skirt").ParticleCount, Is.EqualTo(291));
            Assert.That(remeshed.FindCooked("skirt").ParticleCount, Is.LessThan(reduced.FindCooked("skirt").ParticleCount));
        }

        [Test]
        public void TheEdgesOfTheFreeRegionHaveEvenLengths()
        {
            var setting = Setting(PinnedTopPart(ClothReductionKind.Remesh));

            ClothCooker.Cook(setting);

            var cooked = setting.FindCooked("skirt");
            var lengths = new List<float>();
            foreach (var constraint in cooked.StretchConstraints)
            {
                if (cooked.ParticlePinWeights[constraint.ParticleA] >= ClothPart.FreeWeight
                    && cooked.ParticlePinWeights[constraint.ParticleB] >= ClothPart.FreeWeight)
                {
                    lengths.Add(constraint.RestLength);
                }
            }

            Assert.That(lengths.Count, Is.GreaterThan(0));
            Assert.That(Variation(lengths), Is.LessThanOrEqualTo(_maxEdgeVariation));
        }

        [Test]
        public void EveryVertexOfTheRemeshedSkirtIsRebuiltWhereItWasAtRest()
        {
            var setting = Setting(PinnedTopPart(ClothReductionKind.Remesh));

            ClothCooker.Cook(setting);

            var cooked = setting.FindCooked("skirt");
            Assert.That(cooked.BoundVertices.Count, Is.EqualTo(_skirtVertices));
            var vertices = setting.Mesh.vertices;
            for (var i = 0; i < cooked.BoundVertices.Count; i++)
            {
                var rebuilt = ClothVertexBinder.Reconstruct(cooked.VertexBindings[i], cooked.ParticlePositions);
                var original = vertices[cooked.BoundVertices[i]];
                Assert.That(Vector3.Distance(rebuilt, original), Is.LessThanOrEqualTo(_tolerance), $"vertex {cooked.BoundVertices[i]}");
            }
        }

        [Test]
        public void ThePinnedRingsKeepTheirParticlesAndNoOtherParticleIsFixed()
        {
            var setting = Setting(PinnedTopPart(ClothReductionKind.Remesh));

            ClothCooker.Cook(setting);

            var cooked = setting.FindCooked("skirt");
            foreach (var ring in new[] { 0, 1 })
            {
                for (var column = 0; column <= _segments; column++)
                {
                    var vertex = ClothTestMeshes.VertexIndex(ring, column, _segments);
                    var binding = cooked.VertexBindings[IndexOf(cooked.BoundVertices, vertex)];
                    Assert.That(binding.ParticleB, Is.EqualTo(binding.ParticleA), $"ring {ring} column {column}");
                    Assert.That(binding.ParticleC, Is.EqualTo(binding.ParticleA), $"ring {ring} column {column}");
                    Assert.That(
                        Vector3.Distance(cooked.ParticlePositions[binding.ParticleA], setting.Mesh.vertices[vertex]),
                        Is.LessThanOrEqualTo(_tolerance),
                        $"ring {ring} column {column}");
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
        public void EveryParticleStaysOnTheSkirt()
        {
            var setting = Setting(PinnedTopPart(ClothReductionKind.Remesh));

            ClothCooker.Cook(setting);

            foreach (var particle in setting.FindCooked("skirt").ParticlePositions)
            {
                var along = -particle.y / ClothTestMeshes.DefaultSkirtHeight;
                Assert.That(along, Is.InRange(-_tolerance, 1f + _tolerance), $"particle at {particle}");
                var radius = Mathf.Lerp(ClothTestMeshes.DefaultSkirtTopRadius, ClothTestMeshes.DefaultSkirtBottomRadius, along);
                var distance = Mathf.Abs(new Vector2(particle.x, particle.z).magnitude - radius);
                Assert.That(distance, Is.LessThanOrEqualTo(_maxSurfaceDistance), $"particle at {particle}");
            }
        }

        [Test]
        public void TheRemeshedSkirtIsAnOrientedSurfaceWithTwoClosedRims()
        {
            var welded = WeldedSkirt();

            var remeshed = ClothRemesh.Instance.Reduce(welded, new ClothPart("skirt"));

            var directed = new HashSet<(int, int)>();
            var triangles = remeshed.Triangles;
            for (var t = 0; t < triangles.Count; t += 3)
            {
                var a = triangles[t];
                var b = triangles[t + 1];
                var c = triangles[t + 2];
                Assert.That(a != b && b != c && c != a, Is.True, $"triangle {t / 3} repeats a particle");
                var area = Vector3.Cross(remeshed.Positions[b] - remeshed.Positions[a], remeshed.Positions[c] - remeshed.Positions[a]).magnitude;
                Assert.That(area, Is.GreaterThan(0f), $"triangle {t / 3} has no area");
                Assert.That(directed.Add((a, b)), Is.True, $"edge {a}-{b} is shared the same way twice");
                Assert.That(directed.Add((b, c)), Is.True, $"edge {b}-{c} is shared the same way twice");
                Assert.That(directed.Add((c, a)), Is.True, $"edge {c}-{a} is shared the same way twice");
            }

            var rimEdges = new int[remeshed.ParticleCount];
            var rimEdgeCount = 0;
            foreach (var (a, b) in directed)
            {
                if (!directed.Contains((b, a)))
                {
                    rimEdges[a]++;
                    rimEdges[b]++;
                    rimEdgeCount++;
                }
            }

            var rimParticles = 0;
            foreach (var count in rimEdges)
            {
                Assert.That(count == 0 || count == 2, Is.True, "a rim particle must sit between exactly two rim edges");
                if (count == 2)
                {
                    rimParticles++;
                }
            }

            Assert.That(rimEdgeCount, Is.EqualTo(rimParticles));
            var edgeCount = (directed.Count + rimEdgeCount) / 2;
            Assert.That(remeshed.ParticleCount - edgeCount + remeshed.TriangleCount, Is.EqualTo(0), "a band with two rims has Euler characteristic 0");
        }

        [Test]
        public void MovedAndNewParticlesAreMarkedAsNew()
        {
            var welded = WeldedSkirt();
            var part = PinnedTopPart(ClothReductionKind.Remesh);

            var remeshed = ClothRemesh.Instance.Reduce(welded, part);

            var newCount = 0;
            for (var i = 0; i < remeshed.ParticleCount; i++)
            {
                var source = remeshed.Sources[i];
                if (source == ClothParticleMesh.NewParticle)
                {
                    newCount++;
                    continue;
                }

                Assert.That(remeshed.Positions[i], Is.EqualTo(welded.Positions[source]), $"particle {i}");
            }

            Assert.That(newCount, Is.GreaterThan(0));
        }

        [Test]
        public void ALongerTargetEdgeLeavesFewerParticles()
        {
            var welded = WeldedSkirt();
            var part = PinnedTopPart(ClothReductionKind.Remesh);

            var standard = ClothRemesh.Instance.Reduce(welded, part);
            part.RemeshEdgeScale = 2.5f;
            var coarse = ClothRemesh.Instance.Reduce(welded, part);

            Assert.That(coarse.ParticleCount, Is.LessThan(standard.ParticleCount));
        }

        [Test]
        public void TheIterationCountIsReadFromThePart()
        {
            var welded = WeldedSkirt();
            var part = PinnedTopPart(ClothReductionKind.Remesh);

            part.RemeshIterations = 1;
            var once = ClothRemesh.Instance.Reduce(welded, part);
            part.RemeshIterations = ClothPart.DefaultRemeshIterations;
            var standard = ClothRemesh.Instance.Reduce(welded, part);

            Assert.That(once.Positions, Is.Not.EqualTo(standard.Positions));
        }

        [Test]
        public void RemeshingTheSameInputTwiceGivesTheSameOutput()
        {
            var welded = WeldedSkirt();
            var part = PinnedTopPart(ClothReductionKind.Remesh);

            var first = ClothRemesh.Instance.Reduce(welded, part);
            var second = ClothRemesh.Instance.Reduce(welded, part);

            Assert.That(second.Sources, Is.EqualTo(first.Sources));
            Assert.That(second.Positions, Is.EqualTo(first.Positions));
            Assert.That(second.Triangles, Is.EqualTo(first.Triangles));
        }

        [Test]
        public void AFullyPinnedPartKeepsTheReduction()
        {
            var welded = WeldedSkirt();
            var part = new ClothPart("skirt");
            part.SetPinWeights(RingWeights(_ => ClothPart.FixedWeight));

            var remeshed = ClothRemesh.Instance.Reduce(welded, part);
            var reduced = ClothReduction.Instance.Reduce(welded, part);

            Assert.That(remeshed.Sources, Is.EqualTo(reduced.Sources));
            Assert.That(remeshed.Triangles, Is.EqualTo(reduced.Triangles));
        }

        [Test]
        public void ParticlesPinnedBelowTheFreeThresholdAreKeptInPlace()
        {
            var welded = WeldedSkirt();
            var part = new ClothPart("skirt");
            part.SetPinWeights(RingWeights(ring => ring <= 1 ? 0.25f : ClothPart.FreeWeight));

            var remeshed = ClothRemesh.Instance.Reduce(welded, part);
            var reduced = ClothReduction.Instance.Reduce(welded, part);

            var kept = new HashSet<int>(remeshed.Sources);
            var pinnedCount = 0;
            foreach (var source in reduced.Sources)
            {
                var ring = welded.Sources[source] / (_segments + 1);
                if (ring <= 1)
                {
                    pinnedCount++;
                    Assert.That(kept.Contains(source), Is.True, $"welded particle {source} on ring {ring}");
                }
            }

            Assert.That(pinnedCount, Is.GreaterThan(0));
        }

        [Test]
        public void BadSettingsAreRefused()
        {
            var part = new ClothPart("skirt");

            Assert.Throws<ArgumentOutOfRangeException>(() => part.RemeshEdgeScale = 0f);
            Assert.Throws<ArgumentOutOfRangeException>(() => part.RemeshEdgeScale = float.NaN);
            Assert.Throws<ArgumentOutOfRangeException>(() => part.RemeshEdgeScale = float.PositiveInfinity);
            Assert.Throws<ArgumentOutOfRangeException>(() => part.RemeshIterations = 0);
            Assert.That(part.RemeshEdgeScale, Is.EqualTo(ClothPart.DefaultRemeshEdgeScale));
            Assert.That(part.RemeshIterations, Is.EqualTo(ClothPart.DefaultRemeshIterations));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ClothRemesh(-0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ClothRemesh(1.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ClothRemesh(ClothRemesh.DefaultMinFreePin, -1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ClothRemesh(ClothRemesh.DefaultMinFreePin, float.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new ClothRemesh(ClothRemesh.DefaultMinFreePin, ClothRemesh.DefaultBoundaryTolerance, 1.5f));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new ClothRemesh(ClothRemesh.DefaultMinFreePin, ClothRemesh.DefaultBoundaryTolerance, ClothRemesh.DefaultMinNormalDot, -1.5f));
            Assert.Throws<ArgumentNullException>(() => ClothRemesh.Instance.Reduce(null, part));
            Assert.Throws<ArgumentNullException>(() => ClothRemesh.Instance.Reduce(WeldedSkirt(), null));
        }

        private static ClothPart PinnedTopPart(ClothReductionKind kind)
        {
            var part = new ClothPart("skirt") { Reduction = kind };
            part.SetPinWeights(RingWeights(ring => ring <= 1 ? ClothPart.FixedWeight : ClothPart.FreeWeight));
            return part;
        }

        private ClothSetting Setting(ClothPart part)
        {
            var mesh = Track(ClothTestMeshes.CreateSkirt(_segments, _rings));
            var setting = Track(ScriptableObject.CreateInstance<ClothSetting>());
            setting.Mesh = mesh;
            setting.SetParts(new[] { part });
            return setting;
        }

        private ClothParticleMesh WeldedSkirt()
        {
            var mesh = Track(ClothTestMeshes.CreateSkirt(_segments, _rings));
            return ClothWeld.Weld(mesh.vertices, mesh.triangles, ClothPart.DefaultWeldDistance).Mesh;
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

        private static float Variation(List<float> values)
        {
            var mean = 0.0;
            foreach (var value in values)
            {
                mean += value;
            }

            mean /= values.Count;
            var variance = 0.0;
            foreach (var value in values)
            {
                variance += (value - mean) * (value - mean);
            }

            return (float)(Math.Sqrt(variance / values.Count) / mean);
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
