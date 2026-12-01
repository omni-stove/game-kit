using System;
using System.Collections.Generic;
using NUnit.Framework;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;

namespace GameKit.Cloth.Tests
{
    public sealed class ClothCpuSolverTests
    {
        private const float Frame = 1f / 60f;
        private const float Gravity = -9.81f;
        private static readonly float3 Down = new float3(0f, Gravity, 0f);

        [Test]
        public void AFreeParticleFallsLikeSemiImplicitEuler()
        {
            const int frames = 30;
            using var solver = Solver(Down);
            solver.Initialize(Cooked(new[] { Vector3.zero }, new[] { 1f }), FreeMotion());

            Run(solver, new[] { float3.zero }, frames);

            var n = frames * ClothMotionSpec.DefaultSubsteps;
            var h = Frame / ClothMotionSpec.DefaultSubsteps;
            var expected = Gravity * h * h * n * (n + 1) / 2f;
            var position = Positions(solver)[0];
            Assert.That(position.y, Is.EqualTo(expected).Within(1e-4f));
            Assert.That(position.x, Is.EqualTo(0f));
            Assert.That(position.z, Is.EqualTo(0f));
        }

        [Test]
        public void ALongFrameIsSplitIntoStepsAtTheTargetFrequency()
        {
            using var solver = Solver(Down);
            solver.Initialize(Cooked(new[] { Vector3.zero }, new[] { 1f }), FreeMotion());

            using (var targets = new NativeArray<float3>(new[] { float3.zero }, Allocator.TempJob))
            {
                solver.Step(2f * Frame, targets, default);
            }

            var n = 2 * ClothMotionSpec.DefaultSubsteps;
            var h = Frame / ClothMotionSpec.DefaultSubsteps;
            Assert.That(Positions(solver)[0].y, Is.EqualTo(Gravity * h * h * n * (n + 1) / 2f).Within(1e-6f));
        }

        [Test]
        public void AStretchedEdgeReturnsToItsRestLength()
        {
            const float rest = 0.2f;
            using var solver = Solver(float3.zero);
            solver.Initialize(
                Cooked(
                    new[] { Vector3.zero, new Vector3(0.5f, 0f, 0f) },
                    new[] { 1f, 1f },
                    new[] { new ClothStretchConstraint(0, 1, rest) }),
                FreeMotion());
            var targets = new[] { float3.zero, new float3(0.5f, 0f, 0f) };

            for (var frame = 0; frame < 10; frame++)
            {
                Run(solver, targets, 1);
                var p = Positions(solver);
                Assert.That(math.distance(p[0], p[1]), Is.EqualTo(rest).Within(1e-4f), $"frame {frame}");
            }
        }

        [Test]
        public void AParticleNeverLeavesItsMaxDistanceScaledByThePinWeight()
        {
            const float pin = 0.5f;
            var motion = FreeMotion();
            motion.MaxDistance = 0.2f;
            motion.Damping = 0.1f;
            var reach = motion.MaxDistance * pin;
            using var solver = Solver(Down);
            solver.Initialize(Cooked(new[] { Vector3.zero }, new[] { pin }), motion);

            for (var frame = 0; frame < 60; frame++)
            {
                Run(solver, new[] { float3.zero }, 1);
                Assert.That(math.length(Positions(solver)[0]), Is.LessThanOrEqualTo(reach + 1e-5f), $"frame {frame}");
            }

            var settled = Positions(solver)[0];
            Assert.That(settled.y, Is.EqualTo(-reach).Within(1e-4f));
        }

        [Test]
        public void AParticleInsideASphereIsPushedOutByTheClothThickness()
        {
            var collision = new ClothCollisionSpec { Thickness = 0.01f, Friction = 0.5f };
            using var solver = Solver(float3.zero, collision);
            solver.Initialize(Cooked(new[] { Vector3.zero }, new[] { 1f }), SingleSubstepMotion());

            Run(solver, new[] { new float3(0f, 0.05f, 0f) }, 1, new[] { ClothColliderShape.Sphere(float3.zero, 0.1f) });

            var p = Positions(solver)[0];
            Assert.That(p.x, Is.EqualTo(0f).Within(1e-6f));
            Assert.That(p.y, Is.EqualTo(0.11f).Within(1e-5f));
            Assert.That(p.z, Is.EqualTo(0f).Within(1e-6f));
        }

        [Test]
        public void AParticleInsideACapsuleIsPushedAwayFromItsAxis()
        {
            var collision = new ClothCollisionSpec { Thickness = 0.01f };
            using var solver = Solver(float3.zero, collision);
            solver.Initialize(Cooked(new[] { Vector3.zero }, new[] { 1f }), SingleSubstepMotion());
            var capsule = ClothColliderShape.Capsule(new float3(0f, -1f, 0f), new float3(0f, 1f, 0f), 0.1f);

            Run(solver, new[] { new float3(0.05f, 0.3f, 0f) }, 1, new[] { capsule });

            var p = Positions(solver)[0];
            Assert.That(p.x, Is.EqualTo(0.11f).Within(1e-5f));
            Assert.That(p.y, Is.EqualTo(0.3f).Within(1e-5f));
            Assert.That(p.z, Is.EqualTo(0f).Within(1e-6f));
        }

        [Test]
        public void FrictionHoldsBackSlidingAlongACollider()
        {
            var slippery = SlideAlongFloor(0f);
            var rough = SlideAlongFloor(1f);

            Assert.That(slippery.x, Is.GreaterThan(0.05f));
            Assert.That(rough.x, Is.LessThan(slippery.x));
        }

        [Test]
        public void AParticleWithPinWeightZeroStaysOnItsTarget()
        {
            using var solver = Solver(Down);
            solver.Initialize(
                Cooked(
                    new[] { new Vector3(0f, 1f, 0f), new Vector3(0f, 0.8f, 0f) },
                    new[] { 0f, 1f },
                    new[] { new ClothStretchConstraint(0, 1, 0.2f) }),
                FreeMotion());

            for (var frame = 0; frame < 60; frame++)
            {
                var anchor = new float3(0.01f * frame, 1f, 0f);
                Run(solver, new[] { anchor, new float3(0f, 0.8f, 0f) }, 1);
                Assert.That(Positions(solver)[0], Is.EqualTo(anchor), $"frame {frame}");
            }
        }

        [Test]
        public void TheSameInputGivesTheSamePositionsEveryRun()
        {
            var first = SimulateGrid(120);
            var second = SimulateGrid(120);

            Assert.That(second, Is.EqualTo(first));
            foreach (var p in first)
            {
                Assert.That(math.all(math.isfinite(p)), Is.True);
            }
        }

        [Test]
        public void BendingIsSolvedOnlyOutsideLightweightMode()
        {
            var folded = FoldedHinge(false);
            var light = FoldedHinge(true);

            Assert.That(math.abs(folded), Is.LessThan(0.5f));
            Assert.That(light, Is.EqualTo(math.PI / 2f).Within(1e-5f));
        }

        [Test]
        public void ATeleportDoesNotFlingTheCloth()
        {
            var motion = FreeMotion();
            motion.MaxDistance = 0.2f;
            using var solver = Solver(float3.zero);
            solver.Initialize(Cooked(new[] { Vector3.zero }, new[] { 1f }), motion);
            solver.SetWorldTransform(float4x4.identity);
            Run(solver, new[] { float3.zero }, 1);

            var far = new float3(100f, 0f, 0f);
            solver.SetWorldTransform(float4x4.Translate(far));
            Run(solver, new[] { far }, 1);
            var previous = Positions(solver)[0];
            Assert.That(math.distance(previous, far), Is.LessThanOrEqualTo(motion.MaxDistance + 1e-4f));

            for (var frame = 0; frame < 10; frame++)
            {
                Run(solver, new[] { far }, 1);
                var current = Positions(solver)[0];
                Assert.That(math.distance(current, previous), Is.LessThan(0.01f), $"frame {frame}");
                previous = current;
            }
        }

        [Test]
        public void WithoutWorldInertiaTheClothMovesWithTheMesh()
        {
            var motion = FreeMotion();
            motion.WorldInertiaScale = 0f;
            using var solver = Solver(float3.zero);
            solver.Initialize(Cooked(new[] { Vector3.zero }, new[] { 1f }), motion);
            Run(solver, new[] { float3.zero }, 1);

            var moved = new float3(3f, 0f, 0f);
            solver.SetWorldTransform(float4x4.Translate(moved));
            Run(solver, new[] { moved }, 1);

            Assert.That(math.distance(Positions(solver)[0], moved), Is.LessThan(1e-4f));
        }

        [Test]
        public void ThousandsOfParticlesStayFinite()
        {
            var cooked = Grid(64, 64, 0.02f);
            Assert.That(cooked.ParticleCount, Is.EqualTo(4096));
            using var solver = Solver(Down, new ClothCollisionSpec());
            solver.Initialize(cooked, new ClothMotionSpec());

            Run(solver, Targets(cooked), 5, new[] { ClothColliderShape.Sphere(new float3(0.6f, -0.6f, 0.1f), 0.2f) });

            foreach (var p in Positions(solver))
            {
                Assert.That(math.all(math.isfinite(p)), Is.True);
            }
        }

        [Test]
        public void PositionsAreUnavailableUntilTheFirstStep()
        {
            using var solver = Solver(Down);
            using var destination = new NativeArray<float3>(1, Allocator.TempJob);

            Assert.That(solver.TryCopyPositions(destination), Is.False);
            solver.Initialize(Cooked(new[] { Vector3.zero }, new[] { 1f }), FreeMotion());
            Assert.That(solver.IsInitialized, Is.True);
            Assert.That(solver.ParticleCount, Is.EqualTo(1));
            Assert.That(solver.Kind, Is.EqualTo(ClothSolverKind.Cpu));
            Assert.That(solver.TryCopyPositions(destination), Is.False);
        }

        [Test]
        public void BadCallsAreRefused()
        {
            var solver = Solver(Down);
            using var wrong = new NativeArray<float3>(2, Allocator.TempJob);
            using var one = new NativeArray<float3>(1, Allocator.TempJob);

            Assert.Throws<InvalidOperationException>(() => solver.Step(Frame, one, default));
            Assert.Throws<ArgumentNullException>(() => solver.Initialize(null, new ClothMotionSpec()));
            solver.Initialize(Cooked(new[] { Vector3.zero }, new[] { 1f }), FreeMotion());
            Assert.Throws<ArgumentException>(() => solver.Step(Frame, wrong, default));
            Assert.Throws<ArgumentOutOfRangeException>(() => solver.Step(-Frame, one, default));
            Assert.Throws<ArgumentOutOfRangeException>(() => solver.Step(float.NaN, one, default));
            Assert.Throws<ArgumentException>(() => solver.SetWorldTransform(float4x4.Scale(0f)));
            solver.Step(Frame, one, default);
            Assert.Throws<ArgumentException>(() => solver.TryCopyPositions(wrong));

            solver.Dispose();
            Assert.That(solver.IsInitialized, Is.False);
            Assert.That(solver.ParticleCount, Is.EqualTo(0));
            Assert.DoesNotThrow(solver.Dispose);
            Assert.Throws<ObjectDisposedException>(() => solver.Step(Frame, one, default));
        }

        [Test]
        public void InitializingAgainReplacesTheParticles()
        {
            using var solver = Solver(Down);
            solver.Initialize(Cooked(new[] { Vector3.zero }, new[] { 1f }), FreeMotion());
            Run(solver, new[] { float3.zero }, 1);

            solver.Initialize(Cooked(new[] { Vector3.zero, Vector3.up }, new[] { 1f, 1f }), FreeMotion());

            Assert.That(solver.ParticleCount, Is.EqualTo(2));
            using var destination = new NativeArray<float3>(2, Allocator.TempJob);
            Assert.That(solver.TryCopyPositions(destination), Is.False);
        }

        private static float3 SlideAlongFloor(float friction)
        {
            // 大きな球の上に置いた粒子を、目標を横へ動かして揺れ幅で引きずる。
            // 揺れ幅で横へ引くと球の丸みで表面から浮くので、強い重力で毎サブステップ球へめり込ませ、摩擦が必ずかかるようにする。
            var collision = new ClothCollisionSpec { Thickness = 0f, Friction = friction };
            var motion = FreeMotion();
            motion.MaxDistance = 0.05f;
            using var solver = Solver(new float3(0f, -1000f, 0f), collision);
            solver.Initialize(Cooked(new[] { Vector3.zero }, new[] { 1f }), motion);
            var floor = ClothColliderShape.Sphere(new float3(0f, -100f, 0f), 100f);
            Run(solver, new[] { float3.zero }, 1, new[] { floor });

            var pushed = new float3(0.3f, 0f, 0f);
            Run(solver, new[] { pushed }, 1, new[] { floor });
            return Positions(solver)[0];
        }

        private static float FoldedHinge(bool lightweight)
        {
            var positions = new[]
            {
                new Vector3(0f, 0f, 0f),
                new Vector3(1f, 0f, 0f),
                new Vector3(0.5f, 1f, 0f),
                new Vector3(0.5f, 0f, 1f),
            };
            var motion = FreeMotion();
            motion.BendCompliance = 0f;
            motion.Damping = 0.5f;
            using var solver = Solver(float3.zero, null, lightweight);
            solver.Initialize(
                Cooked(positions, new[] { 0f, 0f, 1f, 1f }, null, new[] { new ClothBendConstraint(0, 1, 2, 3, 0f) }),
                motion);

            var targets = new float3[positions.Length];
            for (var i = 0; i < positions.Length; i++)
            {
                targets[i] = positions[i];
            }

            Run(solver, targets, 10);
            var p = Positions(solver);
            return ClothDihedral.Angle(p[0], p[1], p[2], p[3]);
        }

        private static float3[] SimulateGrid(int frames)
        {
            var cooked = Grid(6, 6, 0.1f);
            using var solver = Solver(Down, new ClothCollisionSpec());
            solver.Initialize(cooked, new ClothMotionSpec());
            var targets = Targets(cooked);
            var sphere = new[] { ClothColliderShape.Sphere(new float3(0.25f, -0.45f, 0.05f), 0.15f) };
            for (var frame = 0; frame < frames; frame++)
            {
                solver.SetWorldTransform(float4x4.RotateY(0.01f * frame));
                Run(solver, targets, 1, sphere);
            }

            return Positions(solver);
        }

        // 上の行を固定した縦向きの格子。辺に伸び拘束、四角の対角線を挟む三角形の組に曲げ拘束を張る。
        private static ClothCookedData Grid(int columns, int rows, float spacing)
        {
            var positions = new Vector3[columns * rows];
            var pins = new float[positions.Length];
            for (var row = 0; row < rows; row++)
            {
                for (var column = 0; column < columns; column++)
                {
                    var i = row * columns + column;
                    positions[i] = new Vector3(column * spacing, -row * spacing, 0f);
                    pins[i] = row == 0 ? 0f : 1f;
                }
            }

            var stretch = new List<ClothStretchConstraint>();
            var bend = new List<ClothBendConstraint>();
            for (var row = 0; row < rows; row++)
            {
                for (var column = 0; column < columns; column++)
                {
                    var i = row * columns + column;
                    if (column + 1 < columns)
                    {
                        stretch.Add(new ClothStretchConstraint(i, i + 1, spacing));
                    }

                    if (row + 1 < rows)
                    {
                        stretch.Add(new ClothStretchConstraint(i, i + columns, spacing));
                    }

                    if (column + 1 < columns && row + 1 < rows)
                    {
                        var a = i;
                        var b = i + columns + 1;
                        var c = i + 1;
                        var d = i + columns;
                        var rest = ClothDihedral.Angle(positions[a], positions[b], positions[c], positions[d]);
                        bend.Add(new ClothBendConstraint(a, b, c, d, rest));
                    }
                }
            }

            return Cooked(positions, pins, stretch.ToArray(), bend.ToArray());
        }

        private static float3[] Targets(ClothCookedData cooked)
        {
            var targets = new float3[cooked.ParticleCount];
            for (var i = 0; i < targets.Length; i++)
            {
                targets[i] = cooked.ParticlePositions[i];
            }

            return targets;
        }

        private static ClothCookedData Cooked(
            Vector3[] positions,
            float[] pins,
            ClothStretchConstraint[] stretch = null,
            ClothBendConstraint[] bend = null)
        {
            return new ClothCookedData(
                "test",
                positions.Length,
                positions,
                new BoneWeight[positions.Length],
                pins,
                stretch ?? Array.Empty<ClothStretchConstraint>(),
                bend ?? Array.Empty<ClothBendConstraint>(),
                Array.Empty<int>(),
                Array.Empty<ClothVertexBinding>());
        }

        // 形状の拘束と揺れ幅を事実上切り、調べたい力だけが効くようにする。
        private static ClothMotionSpec FreeMotion()
        {
            return new ClothMotionSpec
            {
                ShapeCompliance = 1e6f,
                MaxDistance = 100f,
                Damping = 0f,
            };
        }

        private static ClothMotionSpec SingleSubstepMotion()
        {
            var motion = FreeMotion();
            motion.Substeps = 1;
            motion.Iterations = 1;
            return motion;
        }

        private static ClothCpuSolver Solver(float3 gravity, ClothCollisionSpec collision = null, bool lightweight = false)
        {
            return new ClothCpuSolver(collision, lightweight) { Gravity = gravity };
        }

        private static void Run(ClothCpuSolver solver, float3[] targets, int frames, ClothColliderShape[] colliders = null)
        {
            using var t = new NativeArray<float3>(targets, Allocator.TempJob);
            using var c = new NativeArray<ClothColliderShape>(colliders ?? Array.Empty<ClothColliderShape>(), Allocator.TempJob);
            for (var frame = 0; frame < frames; frame++)
            {
                solver.Step(Frame, t, c);
            }
        }

        private static float3[] Positions(ClothCpuSolver solver)
        {
            using var destination = new NativeArray<float3>(solver.ParticleCount, Allocator.TempJob);
            Assert.That(solver.TryCopyPositions(destination), Is.True);
            return destination.ToArray();
        }
    }
}
