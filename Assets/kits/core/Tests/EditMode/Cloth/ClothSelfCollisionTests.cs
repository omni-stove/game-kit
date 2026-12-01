using System;
using System.Collections.Generic;
using NUnit.Framework;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;

namespace GameKit.Cloth.Tests
{
    public sealed class ClothSelfCollisionTests
    {
        private const float Frame = 1f / 60f;
        private const float Thickness = 0.01f;
        private const float Spacing = 0.05f;
        private const float Gap = 0.05f;
        private const int Size = 6;
        private const int Frames = 60;
        private const int Iterations = 4;

        // 接触は押し出しを平均して解くので、重力で沈む分が 1 サブステップぶん残る。厚みの 1 割までの食い込みを許す。
        private const float SettleTolerance = 0.1f * Thickness;

        // 落ちきった上の層は厚みの所に乗る。層の間 (Gap) の半分より下にいれば落ちたと見なす。
        private const float LandedHeight = Gap * 0.5f;

        // GPU の sqrt と割り算は Burst と最後の桁がずれ、接触が始まるサブステップが 1 つずれると差が残るので、厚みの 2 割までを許す。
        private const float GpuMatchTolerance = 0.2f * Thickness;

        // 下の層の頂点は上の層の粒子から (0.3, 0.6) 間隔ずらし、上の粒子が下の三角形の辺ではなく面の内側の上に来るようにする。
        private static readonly float2 LowerShift = new float2(-0.3f, -0.6f) * Spacing;

        private static readonly float3 Down = new float3(0f, -9.81f, 0f);

        private readonly List<IDisposable> _disposables = new List<IDisposable>();

        [TearDown]
        public void TearDown()
        {
            foreach (var disposable in _disposables)
            {
                disposable.Dispose();
            }

            _disposables.Clear();
        }

        [Test]
        public void TheRestThicknessIsTheWorldThicknessDividedByTheTransformScale()
        {
            var halved = float4x4.Scale(0.5f);

            Assert.AreEqual(2f * Thickness, ClothSelfCollisionMath.LocalThickness(Thickness, halved), 1e-6f);
            Assert.AreEqual(Thickness, ClothSelfCollisionMath.LocalThickness(Thickness, float4x4.identity), 1e-6f);
        }

        [Test]
        public void AStackedLayerDroppedOnTheFixedLayerStaysAThicknessAwayFromEveryOtherTriangle()
        {
            var cooked = StackedLayers();
            var solver = Cpu(SelfColliding(), false);
            solver.Initialize(cooked, Motion());
            Assert.That(solver.SolvesSelfCollision, Is.True);

            Run(solver, Targets(cooked), Frames);

            var positions = Positions(solver);
            var closest = ClosestToAnotherTriangle(positions, cooked, out var particle);
            Assert.That(closest, Is.GreaterThanOrEqualTo(Thickness - SettleTolerance), $"particle {particle} at {positions[particle]}");
            Assert.That(MeanUpperHeight(positions), Is.LessThan(LandedHeight), "the upper layer fell onto the lower one");
            Assert.That(solver.SelfContactCount, Is.GreaterThan(0));
        }

        [Test]
        public void WithoutSelfCollisionTheUpperLayerFallsThrough()
        {
            var cooked = StackedLayers();
            var solver = Cpu(new ClothCollisionSpec { Thickness = Thickness }, false);
            solver.Initialize(cooked, Motion());
            Assert.That(solver.SolvesSelfCollision, Is.False);

            Run(solver, Targets(cooked), Frames);

            Assert.That(MeanUpperHeight(Positions(solver)), Is.LessThan(-Gap));
        }

        [Test]
        public void LightweightModeDoesNothingForSelfCollision()
        {
            var cooked = StackedLayers();
            var light = Cpu(SelfColliding(), true);
            var off = Cpu(new ClothCollisionSpec { Thickness = Thickness }, true);
            light.Initialize(cooked, Motion());
            off.Initialize(cooked, Motion());

            Run(light, Targets(cooked), Frames);
            Run(off, Targets(cooked), Frames);

            Assert.That(light.SolvesSelfCollision, Is.False);
            Assert.That(light.SelfContactCount, Is.EqualTo(0));
            Assert.That(Positions(light), Is.EqualTo(Positions(off)));
        }

        [Test]
        public void ClothCookedWithoutTrianglesDoesNotCollideWithItself()
        {
            var cooked = WithoutTriangles(StackedLayers());
            var solver = Cpu(SelfColliding(), false);
            solver.Initialize(cooked, Motion());

            Assert.That(solver.SolvesSelfCollision, Is.False);
        }

        [Test]
        public void TheSameInputGivesTheSamePositionsEveryRun()
        {
            var cooked = StackedLayers();
            var first = Cpu(SelfColliding(), false);
            var second = Cpu(SelfColliding(), false);
            first.Initialize(cooked, Motion());
            second.Initialize(cooked, Motion());

            Run(first, Targets(cooked), Frames);
            Run(second, Targets(cooked), Frames);

            Assert.That(Positions(second), Is.EqualTo(Positions(first)));
        }

        [Test]
        public void AnotherClothIsHitAsASurfaceThatDoesNotMove()
        {
            var lower = Layer(Size + 1, LowerShift, 0f, ClothPart.FixedWeight, "lower");
            var upper = Layer(Size, float2.zero, Gap, ClothPart.FreeWeight, "upper");
            var solver = Cpu(SelfColliding(), false);
            solver.Initialize(upper, Motion());
            Share(solver, lower);

            Run(solver, Targets(upper), Frames);

            var positions = Positions(solver);
            var lowerPositions = Targets(lower);
            var closest = float.MaxValue;
            for (var p = 0; p < positions.Length; p++)
            {
                closest = math.min(closest, ClosestTriangleDistance(positions[p], lowerPositions, lower.ParticleTriangles));
            }

            Assert.That(closest, Is.GreaterThanOrEqualTo(Thickness - SettleTolerance));
            Assert.That(Mean(positions).y, Is.LessThan(LandedHeight), "the upper cloth fell onto the lower one");
        }

        [Test]
        public void AnotherClothIsIgnoredOutsideSelfCollision()
        {
            var lower = Layer(Size + 1, LowerShift, 0f, ClothPart.FixedWeight, "lower");
            var upper = Layer(Size, float2.zero, Gap, ClothPart.FreeWeight, "upper");
            var solver = Cpu(new ClothCollisionSpec { Thickness = Thickness }, false);
            solver.Initialize(upper, Motion());
            Share(solver, lower);

            Run(solver, Targets(upper), Frames);

            Assert.That(Mean(Positions(solver)).y, Is.LessThan(-Gap));
        }

        [Test]
        public void OtherClothPositionsOfTheWrongLengthAreRefused()
        {
            var lower = Layer(Size + 1, LowerShift, 0f, ClothPart.FixedWeight, "lower");
            var solver = Cpu(SelfColliding(), false);
            solver.Initialize(Layer(Size, float2.zero, Gap, ClothPart.FreeWeight, "upper"), Motion());
            using var rest = new NativeArray<float3>(Targets(lower), Allocator.TempJob);
            using var triangles = new NativeArray<int3>(Triangles(lower), Allocator.TempJob);
            using var wrong = new NativeArray<float3>(1, Allocator.TempJob);
            using var outside = new NativeArray<int3>(new[] { new int3(0, 1, rest.Length) }, Allocator.TempJob);

            solver.SetOtherCloths(rest, triangles);

            Assert.Throws<ArgumentException>(() => solver.SetOtherClothPositions(wrong));
            Assert.Throws<ArgumentException>(() => solver.SetOtherCloths(rest, outside));
        }

        [Test]
        public void TheBvhFindsEveryOverlappingBoxLikeABruteForceSearch()
        {
            var random = new Unity.Mathematics.Random(7u);
            const int count = 300;
            var mins = new float3[count];
            var maxs = new float3[count];
            for (var i = 0; i < count; i++)
            {
                var center = random.NextFloat3(new float3(-1f), new float3(1f));
                var extent = random.NextFloat3(new float3(0.01f), new float3(0.1f));
                mins[i] = center - extent;
                maxs[i] = center + extent;
            }

            // 同じ中心の箱が重なっても木が作れるよう、最後の 2 つを前の箱と同じにする。
            mins[count - 1] = mins[0];
            maxs[count - 1] = maxs[0];
            mins[count - 2] = mins[0];
            maxs[count - 2] = maxs[0];

            // using var で受けた NativeArray にはインデクサーで書けない (CS1654) ので、配列を埋めてから作る。
            using var min = new NativeArray<float3>(mins, Allocator.TempJob);
            using var max = new NativeArray<float3>(maxs, Allocator.TempJob);

            var bvh = ClothSelfCollisionBvh.Create(Allocator.TempJob);
            var hits = new NativeList<int>(Allocator.TempJob);
            try
            {
                bvh.Build(min, max);
                for (var q = 0; q < count; q++)
                {
                    bvh.Query(min[q], max[q], ref hits);
                    var found = new SortedSet<int>();
                    foreach (var hit in hits)
                    {
                        Assert.That(found.Add(hit), Is.True, $"query {q} found {hit} twice");
                    }

                    var expected = new SortedSet<int>();
                    for (var i = 0; i < count; i++)
                    {
                        if (math.all(max[i] >= min[q]) && math.all(min[i] <= max[q]))
                        {
                            expected.Add(i);
                        }
                    }

                    Assert.That(found, Is.EqualTo(expected), $"query {q}");
                }
            }
            finally
            {
                bvh.Dispose();
                hits.Dispose();
            }
        }

        [Test]
        public void TheBvhOfOneBoxIsItsOwnRoot()
        {
            using var min = new NativeArray<float3>(new[] { float3.zero }, Allocator.TempJob);
            using var max = new NativeArray<float3>(new[] { new float3(1f) }, Allocator.TempJob);
            var bvh = ClothSelfCollisionBvh.Create(Allocator.TempJob);
            var hits = new NativeList<int>(Allocator.TempJob);
            try
            {
                bvh.Build(min, max);
                bvh.Query(new float3(0.5f), new float3(2f), ref hits);
                Assert.That(hits.Length, Is.EqualTo(1));
                Assert.That(hits[0], Is.EqualTo(0));

                bvh.Query(new float3(2f), new float3(3f), ref hits);
                Assert.That(hits.Length, Is.EqualTo(0));
            }
            finally
            {
                bvh.Dispose();
                hits.Dispose();
            }
        }

        [Test]
        public void TheGpuSolverMatchesTheCpuSolverOnTheStackedLayers()
        {
            var cooked = StackedLayers();
            var gpu = GpuOrIgnore(SelfColliding());
            var cpu = Cpu(SelfColliding(), false);
            cpu.Initialize(cooked, Motion());
            gpu.Initialize(cooked, Motion());
            Assert.That(gpu.SolvesSelfCollision, Is.True);

            using (var targets = new NativeArray<float3>(Targets(cooked), Allocator.TempJob))
            {
                for (var frame = 0; frame < Frames; frame++)
                {
                    cpu.Step(Frame, targets, default);
                    gpu.Step(Frame, targets, default);
                }
            }

            AssertSamePositions(Positions(cpu), Positions(gpu));
        }

        [Test]
        public void TheGpuSolverMatchesTheCpuSolverAgainstAnotherCloth()
        {
            var lower = Layer(Size + 1, LowerShift, 0f, ClothPart.FixedWeight, "lower");
            var upper = Layer(Size, float2.zero, Gap, ClothPart.FreeWeight, "upper");
            var gpu = GpuOrIgnore(SelfColliding());
            var cpu = Cpu(SelfColliding(), false);
            cpu.Initialize(upper, Motion());
            gpu.Initialize(upper, Motion());
            Share(cpu, lower);
            Share(gpu, lower);

            using (var targets = new NativeArray<float3>(Targets(upper), Allocator.TempJob))
            {
                for (var frame = 0; frame < Frames; frame++)
                {
                    cpu.Step(Frame, targets, default);
                    gpu.Step(Frame, targets, default);
                }
            }

            AssertSamePositions(Positions(cpu), Positions(gpu));
        }

        [Test]
        public void TheGpuSolverInLightweightModeSolvesNoSelfCollision()
        {
            if (!ClothGpuSolver.TryCreate(SelfColliding(), true, null, out var gpu, out var availability))
            {
                Assert.Ignore($"the GPU cloth solver is unavailable here: {availability}");
            }

            _disposables.Add(gpu);
            gpu.Initialize(StackedLayers(), Motion());

            Assert.That(gpu.SolvesSelfCollision, Is.False);
        }

        [Test]
        public void TheGpuWorkIsNamedForTheProfiler()
        {
            Assert.That(ClothGpuSolver.ProfilerSampleName, Is.EqualTo("ClothGpuSolver"));
            Assert.That(ClothSelfCollisionGpu.ProfilerSampleName, Is.EqualTo("ClothSelfCollision"));
        }

        private ClothCpuSolver Cpu(ClothCollisionSpec collision, bool lightweight)
        {
            var solver = new ClothCpuSolver(collision, lightweight) { Gravity = Down };
            _disposables.Add(solver);
            return solver;
        }

        private ClothGpuSolver GpuOrIgnore(ClothCollisionSpec collision)
        {
            if (!ClothGpuSolver.TryCreate(collision, false, null, out var solver, out var availability))
            {
                Assert.Ignore($"the GPU cloth solver is unavailable here: {availability}");
            }

            solver.Gravity = Down;
            _disposables.Add(solver);
            return solver;
        }

        private static ClothCollisionSpec SelfColliding()
        {
            return new ClothCollisionSpec { Thickness = Thickness, SelfCollision = true };
        }

        // 形と揺れ幅の拘束を事実上切り、重力と布どうしの接触だけで動くようにする。
        private static ClothMotionSpec Motion()
        {
            return new ClothMotionSpec
            {
                ShapeCompliance = 1e6f,
                MaxDistance = 100f,
                Iterations = Iterations,
            };
        }

        private static void Share(IClothSolver solver, ClothCookedData other)
        {
            using var rest = new NativeArray<float3>(Targets(other), Allocator.TempJob);
            using var triangles = new NativeArray<int3>(Triangles(other), Allocator.TempJob);
            solver.SetOtherCloths(rest, triangles);
            solver.SetOtherClothPositions(rest);
        }

        // 下の層 (固定、Size + 1 四方) の上に、Gap だけ離して上の層 (自由、Size 四方) を重ねた 1 枚の布。
        private static ClothCookedData StackedLayers()
        {
            var lower = Layer(Size + 1, LowerShift, 0f, ClothPart.FixedWeight, "lower");
            var upper = Layer(Size, float2.zero, Gap, ClothPart.FreeWeight, "upper");
            var offset = lower.ParticleCount;
            var positions = new List<Vector3>(lower.ParticlePositions);
            positions.AddRange(upper.ParticlePositions);
            var pins = new List<float>(lower.ParticlePinWeights);
            pins.AddRange(upper.ParticlePinWeights);
            var stretch = new List<ClothStretchConstraint>(lower.StretchConstraints);
            foreach (var c in upper.StretchConstraints)
            {
                stretch.Add(new ClothStretchConstraint(c.ParticleA + offset, c.ParticleB + offset, c.RestLength));
            }

            var bend = new List<ClothBendConstraint>(lower.BendConstraints);
            foreach (var c in upper.BendConstraints)
            {
                bend.Add(new ClothBendConstraint(c.ParticleA + offset, c.ParticleB + offset, c.ParticleC + offset, c.ParticleD + offset, c.RestAngle));
            }

            var triangles = new List<int>(lower.ParticleTriangles);
            foreach (var index in upper.ParticleTriangles)
            {
                triangles.Add(index + offset);
            }

            return Cooked("stacked", positions.ToArray(), pins.ToArray(), stretch, bend, triangles.ToArray());
        }

        // CPU 版は拘束を並びの順に解き、GPU 版は色の順に解く。色の順に並べ直した拘束を両方に渡すと、解く順がそろう。
        private static ClothCookedData Cooked(
            string id,
            Vector3[] positions,
            float[] pins,
            IReadOnlyList<ClothStretchConstraint> stretch,
            IReadOnlyList<ClothBendConstraint> bend,
            int[] triangles)
        {
            return new ClothCookedData(
                id,
                positions.Length,
                positions,
                new BoneWeight[positions.Length],
                pins,
                ClothConstraintColoring.Reorder(stretch, ClothConstraintColoring.Color(stretch, positions.Length)),
                ClothConstraintColoring.Reorder(bend, ClothConstraintColoring.Color(bend, positions.Length)),
                Array.Empty<int>(),
                Array.Empty<ClothVertexBinding>(),
                triangles);
        }

        private static ClothCookedData Layer(int size, float2 shift, float height, float pin, string id)
        {
            var positions = new Vector3[size * size];
            var pins = new float[positions.Length];
            for (var row = 0; row < size; row++)
            {
                for (var column = 0; column < size; column++)
                {
                    positions[row * size + column] = new Vector3(column * Spacing + shift.x, height, row * Spacing + shift.y);
                    pins[row * size + column] = pin;
                }
            }

            var triangles = new List<int>();
            for (var row = 0; row + 1 < size; row++)
            {
                for (var column = 0; column + 1 < size; column++)
                {
                    var a = row * size + column;
                    var b = a + 1;
                    var c = a + size;
                    var d = c + 1;
                    triangles.AddRange(new[] { a, b, d, a, d, c });
                }
            }

            var sources = new int[positions.Length];
            var isFixed = new bool[positions.Length];
            for (var i = 0; i < sources.Length; i++)
            {
                sources[i] = i;
                isFixed[i] = pin <= ClothPart.FixedWeight;
            }

            var constraints = ClothConstraintBuilder.Build(new ClothParticleMesh(positions, triangles, sources), isFixed);
            return Cooked(id, positions, pins, constraints.Stretch, constraints.Bend, triangles.ToArray());
        }

        private static ClothCookedData WithoutTriangles(ClothCookedData cooked)
        {
            return new ClothCookedData(
                cooked.PartId,
                cooked.SourceVertexCount,
                new List<Vector3>(cooked.ParticlePositions).ToArray(),
                new List<BoneWeight>(cooked.ParticleSkinWeights).ToArray(),
                new List<float>(cooked.ParticlePinWeights).ToArray(),
                new List<ClothStretchConstraint>(cooked.StretchConstraints).ToArray(),
                new List<ClothBendConstraint>(cooked.BendConstraints).ToArray(),
                Array.Empty<int>(),
                Array.Empty<ClothVertexBinding>());
        }

        private static void Run(IClothSolver solver, float3[] targets, int frames)
        {
            using var t = new NativeArray<float3>(targets, Allocator.TempJob);
            for (var frame = 0; frame < frames; frame++)
            {
                solver.Step(Frame, t, default);
            }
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

        private static int3[] Triangles(ClothCookedData cooked)
        {
            var triangles = new int3[cooked.TriangleCount];
            for (var t = 0; t < triangles.Length; t++)
            {
                triangles[t] = new int3(cooked.ParticleTriangles[t * 3], cooked.ParticleTriangles[t * 3 + 1], cooked.ParticleTriangles[t * 3 + 2]);
            }

            return triangles;
        }

        private static float3[] Positions(IClothSolver solver)
        {
            using var destination = new NativeArray<float3>(solver.ParticleCount, Allocator.TempJob);
            Assert.That(solver.TryCopyPositions(destination), Is.True);
            return destination.ToArray();
        }

        private static float MeanUpperHeight(float3[] positions)
        {
            var lowerCount = (Size + 1) * (Size + 1);
            var sum = 0f;
            for (var i = lowerCount; i < positions.Length; i++)
            {
                sum += positions[i].y;
            }

            return sum / (positions.Length - lowerCount);
        }

        private static float3 Mean(float3[] positions)
        {
            var sum = float3.zero;
            foreach (var p in positions)
            {
                sum += p;
            }

            return sum / positions.Length;
        }

        // 焼いた形で既に厚みより近い組はソルバーも当てないので、ここでも数えない。
        private static float ClosestToAnotherTriangle(float3[] positions, ClothCookedData cooked, out int particle)
        {
            var rest = Targets(cooked);
            var triangles = Triangles(cooked);
            var closest = float.MaxValue;
            particle = -1;
            for (var p = 0; p < positions.Length; p++)
            {
                foreach (var tri in triangles)
                {
                    if (tri.x == p || tri.y == p || tri.z == p)
                    {
                        continue;
                    }

                    if (PointTriangleDistance(rest[p], rest[tri.x], rest[tri.y], rest[tri.z]) < Thickness)
                    {
                        continue;
                    }

                    var distance = PointTriangleDistance(positions[p], positions[tri.x], positions[tri.y], positions[tri.z]);
                    if (distance < closest)
                    {
                        closest = distance;
                        particle = p;
                    }
                }
            }

            return closest;
        }

        private static float ClosestTriangleDistance(float3 p, float3[] positions, IReadOnlyList<int> triangles)
        {
            var closest = float.MaxValue;
            for (var t = 0; t < triangles.Count; t += 3)
            {
                closest = math.min(closest, PointTriangleDistance(p, positions[triangles[t]], positions[triangles[t + 1]], positions[triangles[t + 2]]));
            }

            return closest;
        }

        // ソルバーの式を使うと同じ誤りを見逃すので、三角形の面と 3 本の辺までの距離から別に求める。
        private static float PointTriangleDistance(float3 p, float3 a, float3 b, float3 c)
        {
            var normal = math.normalize(math.cross(b - a, c - a));
            var projected = p - math.dot(p - a, normal) * normal;
            var inside = math.dot(math.cross(b - a, projected - a), normal) >= 0f
                && math.dot(math.cross(c - b, projected - b), normal) >= 0f
                && math.dot(math.cross(a - c, projected - c), normal) >= 0f;
            if (inside)
            {
                return math.abs(math.dot(p - a, normal));
            }

            return math.min(SegmentDistance(p, a, b), math.min(SegmentDistance(p, b, c), SegmentDistance(p, c, a)));
        }

        private static float SegmentDistance(float3 p, float3 a, float3 b)
        {
            var ab = b - a;
            var t = math.saturate(math.dot(p - a, ab) / math.dot(ab, ab));
            return math.distance(p, a + t * ab);
        }

        private static void AssertSamePositions(float3[] expected, float3[] actual)
        {
            Assert.That(actual.Length, Is.EqualTo(expected.Length));
            for (var i = 0; i < expected.Length; i++)
            {
                Assert.That(math.all(math.isfinite(actual[i])), Is.True, $"particle {i}");
                Assert.That(math.distance(actual[i], expected[i]), Is.LessThan(GpuMatchTolerance), $"particle {i}: cpu {expected[i]} gpu {actual[i]}");
            }
        }
    }
}
