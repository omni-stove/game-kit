using System;
using NUnit.Framework;
using Unity.Mathematics;

namespace GameKit.Cloth.Tests
{
    public sealed class BoneSpringSolverTests
    {
        private const float Spacing = 0.1f;
        private const float Tolerance = 1e-5f;
        private static readonly float3 Gravity = new float3(0f, -9.81f, 0f);

        [Test]
        public void GravityAloneSwingsTheTipDownWithoutStretchingTheChain()
        {
            var spec = new BoneSpringSpec { Stiffness = 0f, Damping = 0f };
            var solver = new BoneSpringSolver(spec);
            var targets = Horizontal(4, float3.zero);
            var state = new BoneSpringState(targets.Length);
            solver.Reset(state, targets);

            solver.Simulate(state, targets, 30, Gravity, null);

            Assert.That(state.Positions[0], Is.EqualTo(targets[0]));
            Assert.That(state.Positions[3].y, Is.LessThan(-0.05f));
            Assert.That(state.Positions[3].x, Is.LessThan(targets[3].x));
            for (var i = 1; i < targets.Length; i++)
            {
                Assert.That(math.distance(state.Positions[i], state.Positions[i - 1]), Is.EqualTo(Spacing).Within(Tolerance));
            }
        }

        [Test]
        public void FullStiffnessPutsEveryBoneBackOnItsTarget()
        {
            var spec = new BoneSpringSpec { Stiffness = 1f, Damping = 0.5f };
            var solver = new BoneSpringSolver(spec);
            var state = new BoneSpringState(3);
            solver.Reset(state, Horizontal(3, float3.zero));

            var hanging = new[] { float3.zero, new float3(0f, -Spacing, 0f), new float3(0f, -2f * Spacing, 0f) };
            solver.Simulate(state, hanging, 1, Gravity, null);

            for (var i = 0; i < hanging.Length; i++)
            {
                AssertNear(state.Positions[i], hanging[i]);
            }
        }

        [Test]
        public void ABoneInsideASphereIsPushedToItsSurface()
        {
            var spec = new BoneSpringSpec { Stiffness = 0f, CollisionRadius = 0.01f };
            var solver = new BoneSpringSolver(spec);
            var targets = Horizontal(2, float3.zero);
            var state = new BoneSpringState(targets.Length);
            solver.Reset(state, targets);

            var sphere = ClothColliderShape.Sphere(new float3(0.12f, 0f, 0f), 0.05f);
            solver.Simulate(state, targets, 1, float3.zero, new[] { sphere });

            AssertNear(state.Positions[1], new float3(0.06f, 0f, 0f));
        }

        [Test]
        public void ABoneInsideACapsuleIsPushedAwayFromItsAxis()
        {
            var spec = new BoneSpringSpec { Stiffness = 0f, CollisionRadius = 0.01f };
            var solver = new BoneSpringSolver(spec);
            var targets = Horizontal(2, float3.zero);
            var state = new BoneSpringState(targets.Length);
            solver.Reset(state, targets);

            var capsule = ClothColliderShape.Capsule(new float3(0.12f, -1f, 0f), new float3(0.12f, 1f, 0f), 0.05f);
            solver.Simulate(state, targets, 1, float3.zero, new[] { capsule });

            AssertNear(state.Positions[1], new float3(0.06f, 0f, 0f));
        }

        [Test]
        public void ATeleportSnapsTheChainToItsTargetsWithoutCarryingSpeed()
        {
            var spec = new BoneSpringSpec { Stiffness = 0f, Damping = 0f };
            var solver = new BoneSpringSolver(spec);
            var state = new BoneSpringState(3);
            solver.Reset(state, Horizontal(3, float3.zero));
            solver.Simulate(state, Horizontal(3, float3.zero), 10, Gravity, null);

            var far = Horizontal(3, new float3(100f, 0f, 0f));
            solver.Simulate(state, far, 1, Gravity, null);

            for (var i = 0; i < far.Length; i++)
            {
                Assert.That(state.Positions[i], Is.EqualTo(far[i]));
                Assert.That(state.PreviousPositions[i], Is.EqualTo(far[i]));
            }

            solver.Simulate(state, far, 1, float3.zero, null);

            for (var i = 0; i < far.Length; i++)
            {
                AssertNear(state.Positions[i], far[i]);
            }
        }

        [Test]
        public void AdvanceAlsoTreatsAJumpPastTheTeleportDistanceAsATeleport()
        {
            var spec = new BoneSpringSpec { TeleportDistance = 0.5f };
            var solver = new BoneSpringSolver(spec);
            var state = new BoneSpringState(3);
            solver.Advance(state, Horizontal(3, float3.zero), 0f, Gravity, null);

            var far = Horizontal(3, new float3(0f, 0f, 0.6f));
            var steps = solver.Advance(state, far, 1f / 60f, Gravity, null);

            Assert.That(steps, Is.EqualTo(0));
            for (var i = 0; i < far.Length; i++)
            {
                Assert.That(state.Positions[i], Is.EqualTo(far[i]));
            }
        }

        [Test]
        public void TheSameStepsGiveTheSameResultEveryTime()
        {
            var first = Run();
            var second = Run();

            Assert.That(second, Is.EqualTo(first));
        }

        [Test]
        public void AdvanceSplitsTimeIntoStepsAtTheTargetFrequency()
        {
            var spec = new BoneSpringSpec { TargetFrequency = 60f, MaxSubsteps = 4 };
            var solver = new BoneSpringSolver(spec);
            var targets = Horizontal(3, float3.zero);
            var state = new BoneSpringState(targets.Length);

            Assert.That(solver.Advance(state, targets, 1f / 60f, Gravity, null), Is.EqualTo(0));
            Assert.That(solver.Advance(state, targets, 1f / 30f, Gravity, null), Is.EqualTo(2));
            Assert.That(solver.Advance(state, targets, 1f / 120f, Gravity, null), Is.EqualTo(0));
            Assert.That(solver.Advance(state, targets, 1f / 120f, Gravity, null), Is.EqualTo(1));
            Assert.That(solver.Advance(state, targets, 1f, Gravity, null), Is.EqualTo(4));
            Assert.That(state.PendingTime, Is.EqualTo(0f));
        }

        [Test]
        public void NoWorldInertiaCarriesTheChainAlongWithItsRoot()
        {
            var spec = new BoneSpringSpec { Stiffness = 0f, Damping = 0f, WorldInertiaScale = 0f };
            var solver = new BoneSpringSolver(spec);
            var state = new BoneSpringState(3);
            solver.Reset(state, Horizontal(3, float3.zero));

            var moved = Horizontal(3, new float3(0f, 0f, 0.5f));
            solver.Simulate(state, moved, 1, float3.zero, null);

            for (var i = 0; i < moved.Length; i++)
            {
                AssertNear(state.Positions[i], moved[i]);
            }
        }

        [Test]
        public void FullWorldInertiaLeavesTheTipBehindTheRoot()
        {
            var spec = new BoneSpringSpec { Stiffness = 0f, Damping = 0f, WorldInertiaScale = 1f };
            var solver = new BoneSpringSolver(spec);
            var state = new BoneSpringState(3);
            solver.Reset(state, Horizontal(3, float3.zero));

            var moved = Horizontal(3, new float3(0f, 0f, 0.5f));
            solver.Simulate(state, moved, 1, float3.zero, null);

            Assert.That(state.Positions[0], Is.EqualTo(moved[0]));
            Assert.That(state.Positions[2].z, Is.LessThan(moved[2].z));
        }

        [Test]
        public void TargetsThatDoNotMatchTheChainAreRefused()
        {
            var solver = new BoneSpringSolver(new BoneSpringSpec());
            var state = new BoneSpringState(3);

            Assert.Throws<ArgumentException>(() => solver.Reset(state, Horizontal(2, float3.zero)));
            Assert.Throws<ArgumentException>(() => solver.Reset(state, new[] { float3.zero, new float3(float.NaN, 0f, 0f), float3.zero }));
            Assert.Throws<ArgumentOutOfRangeException>(() => solver.Advance(state, Horizontal(3, float3.zero), -1f, Gravity, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BoneSpringState(0));
        }

        private static float3[] Run()
        {
            var spec = new BoneSpringSpec { Stiffness = 0.2f, Damping = 0.05f, CollisionRadius = 0.01f };
            var solver = new BoneSpringSolver(spec);
            var state = new BoneSpringState(5);
            var colliders = new[]
            {
                ClothColliderShape.Sphere(new float3(0.2f, -0.15f, 0f), 0.08f),
                ClothColliderShape.Capsule(new float3(0f, -0.3f, -0.1f), new float3(0f, -0.3f, 0.1f), 0.05f),
            };

            solver.Reset(state, Horizontal(5, float3.zero));
            for (var frame = 1; frame <= 60; frame++)
            {
                var angle = frame * 0.1f;
                var root = new float3(math.cos(angle) * 0.2f, 0f, math.sin(angle) * 0.2f);
                solver.Simulate(state, Horizontal(5, root), 2, Gravity, colliders);
            }

            return (float3[])state.Positions.Clone();
        }

        private static float3[] Horizontal(int count, float3 root)
        {
            var targets = new float3[count];
            for (var i = 0; i < count; i++)
            {
                targets[i] = root + new float3(i * Spacing, 0f, 0f);
            }

            return targets;
        }

        private static void AssertNear(float3 actual, float3 expected)
        {
            Assert.That(math.distance(actual, expected), Is.LessThan(Tolerance), $"expected {expected} but was {actual}");
        }
    }
}
