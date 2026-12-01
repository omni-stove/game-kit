using System.Collections.Generic;
using GameKit.Cloth.Tests;
using NUnit.Framework;
using UnityEngine;

namespace GameKit.Cloth.Editor.Tests
{
    // 設定を作る入口から、焼いて、ClothDeformer で骨に付けて揺らすまでを、README の「布の揺れ」の順でつなぐ。
    public sealed class ClothEndToEndTests
    {
        private const float Frame = 1f / 60f;
        private const float StepPerFrame = 0.06f;
        private const int MovingFrames = 5;
        private const int Segments = ClothTestMeshes.DefaultSkirtSegments;
        private const int Rings = ClothTestMeshes.DefaultSkirtRings;

        // 形へ戻す力をプリセットより弱め、裾の遅れを数フレームで確かめられる大きさにする。
        private const float ShapeCompliance = 0.01f;

        private readonly List<string> _warnings = new List<string>();
        private ClothTestRig _rig;
        private ClothSetting _setting;
        private ClothDeformer _deformer;

        [SetUp]
        public void SetUp()
        {
            Application.logMessageReceived += Collect;
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= Collect;
            if (_deformer != null)
            {
                _deformer.Deactivate();
            }

            _rig?.Dispose();
            _rig = null;
            if (_setting != null)
            {
                Object.DestroyImmediate(_setting);
            }

            _warnings.Clear();
        }

        [TestCase(ClothSolverKind.Cpu)]
        [TestCase(ClothSolverKind.Gpu)]
        [TestCase(ClothSolverKind.GpuAsync)]
        public void ASkirtMadeByTheFactoryTrailsItsMovingBone(ClothSolverKind kind)
        {
            var mesh = ClothTestMeshes.CreateSkirt();
            _rig = ClothTestMeshes.CreateRig(mesh);

            _setting = ClothSettingFactory.Create(_rig.Renderer, ClothPresetDefaults.SkirtId);
            var part = _setting.FindPart(ClothPresetDefaults.SkirtId);
            part.Motion.ShapeCompliance = ShapeCompliance;
            ClothCookMenu.Cook(_setting);
            Assert.That(_setting.FindCooked(part.Id).IsCookedFor(mesh.vertexCount), Is.True);

            _deformer = _rig.Root.AddComponent<ClothDeformer>();
            Assert.That(_deformer.SolverKind, Is.EqualTo(ClothDeformer.DefaultSolverKind));
            _deformer.SolverKind = kind;
            _deformer.Setting = _setting;
            Assert.That(_deformer.Activate(), Is.True);
            if (_deformer.ActiveSolverKind != kind)
            {
                Assert.Ignore($"the {kind} cloth solver is unavailable here: {ClothGpuSolver.CheckAvailability()}");
            }

            Assert.That(_deformer.ParticleCount, Is.EqualTo(_setting.FindCooked(part.Id).ParticleCount));
            for (var frame = 0; frame < 30; frame++)
            {
                _deformer.Advance(Frame);
            }

            var restHem = AverageHemX(ClothDeformedVertices.Read(_deformer));
            for (var frame = 0; frame < MovingFrames; frame++)
            {
                _rig.Bones[0].position += new Vector3(StepPerFrame, 0f, 0f);
                _deformer.Advance(Frame);
            }

            const float shift = StepPerFrame * MovingFrames;
            var moved = ClothDeformedVertices.Read(_deformer);
            var hemShift = AverageHemX(moved) - restHem;
            Assert.That(hemShift, Is.GreaterThan(shift - part.Motion.MaxDistance - 0.01f), "the hem follows the bone");
            Assert.That(hemShift, Is.LessThan(shift - 0.01f), "the hem lags behind the bone");

            var source = mesh.vertices;
            for (var column = 0; column <= Segments; column++)
            {
                var vertex = ClothTestMeshes.VertexIndex(0, column, Segments);
                var expected = source[vertex] + new Vector3(shift, 0f, 0f);
                Assert.That(Vector3.Distance(moved[vertex], expected), Is.LessThan(ClothDeformedVertices.GpuTolerance), $"waist vertex {vertex}");
            }

            Assert.That(_warnings, Is.Empty);
        }

        private static float AverageHemX(Vector3[] vertices)
        {
            var sum = 0f;
            for (var column = 0; column <= Segments; column++)
            {
                sum += vertices[ClothTestMeshes.VertexIndex(Rings, column, Segments)].x;
            }

            return sum / (Segments + 1);
        }

        private void Collect(string message, string stackTrace, LogType type)
        {
            if (type == LogType.Warning)
            {
                _warnings.Add(message);
            }
        }
    }
}
