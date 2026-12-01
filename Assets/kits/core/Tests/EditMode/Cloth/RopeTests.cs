using System;
using GameKit.Runtime;
using NUnit.Framework;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;

namespace GameKit.Cloth.Tests
{
    public sealed class RopeTests
    {
        private const float Tolerance = 1e-5f;

        [Test]
        public void RopeDefaultsAreFixed()
        {
            var spec = new RopeSpec();

            Assert.That(RopeSpec.DefaultSegments, Is.EqualTo(16));
            Assert.That(RopeSpec.DefaultSlack, Is.EqualTo(1.05f));
            Assert.That(RopeSpec.DefaultThickness, Is.EqualTo(0.02f));
            Assert.That(RopeSpec.DefaultShapeCompliance, Is.EqualTo(1f));
            Assert.That(RopeSpec.DefaultMaxDistance, Is.EqualTo(10f));
            Assert.That(RopeSpec.DefaultRebuildRatio, Is.EqualTo(0.2f));
            Assert.That(spec.RebuildRatio, Is.EqualTo(RopeSpec.DefaultRebuildRatio));
            Assert.That(spec.Segments, Is.EqualTo(RopeSpec.DefaultSegments));
            Assert.That(spec.ParticleCount, Is.EqualTo(17));
            Assert.That(spec.Slack, Is.EqualTo(RopeSpec.DefaultSlack));
            Assert.That(spec.Thickness, Is.EqualTo(RopeSpec.DefaultThickness));
            Assert.That(spec.Motion.ShapeCompliance, Is.EqualTo(RopeSpec.DefaultShapeCompliance));
            Assert.That(spec.Motion.MaxDistance, Is.EqualTo(RopeSpec.DefaultMaxDistance));
            Assert.That(spec.Motion.Substeps, Is.EqualTo(ClothMotionSpec.DefaultSubsteps));
            Assert.DoesNotThrow(spec.Validate);
        }

        [Test]
        public void ParticleAndConstraintCountsFollowTheSegments()
        {
            var spec = new RopeSpec { Segments = 8 };

            var cooked = RopeCooker.Cook(spec, 4f);

            Assert.That(cooked.PartId, Is.EqualTo(RopeCooker.DefaultPartId));
            Assert.That(cooked.ParticleCount, Is.EqualTo(9));
            Assert.That(cooked.ParticleSkinWeights.Count, Is.EqualTo(9));
            Assert.That(cooked.ParticlePinWeights.Count, Is.EqualTo(9));
            Assert.That(cooked.StretchConstraints.Count, Is.EqualTo(8));
            Assert.That(cooked.BendConstraints, Is.Empty);
            Assert.That(cooked.BoundVertices, Is.Empty);
            Assert.That(cooked.VertexBindings, Is.Empty);
            for (var i = 0; i < 8; i++)
            {
                Assert.That(cooked.StretchConstraints[i].ParticleA, Is.EqualTo(i));
                Assert.That(cooked.StretchConstraints[i].ParticleB, Is.EqualTo(i + 1));
            }
        }

        [Test]
        public void ParticlesStartEvenlyOnAStraightLine()
        {
            var cooked = RopeCooker.Cook(new RopeSpec { Segments = 4 }, 2f);

            var expected = new[] { 0f, 0.5f, 1f, 1.5f, 2f };
            for (var i = 0; i < expected.Length; i++)
            {
                var p = cooked.ParticlePositions[i];
                Assert.That(p.x, Is.EqualTo(0f).Within(Tolerance));
                Assert.That(p.y, Is.EqualTo(0f).Within(Tolerance));
                Assert.That(p.z, Is.EqualTo(expected[i]).Within(Tolerance));
            }
        }

        [Test]
        public void RestLengthIsTheEndDistanceTimesTheSlackPerSegment()
        {
            // 両端 3 m・たるみ 1.2 倍・5 節なら、縄の長さは 3.6 m で 1 節 0.72 m。
            var spec = new RopeSpec { Segments = 5, Slack = 1.2f };

            var cooked = RopeCooker.Cook(spec, 3f);

            foreach (var c in cooked.StretchConstraints)
            {
                Assert.That(c.RestLength, Is.EqualTo(0.72f).Within(Tolerance));
            }
        }

        [Test]
        public void ATautRopeRestsAtTheSpacingOfItsParticles()
        {
            var cooked = RopeCooker.Cook(new RopeSpec { Segments = 10, Slack = 1f }, 5f);

            Assert.That(cooked.StretchConstraints[0].RestLength, Is.EqualTo(0.5f).Within(Tolerance));
        }

        [Test]
        public void BothEndsArePinnedAndTheMiddleIsFree()
        {
            var cooked = RopeCooker.Cook(new RopeSpec { Segments = 3 }, 1f);

            Assert.That(cooked.ParticlePinWeights[0], Is.EqualTo(0f));
            Assert.That(cooked.ParticlePinWeights[1], Is.EqualTo(1f));
            Assert.That(cooked.ParticlePinWeights[2], Is.EqualTo(1f));
            Assert.That(cooked.ParticlePinWeights[3], Is.EqualTo(0f));
        }

        [Test]
        public void TheCookedRopeUsesTheGivenPartId()
        {
            var cooked = RopeCooker.Cook(new RopeSpec(), 1f, "grapple");

            Assert.That(cooked.PartId, Is.EqualTo("grapple"));
            Assert.That(cooked.IsCookedFor(RopeCooker.SourceVertexCount), Is.True);
        }

        [Test]
        public void TargetsAreEvenlySpacedBetweenTheEnds()
        {
            var targets = new NativeArray<float3>(5, Allocator.Temp);
            try
            {
                RopeTargets.Fill(new float3(1f, 2f, 3f), new float3(5f, 2f, -1f), targets);

                var expected = new[]
                {
                    new float3(1f, 2f, 3f),
                    new float3(2f, 2f, 2f),
                    new float3(3f, 2f, 1f),
                    new float3(4f, 2f, 0f),
                    new float3(5f, 2f, -1f),
                };
                for (var i = 0; i < expected.Length; i++)
                {
                    Assert.That(math.distance(targets[i], expected[i]), Is.EqualTo(0f).Within(Tolerance), $"target {i}");
                }
            }
            finally
            {
                targets.Dispose();
            }
        }

        [Test]
        public void TheLastTargetIsExactlyTheEnd()
        {
            var targets = new NativeArray<float3>(7, Allocator.Temp);
            try
            {
                var end = new float3(0.1f, 0.7f, 0.3f);

                RopeTargets.Fill(float3.zero, end, targets);

                Assert.That(targets[6].x, Is.EqualTo(end.x));
                Assert.That(targets[6].y, Is.EqualTo(end.y));
                Assert.That(targets[6].z, Is.EqualTo(end.z));
            }
            finally
            {
                targets.Dispose();
            }
        }

        [Test]
        public void TargetsNeedBothEnds()
        {
            var targets = new NativeArray<float3>(1, Allocator.Temp);
            try
            {
                Assert.Throws<ArgumentException>(() => RopeTargets.Fill(float3.zero, new float3(1f), targets));
            }
            finally
            {
                targets.Dispose();
            }

            Assert.Throws<ArgumentException>(() => RopeTargets.Fill(float3.zero, new float3(1f), default));
        }

        [Test]
        public void NonFiniteTargetEndsAreRefused()
        {
            var targets = new NativeArray<float3>(3, Allocator.Temp);
            try
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => RopeTargets.Fill(new float3(float.NaN), float3.zero, targets));
                Assert.Throws<ArgumentOutOfRangeException>(() => RopeTargets.Fill(float3.zero, new float3(float.PositiveInfinity), targets));
            }
            finally
            {
                targets.Dispose();
            }
        }

        [Test]
        public void SpecValuesOutOfRangeAreRefused()
        {
            var spec = new RopeSpec();

            Assert.Throws<ArgumentOutOfRangeException>(() => spec.Segments = 1);
            Assert.Throws<ArgumentOutOfRangeException>(() => spec.Segments = RopeSpec.MaxSegments + 1);
            Assert.Throws<ArgumentOutOfRangeException>(() => spec.Slack = 0.99f);
            Assert.Throws<ArgumentOutOfRangeException>(() => spec.Slack = float.NaN);
            Assert.Throws<ArgumentOutOfRangeException>(() => spec.Slack = float.PositiveInfinity);
            Assert.Throws<ArgumentOutOfRangeException>(() => spec.Thickness = 0f);
            Assert.Throws<ArgumentOutOfRangeException>(() => spec.Thickness = float.NaN);
            Assert.Throws<ArgumentOutOfRangeException>(() => spec.RebuildRatio = 0f);
            Assert.Throws<ArgumentOutOfRangeException>(() => spec.RebuildRatio = float.PositiveInfinity);
            Assert.That(spec.Segments, Is.EqualTo(RopeSpec.DefaultSegments));
            Assert.That(spec.Slack, Is.EqualTo(RopeSpec.DefaultSlack));
            Assert.That(spec.Thickness, Is.EqualTo(RopeSpec.DefaultThickness));
            Assert.That(spec.RebuildRatio, Is.EqualTo(RopeSpec.DefaultRebuildRatio));
        }

        [Test]
        public void ARopeIsRebuiltOnlyWhenTheEndDistanceChangesBeyondTheRatio()
        {
            // 作ったときの距離 2 m・割合 0.25 なら、1.5 m から 2.5 m までは作り直さない。
            var spec = new RopeSpec { RebuildRatio = 0.25f };

            Assert.That(spec.NeedsRebuild(2f, 2f), Is.False);
            Assert.That(spec.NeedsRebuild(2f, 2.4f), Is.False);
            Assert.That(spec.NeedsRebuild(2f, 1.6f), Is.False);
            Assert.That(spec.NeedsRebuild(2f, 2.6f), Is.True);
            Assert.That(spec.NeedsRebuild(2f, 1.4f), Is.True);
            Assert.That(spec.NeedsRebuild(2f, 0f), Is.True);
            Assert.Throws<ArgumentOutOfRangeException>(() => spec.NeedsRebuild(0f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => spec.NeedsRebuild(1f, float.NaN));
        }

        [Test]
        public void ARebuildRatioBypassingTheSetterIsCaughtByValidate()
        {
            var spec = new RopeSpec();
            JsonUtility.FromJsonOverwrite("{\"_rebuildRatio\":-1}", spec);

            Assert.Throws<ArgumentOutOfRangeException>(spec.Validate);
        }

        [Test]
        public void SpecValuesBypassingTheSettersAreCaughtWhenCooking()
        {
            // Inspector で入った値の代わりに、JSON で setter を通さず書き込む。
            var spec = new RopeSpec();
            JsonUtility.FromJsonOverwrite("{\"_segments\":0}", spec);

            Assert.Throws<ArgumentOutOfRangeException>(spec.Validate);
            Assert.Throws<ArgumentOutOfRangeException>(() => RopeCooker.Cook(spec, 1f));
        }

        [Test]
        public void CookRefusesABadEndDistanceOrPartId()
        {
            var spec = new RopeSpec();

            Assert.Throws<ArgumentNullException>(() => RopeCooker.Cook(null, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => RopeCooker.Cook(spec, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => RopeCooker.Cook(spec, -1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => RopeCooker.Cook(spec, float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => RopeCooker.Cook(spec, float.PositiveInfinity));
            Assert.Throws<ArgumentException>(() => RopeCooker.Cook(spec, 1f, string.Empty));
        }

        [Test]
        public void ACloneDoesNotShareItsMotion()
        {
            var spec = new RopeSpec { Segments = 6 };

            var copy = spec.Clone();
            copy.Segments = 9;
            copy.Motion.MaxDistance = 2f;

            Assert.That(spec.Segments, Is.EqualTo(6));
            Assert.That(spec.Motion.MaxDistance, Is.EqualTo(RopeSpec.DefaultMaxDistance));
        }

        [Test]
        public void TheSettingDrawsWithItsOwnMaterialWhenOneIsSet()
        {
            var setting = ScriptableObject.CreateInstance<RopeSetting>();
            var material = new Material(Shader.Find("Hidden/Internal-Colored"));
            try
            {
                Assert.That(setting.ResolveLineMaterial(), Is.SameAs(StandInShapes.FallbackMaterial()));

                setting.LineMaterial = material;

                Assert.That(setting.ResolveLineMaterial(), Is.SameAs(material));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(material);
                UnityEngine.Object.DestroyImmediate(setting);
            }
        }

        [Test]
        public void ASettingWithAnOutOfRangeSpecDoesNotValidate()
        {
            var setting = ScriptableObject.CreateInstance<RopeSetting>();
            try
            {
                Assert.DoesNotThrow(setting.Validate);

                JsonUtility.FromJsonOverwrite("{\"_slack\":0.5}", setting.Spec);

                Assert.Throws<InvalidOperationException>(setting.Validate);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(setting);
            }
        }
    }
}
