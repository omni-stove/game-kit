using System;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GameKit.Cloth.Editor.Tests
{
    public sealed class ClothPresetTests
    {
        [Test]
        public void EveryDefaultPresetIsValidAndKeysItsName()
        {
            foreach (var id in ClothPresetDefaults.Ids)
            {
                var preset = ClothPresetDefaults.Create(id);
                try
                {
                    Assert.DoesNotThrow(preset.Validate);
                    Assert.That(preset.Id, Is.EqualTo(id));
                    Assert.That(preset.DisplayNameKey, Does.StartWith("cloth.preset."));
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(preset);
                }
            }
        }

        [Test]
        public void TheDefaultsUseTheirOwnPinRules()
        {
            AssertRule(ClothPresetDefaults.SkirtId, ClothPinRule.Height, ClothPresetDefaults.SkirtPinThreshold);
            AssertRule(ClothPresetDefaults.HairId, ClothPinRule.BoneDistance, ClothPresetDefaults.HairPinThreshold);
            AssertRule(ClothPresetDefaults.JacketId, ClothPinRule.Height, ClothPresetDefaults.JacketPinThreshold);
        }

        [Test]
        public void AnUnknownDefaultIsAnError()
        {
            Assert.That(ClothPresetDefaults.Has("cape"), Is.False);
            Assert.Throws<ArgumentException>(() => ClothPresetDefaults.Create("cape"));
        }

        [Test]
        public void APresetWithoutAnIdIsInvalid()
        {
            var preset = ScriptableObject.CreateInstance<ClothPreset>();
            try
            {
                Assert.Throws<InvalidOperationException>(preset.Validate);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(preset);
            }
        }

        [Test]
        public void AnOutOfRangeReductionRatioIsInvalid()
        {
            var preset = ClothPresetDefaults.Create(ClothPresetDefaults.SkirtId);
            try
            {
                preset.ReductionRatio = 0f;

                Assert.Throws<InvalidOperationException>(preset.Validate);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(preset);
            }
        }

        [Test]
        public void AnAssetWinsOverTheDefaultWithTheSameId()
        {
            var asset = ClothPresetDefaults.Create(ClothPresetDefaults.SkirtId);
            try
            {
                asset.Pin.Threshold = 0.5f;

                Assert.That(ClothPresetLibrary.FindIn(new[] { asset }, ClothPresetDefaults.SkirtId), Is.SameAs(asset));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(asset);
            }
        }

        [Test]
        public void AnAssetCanAddANewId()
        {
            var asset = ScriptableObject.CreateInstance<ClothPreset>();
            try
            {
                asset.Id = "cape";
                asset.DisplayNameKey = "cloth.preset.cape";

                Assert.That(ClothPresetLibrary.FindIn(new[] { asset }, "cape"), Is.SameAs(asset));
                Assert.That(ClothPresetLibrary.IdsIn(new[] { asset }), Does.Contain("cape").And.Contain(ClothPresetDefaults.SkirtId));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(asset);
            }
        }

        [Test]
        public void TwoAssetsWithOneIdAreAnError()
        {
            var a = ClothPresetDefaults.Create(ClothPresetDefaults.HairId);
            var b = ClothPresetDefaults.Create(ClothPresetDefaults.HairId);
            try
            {
                Assert.Throws<InvalidOperationException>(() => ClothPresetLibrary.FindIn(new[] { a, b }, ClothPresetDefaults.HairId));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(a);
                UnityEngine.Object.DestroyImmediate(b);
            }
        }

        [Test]
        public void AnIdNoAssetOrDefaultHasIsAnError()
        {
            Assert.Throws<ArgumentException>(() => ClothPresetLibrary.FindIn(Array.Empty<ClothPreset>(), "cape"));
        }

        [Test]
        public void EveryDefaultIdHasAValidAssetInThePresetsFolder()
        {
            var folder = ClothPresetLibrary.DefaultPresetsFolder;
            Assert.That(folder, Does.EndWith("/Cloth.Editor/" + ClothPresetLibrary.PresetsFolderName));
            foreach (var id in ClothPresetDefaults.Ids)
            {
                var path = folder + "/" + id + ClothAssetPaths.AssetExtension;
                var preset = AssetDatabase.LoadAssetAtPath<ClothPreset>(path);

                Assert.That(preset, Is.Not.Null, path);
                Assert.That(preset.Id, Is.EqualTo(id));
                Assert.DoesNotThrow(preset.Validate);
                Assert.That(ClothPresetLibrary.Find(id), Is.SameAs(preset));
            }
        }

        [Test]
        public void WritingTheDefaultsAgainLeavesTheAssetsAsTheyAre()
        {
            Assert.That(ClothPresetLibrary.WriteDefaults(ClothPresetLibrary.DefaultPresetsFolder), Is.Empty);
        }

        private static void AssertRule(string id, ClothPinRule rule, float threshold)
        {
            var preset = ClothPresetDefaults.Create(id);
            try
            {
                Assert.That(preset.Pin.Rule, Is.EqualTo(rule));
                Assert.That(preset.Pin.Threshold, Is.EqualTo(threshold));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(preset);
            }
        }
    }
}
