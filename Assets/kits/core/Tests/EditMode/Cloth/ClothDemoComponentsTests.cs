using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Cloth.Tests
{
    public sealed class ClothDemoComponentsTests
    {
        private const float Tolerance = 1e-4f;

        private readonly List<string> _logs = new List<string>();
        private ClothTestRig _rig;
        private GameObject _host;
        private ClothSetting _setting;

        [SetUp]
        public void SetUp()
        {
            Application.logMessageReceived += Collect;
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= Collect;
            if (_rig != null && _rig.Root != null)
            {
                var deformer = _rig.Root.GetComponent<ClothDeformer>();
                if (deformer != null)
                {
                    deformer.Deactivate();
                }
            }

            _rig?.Dispose();
            _rig = null;
            if (_host != null)
            {
                Object.DestroyImmediate(_host);
            }

            if (_setting != null)
            {
                Object.DestroyImmediate(_setting);
            }

            _logs.Clear();
        }

        [Test]
        public void TheSwayGoesToEachSideOncePerPeriod()
        {
            const float amplitude = 0.25f;
            const float period = 2f;

            Assert.That(ClothDemoSway.Offset(0f, amplitude, period), Is.EqualTo(0f).Within(Tolerance));
            Assert.That(ClothDemoSway.Offset(0.5f, amplitude, period), Is.EqualTo(amplitude).Within(Tolerance));
            Assert.That(ClothDemoSway.Offset(1f, amplitude, period), Is.EqualTo(0f).Within(Tolerance));
            Assert.That(ClothDemoSway.Offset(1.5f, amplitude, period), Is.EqualTo(-amplitude).Within(Tolerance));
            Assert.That(ClothDemoSway.Offset(2.5f, amplitude, period), Is.EqualTo(amplitude).Within(Tolerance));
            Assert.That(ClothDemoSway.Offset(0.5f, amplitude, 0f), Is.EqualTo(0f));
        }

        [Test]
        public void TheSwayRefusesBadValues()
        {
            _host = new GameObject("Sway");
            var sway = _host.AddComponent<ClothDemoSway>();

            Assert.That(sway.Amplitude, Is.EqualTo(ClothDemoSway.DefaultAmplitude));
            Assert.That(sway.PeriodSeconds, Is.EqualTo(ClothDemoSway.DefaultPeriodSeconds));
            Assert.Throws<ArgumentOutOfRangeException>(() => sway.Amplitude = -1f);
            Assert.Throws<ArgumentOutOfRangeException>(() => sway.PeriodSeconds = 0f);
            Assert.Throws<ArgumentOutOfRangeException>(() => sway.PeriodSeconds = float.PositiveInfinity);
        }

        [Test]
        public void TheStatsLineNamesTheSolverAndTheParticleCount()
        {
            var deformer = SimulatingDeformer();

            var line = ClothStatsLog.Describe(deformer);

            Assert.That(line, Does.StartWith(ClothDeformer.LogTag));
            Assert.That(line, Does.Contain(ClothSolverKind.Cpu.ToString()));
            Assert.That(line, Does.Contain(deformer.ParticleCount.ToString()));
            Assert.That(deformer.ParticleCount, Is.GreaterThan(0));
        }

        [Test]
        public void TheStatsLogWritesOneLinePerDeformer()
        {
            var deformer = SimulatingDeformer();
            _host = new GameObject("Stats");
            var stats = _host.AddComponent<ClothStatsLog>();

            Assert.That(stats.IntervalSeconds, Is.EqualTo(ClothStatsLog.DefaultIntervalSeconds));
            Assert.That(stats.LogNow(), Is.EqualTo(1));
            Assert.That(_logs, Is.EqualTo(new[] { ClothStatsLog.Describe(deformer) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => stats.IntervalSeconds = 0f);
            Assert.Throws<ArgumentNullException>(() => ClothStatsLog.Describe(null));
        }

        private ClothDeformer SimulatingDeformer()
        {
            var mesh = ClothTestMeshes.CreateSkirt();
            _rig = ClothTestMeshes.CreateRig(mesh);
            var pins = new float[mesh.vertexCount];
            for (var vertex = 0; vertex < pins.Length; vertex++)
            {
                pins[vertex] = vertex / (ClothTestMeshes.DefaultSkirtSegments + 1) == 0 ? ClothPart.FixedWeight : ClothPart.FreeWeight;
            }

            var part = new ClothPart("skirt");
            part.SetPinWeights(pins);
            _setting = ScriptableObject.CreateInstance<ClothSetting>();
            _setting.Mesh = mesh;
            _setting.SetParts(new[] { part });
            ClothCooker.Cook(_setting);

            var deformer = _rig.Root.AddComponent<ClothDeformer>();
            deformer.SolverKind = ClothSolverKind.Cpu;
            deformer.Setting = _setting;
            Assert.That(deformer.Activate(), Is.True);
            return deformer;
        }

        private void Collect(string message, string stackTrace, LogType type)
        {
            if (type == LogType.Log && message.StartsWith(ClothDeformer.LogTag, StringComparison.Ordinal))
            {
                _logs.Add(message);
            }
        }
    }
}
