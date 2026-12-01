using System;
using GameKit.Cloth.Tests;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Cloth.Editor.Tests
{
    public sealed class ClothSettingEditingTests
    {
        private Mesh _mesh;
        private ClothSetting _setting;
        private ClothPreset _skirt;

        [SetUp]
        public void SetUp()
        {
            _mesh = ClothTestMeshes.CreateSkirt();
            _setting = ScriptableObject.CreateInstance<ClothSetting>();
            _setting.name = "EditingTestSetting";
            _setting.Mesh = _mesh;
            _skirt = ClothPresetDefaults.Create(ClothPresetDefaults.SkirtId);
        }

        [TearDown]
        public void TearDown()
        {
            Undo.ClearUndo(_setting);
            Object.DestroyImmediate(_setting);
            Object.DestroyImmediate(_skirt);
            Object.DestroyImmediate(_mesh);
        }

        private static void UndoLast()
        {
            Undo.FlushUndoRecordObjects();
            Undo.PerformUndo();
        }

        [Test]
        public void AddingAPartTakesThePresetIdValuesAndPaintedPins()
        {
            var index = ClothSettingEditing.AddPart(_setting, _skirt);

            Assert.That(index, Is.EqualTo(0));
            var part = _setting.Parts[0];
            Assert.That(part.Id, Is.EqualTo(ClothPresetDefaults.SkirtId));
            Assert.That(part.Motion.MaxDistance, Is.EqualTo(ClothPresetDefaults.SkirtMaxDistance));
            Assert.That(part.PinWeights.Count, Is.EqualTo(_mesh.vertexCount));
            Assert.That(part.PinWeights[ClothTestMeshes.VertexIndex(0, 0, ClothTestMeshes.DefaultSkirtSegments)], Is.EqualTo(ClothPart.FixedWeight));
        }

        [Test]
        public void AddingTheSamePresetAgainNumbersTheId()
        {
            ClothSettingEditing.AddPart(_setting, _skirt);
            var index = ClothSettingEditing.AddPart(_setting, _skirt);

            Assert.That(index, Is.EqualTo(1));
            Assert.That(_setting.Parts[1].Id, Is.EqualTo("skirt_2"));
        }

        [Test]
        public void AddingAPartIsUndone()
        {
            Undo.IncrementCurrentGroup();
            ClothSettingEditing.AddPart(_setting, _skirt);
            Assert.That(_setting.Parts.Count, Is.EqualTo(1));

            UndoLast();

            Assert.That(_setting.Parts.Count, Is.EqualTo(0));
        }

        [Test]
        public void AddingAPartNeedsAMesh()
        {
            _setting.Mesh = null;

            Assert.Throws<InvalidOperationException>(() => ClothSettingEditing.AddPart(_setting, _skirt));
            Assert.That(_setting.Parts.Count, Is.EqualTo(0));
        }

        [Test]
        public void RemovingAPartIsUndone()
        {
            ClothSettingEditing.AddPart(_setting, _skirt);
            ClothSettingEditing.AddPart(_setting, _skirt);
            Undo.IncrementCurrentGroup();

            ClothSettingEditing.RemovePart(_setting, 0);
            Assert.That(ClothSettingEditing.IdsOf(_setting), Is.EqualTo(new[] { "skirt_2" }));

            UndoLast();

            Assert.That(ClothSettingEditing.IdsOf(_setting), Is.EqualTo(new[] { "skirt", "skirt_2" }));
        }

        [Test]
        public void RenamingAPartIsUndoneAndRejectsATakenOrEmptyId()
        {
            ClothSettingEditing.AddPart(_setting, _skirt);
            ClothSettingEditing.AddPart(_setting, _skirt);

            Assert.Throws<ArgumentException>(() => ClothSettingEditing.RenamePart(_setting, 1, "skirt"));
            Assert.Throws<ArgumentException>(() => ClothSettingEditing.RenamePart(_setting, 1, string.Empty));

            Undo.IncrementCurrentGroup();
            ClothSettingEditing.RenamePart(_setting, 1, "apron");
            Assert.That(_setting.Parts[1].Id, Is.EqualTo("apron"));

            UndoLast();

            Assert.That(_setting.Parts[1].Id, Is.EqualTo("skirt_2"));
        }

        [Test]
        public void UnpaintedRangeReadsAsEveryVertexMoving()
        {
            ClothSettingEditing.AddPart(_setting, _skirt);

            var weights = ClothSettingEditing.GetWeights(_setting, 0, ClothPaintLayer.Range);

            Assert.That(weights.Length, Is.EqualTo(_mesh.vertexCount));
            Assert.That(weights, Is.All.EqualTo(1f));
        }

        [Test]
        public void PaintingPinsIsUndone()
        {
            ClothSettingEditing.AddPart(_setting, _skirt);
            var before = ClothSettingEditing.GetWeights(_setting, 0, ClothPaintLayer.Pin);
            var painted = (float[])before.Clone();
            for (var i = 0; i < painted.Length; i++)
            {
                painted[i] = ClothPart.FixedWeight;
            }

            Undo.IncrementCurrentGroup();
            ClothSettingEditing.SetWeights(_setting, 0, ClothPaintLayer.Pin, painted);
            Assert.That(_setting.Parts[0].PinWeights, Is.All.EqualTo(ClothPart.FixedWeight));

            UndoLast();

            Assert.That(_setting.Parts[0].PinWeights, Is.EqualTo(before));
        }

        [Test]
        public void SettingWeightsRejectsAnotherVertexCount()
        {
            ClothSettingEditing.AddPart(_setting, _skirt);

            Assert.Throws<ArgumentException>(() => ClothSettingEditing.SetWeights(_setting, 0, ClothPaintLayer.Range, new float[3]));
        }

        [Test]
        public void RepaintingPinsFromAPresetReplacesThePaintedPins()
        {
            ClothSettingEditing.AddPart(_setting, _skirt);
            var preset = ClothSettingEditing.GetWeights(_setting, 0, ClothPaintLayer.Pin);
            var free = new float[preset.Length];
            for (var i = 0; i < free.Length; i++)
            {
                free[i] = ClothPart.FreeWeight;
            }

            ClothSettingEditing.SetWeights(_setting, 0, ClothPaintLayer.Pin, free);

            ClothSettingEditing.RepaintPins(_setting, 0, ClothPresetDefaults.SkirtId);

            // プロジェクトに skirt のアセットがあればその値で塗られるので、期待値も同じ引き方で作る。
            var found = ClothPresetLibrary.Find(ClothPresetDefaults.SkirtId);
            try
            {
                Assert.That(_setting.Parts[0].PinWeights, Is.EqualTo(ClothPinPainter.Paint(_mesh, found.Pin)));
                Assert.That(_setting.Parts[0].PinWeights, Is.Not.All.EqualTo(ClothPart.FreeWeight));
            }
            finally
            {
                if (!EditorUtility.IsPersistent(found))
                {
                    Object.DestroyImmediate(found);
                }
            }
        }

        [Test]
        public void ChoosingAColliderIsUndone()
        {
            ClothSettingEditing.AddPart(_setting, _skirt);
            Undo.IncrementCurrentGroup();

            ClothSettingEditing.SetColliderUse(_setting, 0, "hips", true);
            Assert.That(_setting.Parts[0].Collision.ColliderIds, Is.EqualTo(new[] { "hips" }));

            UndoLast();

            Assert.That(_setting.Parts[0].Collision.ColliderIds, Is.Empty);
        }

        [Test]
        public void SavingCooksEveryPart()
        {
            ClothSettingEditing.AddPart(_setting, _skirt);

            ClothSettingEditing.Save(_setting);

            Assert.That(_setting.FindCooked(ClothPresetDefaults.SkirtId), Is.Not.Null);
            Assert.That(_setting.FindCooked(ClothPresetDefaults.SkirtId).ParticleCount, Is.GreaterThan(0));
        }

        [Test]
        public void UniqueIdNumbersFromTwo()
        {
            Assert.That(ClothSettingEditing.UniqueId(new[] { "hair" }, "skirt"), Is.EqualTo("skirt"));
            Assert.That(ClothSettingEditing.UniqueId(new[] { "skirt" }, "skirt"), Is.EqualTo("skirt_2"));
            Assert.That(ClothSettingEditing.UniqueId(new[] { "skirt", "skirt_2" }, "skirt"), Is.EqualTo("skirt_3"));
        }

        [Test]
        public void EditingAPartPastTheEndIsRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => ClothSettingEditing.RemovePart(_setting, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => ClothSettingEditing.GetWeights(_setting, 0, ClothPaintLayer.Pin));
        }
    }
}
