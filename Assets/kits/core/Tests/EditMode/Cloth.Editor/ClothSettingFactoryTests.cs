using System;
using System.Reflection;
using GameKit.Cloth.Tests;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GameKit.Cloth.Editor.Tests
{
    public sealed class ClothSettingFactoryTests
    {
        private const string TempFolder = "Assets/ClothSettingFactoryTestsTemp";
        private const int Segments = ClothTestMeshes.DefaultSkirtSegments;
        private const int Rings = ClothTestMeshes.DefaultSkirtRings;

        private Mesh _mesh;
        private ClothSetting _setting;

        [SetUp]
        public void SetUp()
        {
            _mesh = ClothTestMeshes.CreateSkirt();
        }

        [TearDown]
        public void TearDown()
        {
            if (_setting != null && !EditorUtility.IsPersistent(_setting))
            {
                UnityEngine.Object.DestroyImmediate(_setting);
            }

            if (_mesh != null && !EditorUtility.IsPersistent(_mesh))
            {
                UnityEngine.Object.DestroyImmediate(_mesh);
            }

            if (AssetDatabase.IsValidFolder(TempFolder))
            {
                AssetDatabase.DeleteAsset(TempFolder);
            }
        }

        [Test]
        public void TheSkirtPresetPinsTheWaistAndFreesTheHem()
        {
            _setting = ClothSettingFactory.Create(_mesh, ClothPresetDefaults.SkirtId);

            var part = _setting.FindPart(ClothPresetDefaults.SkirtId);
            Assert.That(part, Is.Not.Null);
            Assert.That(part.PinWeights.Count, Is.EqualTo(_mesh.vertexCount));
            for (var column = 0; column <= Segments; column++)
            {
                Assert.That(part.PinWeightAt(ClothTestMeshes.VertexIndex(0, column, Segments)), Is.EqualTo(ClothPart.FixedWeight));
                Assert.That(part.PinWeightAt(ClothTestMeshes.VertexIndex(Rings, column, Segments)), Is.EqualTo(ClothPart.FreeWeight));
            }

            for (var ring = 1; ring <= Rings; ring++)
            {
                Assert.That(
                    part.PinWeightAt(ClothTestMeshes.VertexIndex(ring, 0, Segments)),
                    Is.GreaterThanOrEqualTo(part.PinWeightAt(ClothTestMeshes.VertexIndex(ring - 1, 0, Segments))));
            }
        }

        [Test]
        public void TheSkirtSettingIsCookedWithTheWaistFixed()
        {
            _setting = ClothSettingFactory.Create(_mesh, ClothPresetDefaults.SkirtId);

            var cooked = _setting.FindCooked(ClothPresetDefaults.SkirtId);
            Assert.That(cooked, Is.Not.Null);
            Assert.That(cooked.IsCookedFor(_mesh.vertexCount), Is.True);
            Assert.That(cooked.ParticleCount, Is.EqualTo(Segments * (Rings + 1)));
            Assert.That(cooked.StretchConstraints.Count, Is.GreaterThan(0));
            Assert.That(cooked.BendConstraints.Count, Is.GreaterThan(0));
            Assert.That(cooked.BoundVertices.Count, Is.EqualTo(_mesh.vertexCount));

            var fixedCount = 0;
            var freeCount = 0;
            foreach (var pin in cooked.ParticlePinWeights)
            {
                fixedCount += pin == ClothPart.FixedWeight ? 1 : 0;
                freeCount += pin == ClothPart.FreeWeight ? 1 : 0;
            }

            Assert.That(fixedCount, Is.EqualTo(Segments));
            Assert.That(freeCount, Is.GreaterThanOrEqualTo(Segments));
        }

        [Test]
        public void TheDefaultSkirtPresetCarriesItsSpecsAndRampIntoThePart()
        {
            var preset = ClothPresetDefaults.Create(ClothPresetDefaults.SkirtId);
            try
            {
                _setting = ClothSettingFactory.Create(_mesh, preset);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(preset);
            }

            var part = _setting.FindPart(ClothPresetDefaults.SkirtId);
            Assert.That(_setting.Mesh, Is.SameAs(_mesh));
            Assert.That(part.Motion.MaxDistance, Is.EqualTo(ClothPresetDefaults.SkirtMaxDistance));
            Assert.That(part.Motion.BendCompliance, Is.EqualTo(ClothPresetDefaults.SkirtBendCompliance));
            Assert.That(part.Collision.Thickness, Is.EqualTo(ClothPresetDefaults.SkirtThickness));
            Assert.That(part.Reduction, Is.EqualTo(ClothPart.DefaultReduction));

            // 1 段目は上端から 1/6 の高さで、(1/6 - 0.05) / 0.3 になる。
            var expected = ((1f / Rings) - ClothPresetDefaults.SkirtPinThreshold) / ClothPresetDefaults.SkirtPinFalloff;
            Assert.That(part.PinWeightAt(ClothTestMeshes.VertexIndex(1, 0, Segments)), Is.EqualTo(expected).Within(1e-5f));
        }

        [Test]
        public void AnUnknownPresetIdIsAnError()
        {
            var e = Assert.Throws<ArgumentException>(() => ClothSettingFactory.Create(_mesh, "no-such-preset"));

            Assert.That(e.Message, Does.Contain("no-such-preset"));
            Assert.That(e.Message, Does.Contain(ClothPresetDefaults.SkirtId));
        }

        [Test]
        public void AnEmptyPresetIdIsAnError()
        {
            Assert.Throws<ArgumentException>(() => ClothSettingFactory.Create(_mesh, string.Empty));
        }

        [Test]
        public void ARendererIsCreatedFromItsMesh()
        {
            using (var rig = ClothTestMeshes.CreateRig(ClothTestMeshes.CreateSkirt()))
            {
                _setting = ClothSettingFactory.Create(rig.Renderer, ClothPresetDefaults.SkirtId);

                Assert.That(_setting.Mesh, Is.SameAs(rig.Mesh));
                Assert.That(_setting.FindCooked(ClothPresetDefaults.SkirtId), Is.Not.Null);
            }
        }

        [Test]
        public void SavingWritesTheAssetAndSavingAgainKeepsIt()
        {
            AssetDatabase.CreateFolder("Assets", "ClothSettingFactoryTestsTemp");
            AssetDatabase.CreateAsset(_mesh, TempFolder + "/Skirt.asset");
            var path = TempFolder + "/Out/Skirt_skirt.asset";

            var first = ClothSettingFactory.CreateAsset(_mesh, ClothPresetDefaults.SkirtId, path);
            var second = ClothSettingFactory.CreateAsset(_mesh, ClothPresetDefaults.SkirtId, path);

            var loaded = AssetDatabase.LoadAssetAtPath<ClothSetting>(path);
            Assert.That(loaded, Is.Not.Null);
            Assert.That(second, Is.SameAs(first));
            Assert.That(loaded.Mesh, Is.SameAs(_mesh));
            Assert.That(loaded.FindCooked(ClothPresetDefaults.SkirtId), Is.Not.Null);
            Assert.That(loaded.name, Is.EqualTo("Skirt_skirt"));
        }

        [Test]
        public void SavingDoesNotReplaceAnotherKindOfAsset()
        {
            AssetDatabase.CreateFolder("Assets", "ClothSettingFactoryTestsTemp");
            AssetDatabase.CreateAsset(_mesh, TempFolder + "/Skirt.asset");

            Assert.Throws<InvalidOperationException>(
                () => ClothSettingFactory.CreateAsset(_mesh, ClothPresetDefaults.SkirtId, TempFolder + "/Skirt.asset"));
            Assert.That(AssetDatabase.LoadAssetAtPath<Mesh>(TempFolder + "/Skirt.asset"), Is.SameAs(_mesh));
        }

        [Test]
        public void AMeshThatIsNotAnAssetCannotBeSaved()
        {
            Assert.Throws<InvalidOperationException>(
                () => ClothSettingFactory.CreateAsset(_mesh, ClothPresetDefaults.SkirtId, TempFolder + "/Skirt_skirt.asset"));
            Assert.That(AssetDatabase.IsValidFolder(TempFolder), Is.False);
        }

        [Test]
        public void TheOnlyRendererIsFoundWithoutAPath()
        {
            using (var rig = ClothTestMeshes.CreateRig(ClothTestMeshes.CreateSkirt()))
            {
                Assert.That(ClothSettingFactory.FindRenderer(rig.Root, null), Is.SameAs(rig.Renderer));
            }
        }

        [Test]
        public void SeveralRenderersNeedAPath()
        {
            using (var rig = ClothTestMeshes.CreateRig(ClothTestMeshes.CreateSkirt()))
            {
                var hair = new GameObject("Hair");
                hair.transform.SetParent(rig.Bones[0], false);
                var hairRenderer = hair.AddComponent<SkinnedMeshRenderer>();

                var e = Assert.Throws<ArgumentException>(() => ClothSettingFactory.FindRenderer(rig.Root, null));
                Assert.That(e.Message, Does.Contain("Bone0/Hair"));
                Assert.That(ClothSettingFactory.FindRenderer(rig.Root, "Bone0/Hair"), Is.SameAs(hairRenderer));
                Assert.That(ClothSettingFactory.FindRenderer(rig.Root, string.Empty), Is.SameAs(rig.Renderer));
                Assert.Throws<ArgumentException>(() => ClothSettingFactory.FindRenderer(rig.Root, "Bone0"));
                Assert.Throws<ArgumentException>(() => ClothSettingFactory.FindRenderer(rig.Root, "Nowhere"));
            }
        }

        [Test]
        public void AMissingTargetIsAnError()
        {
            Assert.Throws<ArgumentException>(() => ClothSettingFactory.ResolveMesh(TempFolder + "/Missing.prefab", null));
        }

        [Test]
        public void TheCommandLineEntryCanBeCalledByExecuteMethod()
        {
            var method = typeof(ClothSettingFactory).GetMethod(
                nameof(ClothSettingFactory.CreateFromCommandLine), BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes, null);

            Assert.That(method, Is.Not.Null);
            Assert.That(typeof(ClothSettingFactory).FullName, Is.EqualTo("GameKit.Cloth.Editor.ClothSettingFactory"));
        }
    }
}
