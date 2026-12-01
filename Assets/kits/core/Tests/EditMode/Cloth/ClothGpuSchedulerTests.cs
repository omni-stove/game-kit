using System;
using System.Collections.Generic;
using NUnit.Framework;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.LowLevel;
using UnityEngine.PlayerLoop;
using UnityEngine.Rendering;

namespace GameKit.Cloth.Tests
{
    public sealed class ClothGpuSchedulerTests
    {
        private const float Frame = 1f / 60f;
        private const int Columns = ClothTestMeshes.DefaultPlaneColumns;

        // 同じ命令を同じ GPU で流すので、まとめて流しても 1 つずつ流しても結果は変わらない。
        private const float SameTolerance = 1e-6f;
        private static readonly float3 Down = new float3(0f, -9.81f, 0f);
        private static readonly float3 Shift = new float3(0f, 0f, 0.05f);

        private readonly List<IDisposable> _disposables = new List<IDisposable>();
        private readonly List<UnityEngine.Object> _created = new List<UnityEngine.Object>();
        private readonly List<string> _clothLogs = new List<string>();

        [SetUp]
        public void SetUp()
        {
            Application.logMessageReceived += CollectClothLog;
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= CollectClothLog;

            // solver は scheduler の記録を流してから手放すので、scheduler より先に壊す。
            for (var i = _disposables.Count - 1; i >= 0; i--)
            {
                _disposables[i].Dispose();
            }

            foreach (var created in _created)
            {
                if (created != null)
                {
                    UnityEngine.Object.DestroyImmediate(created);
                }
            }

            _disposables.Clear();
            _created.Clear();
            _clothLogs.Clear();
        }

        [TestCase(true, true, ClothGpuQueue.Async)]
        [TestCase(false, true, ClothGpuQueue.Normal)]
        [TestCase(true, false, ClothGpuQueue.Normal)]
        [TestCase(false, false, ClothGpuQueue.Normal)]
        public void TheQueueIsAsyncOnlyWithAsyncComputeAndFences(bool asyncCompute, bool fences, ClothGpuQueue expected)
        {
            var capabilities = new FakeCapabilities(asyncCompute, fences);

            Assert.That(ClothGpuScheduler.ChooseQueue(capabilities), Is.EqualTo(expected));

            var scheduler = Track(new ClothGpuScheduler(capabilities, false));
            Assert.That(scheduler.Queue, Is.EqualTo(expected));
            Assert.That(scheduler.QueueType, Is.EqualTo(ComputeQueueType.Background));
            Assert.That(scheduler.PendingCount, Is.Zero);
            Assert.That(scheduler.IsComputeInFlight, Is.False);
        }

        [Test]
        public void WithoutReplacementTheSchedulerReadsTheDevice()
        {
            var expected = SystemInfo.supportsAsyncCompute && SystemInfo.supportsGraphicsFence ? ClothGpuQueue.Async : ClothGpuQueue.Normal;

            Assert.That(ClothSystemGpuCapabilities.Instance.SupportsAsyncCompute, Is.EqualTo(SystemInfo.supportsAsyncCompute));
            Assert.That(ClothSystemGpuCapabilities.Instance.SupportsGraphicsFence, Is.EqualTo(SystemInfo.supportsGraphicsFence));
            Assert.That(Track(new ClothGpuScheduler(null, false)).Queue, Is.EqualTo(expected));
        }

        [Test]
        public void BadArgumentsAreRefused()
        {
            Assert.Throws<ArgumentNullException>(() => ClothGpuScheduler.ChooseQueue(null));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ClothGpuScheduler(Normal(), false, (ComputeQueueType)99));
        }

        [Test]
        public void TheFlushSitsRightAfterLateUpdateWhileASchedulerFlushesItself()
        {
            var first = new ClothGpuScheduler(Normal());
            var second = new ClothGpuScheduler(Normal());
            try
            {
                Assert.That(first.FlushesAfterLateUpdate, Is.True);
                var systems = PreLateUpdateSystems();
                var flush = systems.FindIndex(system => system.type == typeof(ClothGpuScheduler));
                var lateUpdate = systems.FindIndex(system => system.type == typeof(PreLateUpdate.ScriptRunBehaviourLateUpdate));
                Assert.That(flush, Is.EqualTo(lateUpdate + 1));
                Assert.That(systems.FindAll(system => system.type == typeof(ClothGpuScheduler)).Count, Is.EqualTo(1));

                first.Dispose();
                Assert.That(PreLateUpdateSystems().Exists(system => system.type == typeof(ClothGpuScheduler)), Is.True);
            }
            finally
            {
                first.Dispose();
                second.Dispose();
            }

            Assert.That(PreLateUpdateSystems().Exists(system => system.type == typeof(ClothGpuScheduler)), Is.False);
        }

        [Test]
        public void AManualSchedulerLeavesThePlayerLoopAlone()
        {
            var before = PreLateUpdateSystems().Count;
            var scheduler = Track(new ClothGpuScheduler(Normal(), false));

            Assert.That(scheduler.FlushesAfterLateUpdate, Is.False);
            Assert.That(PreLateUpdateSystems().Count, Is.EqualTo(before));
        }

        [Test]
        public void ClothsWaitInOneBufferUntilTheFlush()
        {
            var scheduler = Track(new ClothGpuScheduler(Normal(), false));
            var cooked = CookPinnedPlane(Track(ClothTestMeshes.CreatePlane()));
            var a = Create(scheduler, cooked);
            var b = Create(scheduler, cooked);

            Assert.That(a.Kind, Is.EqualTo(ClothSolverKind.GpuAsync));
            Assert.That(a.Scheduler, Is.SameAs(scheduler));

            StepTargets(a, cooked);
            StepTargets(b, cooked);
            Assert.That(scheduler.PendingCount, Is.EqualTo(2));

            scheduler.Flush();
            Assert.That(scheduler.PendingCount, Is.Zero);
            Assert.That(scheduler.IsComputeInFlight, Is.False);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ScheduledClothMovesLikeClothRunAtOnce(bool onTheDeviceQueue)
        {
            var scheduler = Track(onTheDeviceQueue ? new ClothGpuScheduler(null, false) : new ClothGpuScheduler(Normal(), false));
            var cooked = CookPinnedPlane(Track(ClothTestMeshes.CreatePlane()));
            var immediate = Create(null, cooked);
            var scheduled = Create(scheduler, cooked);
            var other = Create(scheduler, cooked);
            Assert.That(immediate.Kind, Is.EqualTo(ClothSolverKind.Gpu));

            for (var frame = 0; frame < 20; frame++)
            {
                var world = float4x4.RotateY(0.02f * frame);
                immediate.SetWorldTransform(world);
                scheduled.SetWorldTransform(world);
                StepTargets(immediate, cooked);
                StepTargets(scheduled, cooked);
                StepTargets(other, cooked);
                scheduler.Flush();
            }

            AssertSame(Positions(immediate), Positions(scheduled));
            Assert.That(_clothLogs.Count, Is.EqualTo(1));
            Assert.That(_clothLogs[0], Does.StartWith(ClothDeformer.LogTag));
            Assert.That(
                _clothLogs[0],
                scheduler.Queue == ClothGpuQueue.Async ? Does.Contain("async compute queue") : Does.Contain("normal queue"));
        }

        [Test]
        public void SteppingTwiceBeforeTheFlushRunsTheFirstStepFirst()
        {
            var scheduler = Track(new ClothGpuScheduler(Normal(), false));
            var cooked = CookPinnedPlane(Track(ClothTestMeshes.CreatePlane()));
            var immediate = Create(null, cooked);
            var scheduled = Create(scheduler, cooked);

            for (var step = 0; step < 3; step++)
            {
                StepTargets(immediate, cooked);
                StepTargets(scheduled, cooked);
                Assert.That(scheduler.PendingCount, Is.EqualTo(1));
            }

            AssertSame(Positions(immediate), Positions(scheduled));
            Assert.That(scheduler.PendingCount, Is.Zero);
        }

        [Test]
        public void ClothLetGoWhileWaitingIsFlushedFirst()
        {
            var scheduler = Track(new ClothGpuScheduler(Normal(), false));
            var cooked = CookPinnedPlane(Track(ClothTestMeshes.CreatePlane()));
            var leaving = Create(scheduler, cooked);
            var staying = Create(scheduler, cooked);

            StepTargets(leaving, cooked);
            StepTargets(staying, cooked);
            leaving.Dispose();

            Assert.That(scheduler.PendingCount, Is.Zero);
            Assert.That(_clothLogs.Count, Is.EqualTo(1));
        }

        [Test]
        public void ADisposedSchedulerTakesNoMoreCloth()
        {
            var scheduler = new ClothGpuScheduler(Normal(), false);
            var cooked = CookPinnedPlane(Track(ClothTestMeshes.CreatePlane()));
            ClothGpuSolver solver;
            try
            {
                solver = Create(scheduler, cooked);
                StepTargets(solver, cooked);
            }
            finally
            {
                scheduler.Dispose();
            }

            Assert.That(scheduler.IsDisposed, Is.True);
            Assert.That(scheduler.PendingCount, Is.Zero);
            Assert.DoesNotThrow(scheduler.Dispose);
            Assert.Throws<ObjectDisposedException>(scheduler.Flush);
            Assert.Throws<ObjectDisposedException>(() => StepTargets(solver, cooked));
            Assert.Throws<ObjectDisposedException>(
                () => ClothGpuSolver.TryCreate(new ClothCollisionSpec(), false, null, scheduler, out _, out _));
            Assert.DoesNotThrow(solver.Dispose);
        }

        private ClothGpuSolver Create(ClothGpuScheduler scheduler, ClothCookedData cooked)
        {
            if (!ClothGpuSolver.TryCreate(new ClothCollisionSpec(), false, null, scheduler, out var solver, out var availability))
            {
                Assert.Ignore($"the GPU cloth solver is unavailable here: {availability}");
            }

            _disposables.Add(solver);
            solver.Gravity = Down;
            solver.Initialize(cooked, new ClothMotionSpec());
            return solver;
        }

        private T Track<T>(T created)
            where T : UnityEngine.Object
        {
            _created.Add(created);
            return created;
        }

        private ClothGpuScheduler Track(ClothGpuScheduler scheduler)
        {
            _disposables.Add(scheduler);
            return scheduler;
        }

        private void CollectClothLog(string message, string stackTrace, LogType type)
        {
            if (message.StartsWith(ClothDeformer.LogTag, StringComparison.Ordinal))
            {
                _clothLogs.Add(message);
            }
        }

        private static FakeCapabilities Normal()
        {
            return new FakeCapabilities(false, false);
        }

        private static void StepTargets(ClothGpuSolver solver, ClothCookedData cooked)
        {
            var shifted = new float3[cooked.ParticleCount];
            for (var i = 0; i < shifted.Length; i++)
            {
                shifted[i] = (float3)cooked.ParticlePositions[i] + Shift;
            }

            // using var で受けた NativeArray にはインデクサーで書けない (CS1654) ので、配列を埋めてから作る。
            using var targets = new NativeArray<float3>(shifted, Allocator.TempJob);

            solver.Step(Frame, targets, default);
        }

        private static float3[] Positions(IClothSolver solver)
        {
            using var destination = new NativeArray<float3>(solver.ParticleCount, Allocator.TempJob);
            Assert.That(solver.TryCopyPositions(destination), Is.True);
            return destination.ToArray();
        }

        private static void AssertSame(float3[] expected, float3[] actual)
        {
            Assert.That(actual.Length, Is.EqualTo(expected.Length));
            var moved = false;
            for (var i = 0; i < expected.Length; i++)
            {
                Assert.That(math.distance(actual[i], expected[i]), Is.LessThan(SameTolerance), $"particle {i}");
                moved |= actual[i].z > Shift.z * 0.5f;
            }

            // 粒子は焼いた形の z = 0 から始まるので、目標の手前へ寄っていれば命令が流れたと分かる。
            Assert.That(moved, Is.True);
        }

        private static List<PlayerLoopSystem> PreLateUpdateSystems()
        {
            foreach (var phase in PlayerLoop.GetCurrentPlayerLoop().subSystemList)
            {
                if (phase.type == typeof(PreLateUpdate))
                {
                    return new List<PlayerLoopSystem>(phase.subSystemList ?? Array.Empty<PlayerLoopSystem>());
                }
            }

            return new List<PlayerLoopSystem>();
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

        private sealed class FakeCapabilities : IClothGpuCapabilities
        {
            public FakeCapabilities(bool asyncCompute, bool graphicsFence)
            {
                SupportsAsyncCompute = asyncCompute;
                SupportsGraphicsFence = graphicsFence;
            }

            public bool SupportsAsyncCompute { get; }

            public bool SupportsGraphicsFence { get; }
        }
    }
}
