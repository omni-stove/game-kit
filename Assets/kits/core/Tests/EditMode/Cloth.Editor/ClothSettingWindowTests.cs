using System.Reflection;
using GameKit.Cloth.Tests;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Cloth.Editor.Tests
{
    public sealed class ClothSettingWindowTests
    {
        private Mesh _mesh;
        private ClothSetting _setting;
        private ClothSettingWindow _window;

        [SetUp]
        public void SetUp()
        {
            _mesh = ClothTestMeshes.CreateSkirt();
            _setting = ScriptableObject.CreateInstance<ClothSetting>();
            _setting.name = "WindowTestSetting";
            _setting.Mesh = _mesh;
        }

        [TearDown]
        public void TearDown()
        {
            if (_window != null)
            {
                _window.Close();
            }

            Undo.ClearUndo(_setting);
            Object.DestroyImmediate(_setting);
            Object.DestroyImmediate(_mesh);
        }

        [Test]
        public void OpeningTheWindowShowsTheSetting()
        {
            _window = ClothSettingWindow.Open(_setting);

            Assert.That(_window.Setting, Is.SameAs(_setting));
            Assert.That(_window.SelectedPartIndex, Is.EqualTo(-1));
        }

        [Test]
        public void AddingAPartInTheWindowGrowsTheSettingAndUndoTakesItBack()
        {
            _window = ClothSettingWindow.Open(_setting);
            Undo.IncrementCurrentGroup();

            Assert.That(_window.AddPart(ClothPresetDefaults.SkirtId), Is.True, _window.LastError);

            Assert.That(_setting.Parts.Count, Is.EqualTo(1));
            Assert.That(_setting.Parts[0].Id, Is.EqualTo(ClothPresetDefaults.SkirtId));
            Assert.That(_window.SelectedPartIndex, Is.EqualTo(0));

            Undo.FlushUndoRecordObjects();
            Undo.PerformUndo();

            Assert.That(_setting.Parts.Count, Is.EqualTo(0));
            Assert.That(_window.SelectedPartIndex, Is.EqualTo(-1));
        }

        [Test]
        public void TheNewPartIsSelected()
        {
            _window = ClothSettingWindow.Open(_setting);

            _window.AddPart(ClothPresetDefaults.SkirtId);
            _window.AddPart(ClothPresetDefaults.HairId);

            Assert.That(_window.SelectedPartIndex, Is.EqualTo(1));
            Assert.That(_setting.Parts[1].Id, Is.EqualTo(ClothPresetDefaults.HairId));
        }

        [Test]
        public void AnUnknownPresetIsReportedInsteadOfThrown()
        {
            _window = ClothSettingWindow.Open(_setting);

            Assert.That(_window.AddPart("no-such-preset"), Is.False);
            Assert.That(_window.LastError, Does.Contain("no-such-preset"));
            Assert.That(_setting.Parts.Count, Is.EqualTo(0));
        }

        [Test]
        public void RenamingToATakenIdIsReportedAndKeepsTheOldId()
        {
            _window = ClothSettingWindow.Open(_setting);
            _window.AddPart(ClothPresetDefaults.SkirtId);
            _window.AddPart(ClothPresetDefaults.SkirtId);

            Assert.That(_window.RenameSelectedPart(ClothPresetDefaults.SkirtId), Is.False);
            Assert.That(_setting.Parts[1].Id, Is.EqualTo("skirt_2"));
        }

        [Test]
        public void SavingFromTheWindowCooks()
        {
            _window = ClothSettingWindow.Open(_setting);
            _window.AddPart(ClothPresetDefaults.SkirtId);

            Assert.That(_window.Save(), Is.True, _window.LastError);
            Assert.That(_setting.FindCooked(ClothPresetDefaults.SkirtId), Is.Not.Null);
        }

        [Test]
        public void ThePropertyNamesTheWindowBindsExist()
        {
            _window = ClothSettingWindow.Open(_setting);
            _window.AddPart(ClothPresetDefaults.SkirtId);
            using (var serialized = new SerializedObject(_setting))
            {
                Assert.That(serialized.FindProperty(ClothSettingWindow.MeshProperty), Is.Not.Null);
                var part = serialized.FindProperty(ClothSettingWindow.PartsProperty).GetArrayElementAtIndex(0);
                Assert.That(part.FindPropertyRelative(ClothSettingWindow.MotionProperty), Is.Not.Null);
                Assert.That(part.FindPropertyRelative(ClothSettingWindow.LightweightProperty), Is.Not.Null);
                Assert.That(part.FindPropertyRelative(ClothSettingWindow.ReductionProperty), Is.Not.Null);
                Assert.That(part.FindPropertyRelative(ClothSettingWindow.ReductionRatioProperty), Is.Not.Null);
                Assert.That(part.FindPropertyRelative(ClothSettingWindow.WeldDistanceProperty), Is.Not.Null);
                var collision = part.FindPropertyRelative(ClothSettingWindow.CollisionProperty);
                Assert.That(collision, Is.Not.Null);
                Assert.That(collision.FindPropertyRelative(ClothSettingWindow.ThicknessProperty), Is.Not.Null);
                Assert.That(collision.FindPropertyRelative(ClothSettingWindow.FrictionProperty), Is.Not.Null);
                Assert.That(collision.FindPropertyRelative(ClothSettingWindow.SelfCollisionProperty), Is.Not.Null);
            }
        }

        [Test]
        public void EveryTabBuildsWithAPart()
        {
            _window = ClothSettingWindow.Open(_setting);
            _window.AddPart(ClothPresetDefaults.SkirtId);

            foreach (ClothSettingTab tab in System.Enum.GetValues(typeof(ClothSettingTab)))
            {
                _window.SelectTab(tab);
                Assert.That(_window.Tab, Is.EqualTo(tab));
            }
        }

        [Test]
        public void DoubleClickingAClothSettingOpensTheWindow()
        {
            var method = typeof(ClothSettingWindow).GetMethod("OpenFromAsset", BindingFlags.Static | BindingFlags.NonPublic);

            Assert.That(method, Is.Not.Null);
            Assert.That(method.GetCustomAttribute<OnOpenAssetAttribute>(), Is.Not.Null);
        }

        [Test]
        public void ClothSettingsHaveAnOpenItemInTheirContextMenu()
        {
            var method = typeof(ClothSettingWindow).GetMethod("OpenFromMenu", BindingFlags.Static | BindingFlags.NonPublic);

            Assert.That(method.GetCustomAttribute<MenuItem>().menuItem, Is.EqualTo("CONTEXT/ClothSetting/Open Cloth Editor"));
        }

        [Test]
        public void ThePreviewFindsTheRendererThatDrawsTheMesh()
        {
            using (var rig = ClothTestMeshes.CreateRig(ClothTestMeshes.CreateSkirt()))
            {
                Assert.That(ClothPreviewTarget.FindRenderer(rig.Root, rig.Mesh), Is.SameAs(rig.Renderer));
                Assert.That(ClothPreviewTarget.FindRenderer(rig.Root, _mesh), Is.Null);
                Assert.That(ClothPreviewTarget.FindRenderer(null, rig.Mesh), Is.SameAs(rig.Renderer));
            }
        }

        [Test]
        public void ThePreviewMovesTheClothWithTheCpuSolverAndCleansUp()
        {
            using (var rig = ClothTestMeshes.CreateRig(ClothTestMeshes.CreateSkirt()))
            {
                _setting.Mesh = rig.Mesh;
                ClothSettingEditing.AddPart(_setting, ClothPresetDefaults.SkirtId);

                var session = ClothPreviewSession.Start(_setting, rig.Renderer, rig.Root, null, 0d);
                try
                {
                    Assert.That(session.Deformer.IsSimulating, Is.True);
                    Assert.That(session.Deformer.SolverKind, Is.EqualTo(ClothSolverKind.Cpu));
                    Assert.That(session.Tick(ClothPreviewSession.DefaultMaxStep), Is.True);
                    Assert.That(session.Time, Is.EqualTo(ClothPreviewSession.DefaultMaxStep).Within(1e-6f));
                    Assert.That(session.Tick(10d), Is.True);
                    Assert.That(session.Time, Is.EqualTo(ClothPreviewSession.DefaultMaxStep * 2f).Within(1e-6f));
                }
                finally
                {
                    session.Dispose();
                }

                Assert.That(rig.Root.GetComponent<ClothDeformer>(), Is.Null);
                Assert.That(rig.Renderer.forceRenderingOff, Is.False);
            }
        }
    }
}
