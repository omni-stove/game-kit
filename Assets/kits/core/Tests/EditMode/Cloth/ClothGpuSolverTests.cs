using System;
using System.Collections.Generic;
using NUnit.Framework;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace GameKit.Cloth.Tests
{
    public sealed class ClothGpuSolverTests
    {
        private const float Frame = 1f / 60f;
        private const int Columns = ClothTestMeshes.DefaultPlaneColumns;

        // GPU の sqrt や atan2 は Burst と最後の桁がずれ、それが毎サブステップ積み重なるので、1 mm までの差を許す。
        private const float MatchTolerance = 1e-3f;
        private const float OutputTolerance = 1e-4f;
        private static readonly float3 Down = new float3(0f, -9.81f, 0f);

        private readonly List<IDisposable> _disposables = new List<IDisposable>();
        private readonly List<UnityEngine.Object> _created = new List<UnityEngine.Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var disposable in _disposables)
            {
                disposable.Dispose();
            }

            // ClothTestRig は自分のメッシュを壊すので、既に壊れたものは飛ばす。
            foreach (var created in _created)
            {
                if (created != null)
                {
                    UnityEngine.Object.DestroyImmediate(created);
                }
            }

            _disposables.Clear();
            _created.Clear();
        }

        [Test]
        public void TryCreateFailsOnlyWithoutComputeShaders()
        {
            var created = ClothGpuSolver.TryCreate(new ClothCollisionSpec(), false, null, out var solver, out var availability);
            if (solver != null)
            {
                _disposables.Add(solver);
            }

            if (!SystemInfo.supportsComputeShaders)
            {
                Assert.That(created, Is.False);
                Assert.That(solver, Is.Null);
                Assert.That(availability, Is.EqualTo(ClothGpuAvailability.NoComputeShaders));
                Assert.That(ClothGpuSolver.CheckAvailability(), Is.EqualTo(ClothGpuAvailability.NoComputeShaders));
                return;
            }

            Assert.That(created, Is.EqualTo(availability == ClothGpuAvailability.Available));
            Assert.That(availability, Is.Not.EqualTo(ClothGpuAvailability.ShaderMissing));
        }

        [Test]
        public void TheKitShadersLoadFromResourcesUnlessReplaced()
        {
            var shaders = new ClothGpuShaders();

            Assert.That(shaders.ResolveSkinning(), Is.Not.Null);
            Assert.That(shaders.ResolveSimulation(), Is.Not.Null);
            Assert.That(shaders.ResolveFollow(), Is.Not.Null);

            var replaced = new ClothGpuShaders { Simulation = shaders.ResolveFollow() };
            Assert.That(replaced.ResolveSimulation(), Is.SameAs(shaders.ResolveFollow()));
        }

        [Test]
        public void AFreeParticleFallsLikeTheCpuSolver()
        {
            var cooked = Cooked(new[] { Vector3.zero }, new[] { 1f });
            var motion = new ClothMotionSpec { ShapeCompliance = 1e6f, MaxDistance = 100f, Damping = 0f };
            var (cpu, gpu) = Pair(new ClothCollisionSpec(), false);
            cpu.Initialize(cooked, motion);
            gpu.Initialize(cooked, motion);

            for (var frame = 0; frame < 30; frame++)
            {
                Step(cpu, gpu, new[] { float3.zero }, Array.Empty<ClothColliderShape>());
            }

            AssertSamePositions(cpu, gpu, 1e-5f);
        }

        [Test]
        public void APushOutOfASphereMatchesTheCpuSolver()
        {
            var cooked = Cooked(new[] { Vector3.zero, new Vector3(0.3f, 0f, 0f) }, new[] { 1f, 1f });
            var motion = new ClothMotionSpec { ShapeCompliance = 1e6f, MaxDistance = 100f, Damping = 0f, Substeps = 1, Iterations = 1 };
            var (cpu, gpu) = Pair(new ClothCollisionSpec { Thickness = 0.01f, Friction = 0.5f }, false);
            cpu.Gravity = float3.zero;
            gpu.Gravity = float3.zero;
            cpu.Initialize(cooked, motion);
            gpu.Initialize(cooked, motion);
            var colliders = new[]
            {
                ClothColliderShape.Sphere(float3.zero, 0.1f),
                ClothColliderShape.Capsule(new float3(0.3f, -1f, 0f), new float3(0.3f, 1f, 0f), 0.1f),
            };

            Step(cpu, gpu, new[] { new float3(0f, 0.05f, 0f), new float3(0.35f, 0.2f, 0f) }, colliders);

            AssertSamePositions(cpu, gpu, 1e-5f);
            Assert.That(Positions(gpu)[0].y, Is.EqualTo(0.11f).Within(1e-5f));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ACookedPlaneMatchesTheCpuSolverStepForStep(bool lightweight)
        {
            var mesh = Track(ClothTestMeshes.CreatePlane());
            var cooked = InColorOrder(CookPinnedPlane(mesh));
            var motion = new ClothMotionSpec();
            var (cpu, gpu) = Pair(new ClothCollisionSpec(), lightweight);
            cpu.Initialize(cooked, motion);
            gpu.Initialize(cooked, motion);
            var targets = Targets(cooked);
            var sphere = new[] { ClothColliderShape.Sphere(new float3(0.1f, -0.6f, 0.05f), 0.15f) };

            for (var frame = 0; frame < 60; frame++)
            {
                var world = float4x4.RotateY(0.01f * frame);
                cpu.SetWorldTransform(world);
                gpu.SetWorldTransform(world);
                Step(cpu, gpu, targets, sphere);
            }

            AssertSamePositions(cpu, gpu, MatchTolerance);
        }

        [Test]
        public void SkinningOnTheGpuMatchesTargetsSkinnedOnTheCpu()
        {
            var mesh = Track(ClothTestMeshes.CreatePlane());
            var rig = ClothTestMeshes.CreateRig(mesh);
            _disposables.Add(rig);
            var cooked = InColorOrder(CookPinnedPlane(mesh));
            var motion = new ClothMotionSpec();
            var (cpu, gpu) = Pair(new ClothCollisionSpec(), false);
            cpu.Initialize(cooked, motion);
            gpu.Initialize(cooked, motion);
            Assert.That(gpu.BoneCount, Is.EqualTo(ClothTestMeshes.BoneCount));
            var bindposes = mesh.bindposes;

            for (var frame = 0; frame < 30; frame++)
            {
                rig.Bones[1].localRotation = Quaternion.Euler(0f, 0f, 30f * Mathf.Sin(frame * 0.2f));
                var skin = new float4x4[rig.Bones.Length];
                for (var b = 0; b < skin.Length; b++)
                {
                    skin[b] = rig.Bones[b].localToWorldMatrix * bindposes[b];
                }

                // using var で受けた NativeArray にはインデクサーで書けない (CS1654) ので、配列を埋めてから作る。
                using var matrices = new NativeArray<float4x4>(skin, Allocator.TempJob);

                using var targets = new NativeArray<float3>(SkinOnCpu(cooked, matrices), Allocator.TempJob);
                using var colliders = new NativeArray<ClothColliderShape>(0, Allocator.TempJob);
                cpu.Step(Frame, targets, colliders);
                gpu.StepSkinned(Frame, matrices, colliders);
            }

            AssertSamePositions(cpu, gpu, MatchTolerance);
        }

        [Test]
        public void TheMeshVerticesFollowTheParticlesInMeshSpaceWithRebuiltNormals()
        {
            var mesh = Track(ClothTestMeshes.CreatePlane());
            var cooked = CookPinnedPlane(mesh);
            var gpu = CreateOrIgnore(new ClothCollisionSpec(), false);
            gpu.Gravity = Down;
            gpu.Initialize(cooked, new ClothMotionSpec());
            gpu.AttachMesh(mesh);
            Assert.That(gpu.HasMeshOutput, Is.True);

            // 目標をメッシュの手前へずらし、書いた頂点が元の頂点バッファの中身と見分けられるようにする。
            var shift = new float3(0f, 0f, 0.05f);
            var world = math.mul(float4x4.Translate(new float3(1f, 2f, 3f)), float4x4.RotateY(0.3f));
            gpu.SetWorldTransform(world);
            var targets = new float3[cooked.ParticleCount];
            for (var i = 0; i < targets.Length; i++)
            {
                targets[i] = math.transform(world, (float3)cooked.ParticlePositions[i] + shift);
            }

            using (var t = new NativeArray<float3>(targets, Allocator.TempJob))
            {
                for (var frame = 0; frame < 10; frame++)
                {
                    gpu.Step(Frame, t, default);
                }
            }

            var particles = Positions(gpu);
            var toLocal = math.inverse(world);
            var vertices = ReadAttribute(mesh, VertexAttribute.Position);
            var normals = ReadAttribute(mesh, VertexAttribute.Normal);
            var moved = false;
            for (var i = 0; i < cooked.BoundVertices.Count; i++)
            {
                var vertex = cooked.BoundVertices[i];
                var expected = math.transform(toLocal, particles[cooked.VertexBindings[i].ParticleA]);
                Assert.That(math.distance((float3)vertices[vertex], expected), Is.LessThan(OutputTolerance), $"vertex {vertex}");
                Assert.That(normals[vertex].magnitude, Is.EqualTo(1f).Within(1e-3f), $"vertex {vertex}");

                // 平面は重力の向きに垂れるだけで面の外へ曲がらないので、法線は元の -z のまま。
                Assert.That(normals[vertex].z, Is.LessThan(-0.99f), $"vertex {vertex}");
                moved |= math.distance((float3)vertices[vertex], (float3)cooked.ParticlePositions[cooked.VertexBindings[i].ParticleA]) > 1e-3f;
            }

            Assert.That(moved, Is.True);
        }

        [Test]
        public void BadCallsAreRefused()
        {
            var gpu = CreateOrIgnore(new ClothCollisionSpec(), false);
            using var one = new NativeArray<float3>(1, Allocator.TempJob);
            using var noMatrices = new NativeArray<float4x4>(0, Allocator.TempJob);

            Assert.That(gpu.Kind, Is.EqualTo(ClothSolverKind.Gpu));
            Assert.Throws<InvalidOperationException>(() => gpu.Step(Frame, one, default));
            Assert.Throws<InvalidOperationException>(() => gpu.AttachMesh(Track(ClothTestMeshes.CreatePlane())));

            var mesh = Track(ClothTestMeshes.CreatePlane());
            gpu.Initialize(CookPinnedPlane(mesh), new ClothMotionSpec());
            using (var destination = new NativeArray<float3>(gpu.ParticleCount, Allocator.TempJob))
            {
                Assert.That(gpu.TryCopyPositions(destination), Is.False);
            }

            Assert.Throws<ArgumentException>(() => gpu.Step(Frame, one, default));
            Assert.Throws<ArgumentException>(() => gpu.StepSkinned(Frame, noMatrices, default));
            Assert.Throws<ArgumentOutOfRangeException>(() => gpu.Step(-Frame, one, default));
            Assert.Throws<ArgumentException>(() => gpu.AttachMesh(Track(ClothTestMeshes.CreatePlane(4, 4))));
            Assert.Throws<ArgumentNullException>(() => gpu.AttachMesh(null));

            gpu.Dispose();
            Assert.That(gpu.IsInitialized, Is.False);
            Assert.DoesNotThrow(gpu.Dispose);
            Assert.Throws<ObjectDisposedException>(() => gpu.Step(Frame, one, default));
        }

        private (ClothCpuSolver cpu, ClothGpuSolver gpu) Pair(ClothCollisionSpec collision, bool lightweight)
        {
            var gpu = CreateOrIgnore(collision, lightweight);
            gpu.Gravity = Down;
            var cpu = new ClothCpuSolver(collision, lightweight) { Gravity = Down };
            _disposables.Add(cpu);
            return (cpu, gpu);
        }

        private ClothGpuSolver CreateOrIgnore(ClothCollisionSpec collision, bool lightweight)
        {
            if (!ClothGpuSolver.TryCreate(collision, lightweight, null, out var solver, out var availability))
            {
                Assert.Ignore($"the GPU cloth solver is unavailable here: {availability}");
            }

            _disposables.Add(solver);
            return solver;
        }

        private T Track<T>(T created)
            where T : UnityEngine.Object
        {
            _created.Add(created);
            return created;
        }

        private static void Step(ClothCpuSolver cpu, ClothGpuSolver gpu, float3[] targets, ClothColliderShape[] colliders)
        {
            using var t = new NativeArray<float3>(targets, Allocator.TempJob);
            using var c = new NativeArray<ClothColliderShape>(colliders, Allocator.TempJob);
            cpu.Step(Frame, t, c);
            gpu.Step(Frame, t, c);
        }

        private static void AssertSamePositions(IClothSolver cpu, IClothSolver gpu, float tolerance)
        {
            var expected = Positions(cpu);
            var actual = Positions(gpu);
            Assert.That(actual.Length, Is.EqualTo(expected.Length));
            for (var i = 0; i < expected.Length; i++)
            {
                Assert.That(math.all(math.isfinite(actual[i])), Is.True, $"particle {i}");
                Assert.That(math.distance(actual[i], expected[i]), Is.LessThan(tolerance), $"particle {i}: cpu {expected[i]} gpu {actual[i]}");
            }
        }

        private static float3[] Positions(IClothSolver solver)
        {
            using var destination = new NativeArray<float3>(solver.ParticleCount, Allocator.TempJob);
            Assert.That(solver.TryCopyPositions(destination), Is.True);
            return destination.ToArray();
        }

        private static float3[] SkinOnCpu(ClothCookedData cooked, NativeArray<float4x4> matrices)
        {
            var targets = new float3[cooked.ParticleCount];
            for (var i = 0; i < targets.Length; i++)
            {
                var rest = (float3)cooked.ParticlePositions[i];
                var w = cooked.ParticleSkinWeights[i];
                var p = w.weight0 * math.transform(matrices[w.boneIndex0], rest);
                p += w.weight1 * math.transform(matrices[w.boneIndex1], rest);
                p += w.weight2 * math.transform(matrices[w.boneIndex2], rest);
                p += w.weight3 * math.transform(matrices[w.boneIndex3], rest);
                targets[i] = p;
            }

            return targets;
        }

        private static Vector3[] ReadAttribute(Mesh mesh, VertexAttribute attribute)
        {
            var stream = mesh.GetVertexAttributeStream(attribute);
            var stride = mesh.GetVertexBufferStride(stream) / sizeof(float);
            var offset = mesh.GetVertexAttributeOffset(attribute) / sizeof(float);
            using var buffer = mesh.GetVertexBuffer(stream);
            var data = new float[buffer.count * buffer.stride / sizeof(float)];
            buffer.GetData(data);
            var values = new Vector3[mesh.vertexCount];
            for (var v = 0; v < values.Length; v++)
            {
                var at = v * stride + offset;
                values[v] = new Vector3(data[at], data[at + 1], data[at + 2]);
            }

            return values;
        }

        // CPU 版は拘束を並びの順に解き、GPU 版は色の順に解く。色の順に並べ直した拘束を両方に渡すと、解く順がそろう。
        private static ClothCookedData InColorOrder(ClothCookedData cooked)
        {
            var stretch = ClothConstraintColoring.Reorder(
                cooked.StretchConstraints,
                ClothConstraintColoring.Color(cooked.StretchConstraints, cooked.ParticleCount));
            var bend = ClothConstraintColoring.Reorder(
                cooked.BendConstraints,
                ClothConstraintColoring.Color(cooked.BendConstraints, cooked.ParticleCount));
            return new ClothCookedData(
                cooked.PartId,
                cooked.SourceVertexCount,
                ToArray(cooked.ParticlePositions),
                ToArray(cooked.ParticleSkinWeights),
                ToArray(cooked.ParticlePinWeights),
                stretch,
                bend,
                ToArray(cooked.BoundVertices),
                ToArray(cooked.VertexBindings));
        }

        private static ClothCookedData CookPinnedPlane(Mesh mesh)
        {
            var part = new ClothPart("plane");
            var pins = new float[mesh.vertexCount];
            for (var vertex = 0; vertex < pins.Length; vertex++)
            {
                pins[vertex] = vertex / (Columns + 1) == 0 ? ClothPart.FixedWeight : ClothPart.FreeWeight;
            }

            part.SetPinWeights(pins);
            return ClothCooker.CookPart(mesh, part, ClothNoReducer.Instance);
        }

        private static ClothCookedData Cooked(Vector3[] positions, float[] pins)
        {
            return new ClothCookedData(
                "test",
                positions.Length,
                positions,
                new BoneWeight[positions.Length],
                pins,
                Array.Empty<ClothStretchConstraint>(),
                Array.Empty<ClothBendConstraint>(),
                Array.Empty<int>(),
                Array.Empty<ClothVertexBinding>());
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

        private static T[] ToArray<T>(IReadOnlyList<T> list)
        {
            var array = new T[list.Count];
            for (var i = 0; i < array.Length; i++)
            {
                array[i] = list[i];
            }

            return array;
        }
    }
}
