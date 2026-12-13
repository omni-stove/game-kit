using System;
using NUnit.Framework;
using UnityEngine;

namespace GameKit.Meshes.Tests
{
    public sealed class MeshLodSpecTests
    {
        [Test]
        public void DefaultsComeFromTheConstants()
        {
            var spec = new MeshLodSpec();

            Assert.AreEqual(3, spec.Levels.Count);
            Assert.AreEqual(0.5f, spec.Levels[0].Ratio);
            Assert.AreEqual(0.01f, spec.Levels[0].MaxError);
            Assert.AreEqual(0.25f, spec.Levels[1].Ratio);
            Assert.AreEqual(0.02f, spec.Levels[1].MaxError);
            Assert.AreEqual(0.125f, spec.Levels[2].Ratio);
            Assert.AreEqual(0.05f, spec.Levels[2].MaxError);
            Assert.IsTrue(spec.OptimizeVertexCache);
            Assert.IsTrue(spec.OptimizeOverdraw);
            Assert.AreEqual(1.05f, spec.OverdrawThreshold);
            Assert.IsFalse(spec.OptimizeVertexFetch);
            Assert.IsFalse(spec.LockBorder);
            Assert.AreEqual("Plugins/Meshopt", spec.LibraryFolder);
        }

        [Test]
        public void FromJsonReadsEveryField()
        {
            var spec = MeshLodSpec.FromJson(
                "{\"_levels\":[{\"_ratio\":0.6,\"_maxError\":0.03},{\"_ratio\":0.2,\"_maxError\":0.1}]," +
                "\"_optimizeVertexCache\":false,\"_optimizeOverdraw\":false,\"_overdrawThreshold\":1.2," +
                "\"_optimizeVertexFetch\":true,\"_lockBorder\":true,\"_libraryFolder\":\"Native/Meshopt\"}",
                "test.json");

            Assert.AreEqual(2, spec.Levels.Count);
            Assert.AreEqual(0.6f, spec.Levels[0].Ratio);
            Assert.AreEqual(0.03f, spec.Levels[0].MaxError);
            Assert.AreEqual(0.2f, spec.Levels[1].Ratio);
            Assert.AreEqual(0.1f, spec.Levels[1].MaxError);
            Assert.IsFalse(spec.OptimizeVertexCache);
            Assert.IsFalse(spec.OptimizeOverdraw);
            Assert.AreEqual(1.2f, spec.OverdrawThreshold);
            Assert.IsTrue(spec.OptimizeVertexFetch);
            Assert.IsTrue(spec.LockBorder);
            Assert.AreEqual("Native/Meshopt", spec.LibraryFolder);
        }

        [Test]
        public void FromJsonKeepsTheDefaultsOfMissingFields()
        {
            var spec = MeshLodSpec.FromJson("{\"_lockBorder\":true}", "test.json");

            Assert.IsTrue(spec.LockBorder);
            Assert.AreEqual(3, spec.Levels.Count);
            Assert.AreEqual(0.125f, spec.Levels[2].Ratio);
            Assert.AreEqual(1.05f, spec.OverdrawThreshold);
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase("{\"_levels\":[]}")]
        [TestCase("{\"_levels\":[{\"_ratio\":0,\"_maxError\":0.01}]}")]
        [TestCase("{\"_levels\":[{\"_ratio\":1.5,\"_maxError\":0.01}]}")]
        [TestCase("{\"_levels\":[{\"_ratio\":0.5,\"_maxError\":-0.1}]}")]
        [TestCase("{\"_levels\":[{\"_ratio\":0.5,\"_maxError\":2}]}")]
        [TestCase("{\"_overdrawThreshold\":0.5}")]
        [TestCase("{\"_libraryFolder\":\"\"}")]
        public void FromJsonRejectsValuesOutOfRange(string json)
        {
            var e = Assert.Throws<ArgumentException>(() => MeshLodSpec.FromJson(json, "bad.json"));

            StringAssert.Contains("'bad.json'", e.Message);
        }

        [Test]
        public void FromJsonRejectsTooManyLevels()
        {
            var levels = new string[MeshLodSpec.MaxLevelCount + 1];
            for (var i = 0; i < levels.Length; i++)
            {
                levels[i] = "{\"_ratio\":0.5,\"_maxError\":0.01}";
            }

            var e = Assert.Throws<ArgumentException>(() => MeshLodSpec.FromJson("{\"_levels\":[" + string.Join(",", levels) + "]}", "many.json"));

            StringAssert.Contains($"needs 1 to {MeshLodSpec.MaxLevelCount} LOD levels, but has {MeshLodSpec.MaxLevelCount + 1}", e.Message);
        }

        [Test]
        public void ToJsonReadsBackTheSameSpec()
        {
            var spec = new MeshLodSpec { LockBorder = true, OverdrawThreshold = 1.5f };
            spec.SetLevels(new[] { new MeshLodLevel(0.4f, 0.02f) });

            var read = MeshLodSpec.FromJson(spec.ToJson(), "round-trip");

            Assert.AreEqual(1, read.Levels.Count);
            Assert.AreEqual(0.4f, read.Levels[0].Ratio);
            Assert.AreEqual(0.02f, read.Levels[0].MaxError);
            Assert.IsTrue(read.LockBorder);
            Assert.AreEqual(1.5f, read.OverdrawThreshold);
        }

        [Test]
        public void SettingHoldsASpecThatClonesApart()
        {
            var setting = ScriptableObject.CreateInstance<MeshLodSetting>();
            try
            {
                setting.Spec.SetLevels(new[] { new MeshLodLevel(0.3f, 0.04f) });
                var clone = setting.Spec.Clone();
                setting.Spec.SetLevels(new[] { new MeshLodLevel(0.9f, 0f) });

                Assert.AreEqual(1, clone.Levels.Count);
                Assert.AreEqual(0.3f, clone.Levels[0].Ratio);
                Assert.AreEqual(0.04f, clone.Levels[0].MaxError);
                Assert.AreEqual(0.9f, setting.Spec.Levels[0].Ratio);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(setting);
            }
        }

        [Test]
        public void SettingRejectsANullSpec()
        {
            var setting = ScriptableObject.CreateInstance<MeshLodSetting>();
            try
            {
                Assert.Throws<ArgumentNullException>(() => setting.Spec = null);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(setting);
            }
        }

        [Test]
        public void SetLevelsCopiesTheLevels()
        {
            var level = new MeshLodLevel(0.5f, 0.01f);
            var spec = new MeshLodSpec();
            spec.SetLevels(new[] { level });

            level.Ratio = 0.1f;

            Assert.AreEqual(0.5f, spec.Levels[0].Ratio);
        }

        [Test]
        public void EmptyHasNoLevelsAndDoesNotValidate()
        {
            var spec = MeshLodSpec.Empty();

            Assert.IsTrue(spec.IsEmpty);
            Assert.AreEqual(0, spec.Levels.Count);
            Assert.AreEqual("Plugins/Meshopt", spec.LibraryFolder);
            Assert.IsFalse(new MeshLodSpec().IsEmpty);
            Assert.Throws<ArgumentException>(spec.Validate);
        }

        [Test]
        public void LevelRejectsOutOfRangeValues()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new MeshLodLevel(0f, 0.01f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new MeshLodLevel(float.NaN, 0.01f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new MeshLodLevel(0.5f, float.NaN));
            Assert.DoesNotThrow(() => new MeshLodLevel(1f, 0f));
        }
    }
}
