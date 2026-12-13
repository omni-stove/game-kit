using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Cloth.Editor.Tests
{
    public sealed class ClothBakeCommandLineTests
    {
        [Test]
        public void TheTargetOutAndSpecAreRead()
        {
            var command = ClothBakeCommandLine.Parse(new[]
            {
                "Unity", "-batchmode",
                "-executeMethod", "GameKit.Cloth.Editor.ClothBakeCommandLine.Run",
                "-clothBakeTarget", "Assets\\Characters\\Flag.prefab",
                "-clothBakeOut", "Assets/Baked/Flag_baked.asset",
                "-clothBakeSpec", "Settings\\flag-bake.json",
            });

            Assert.That(command.TargetPath, Is.EqualTo("Assets/Characters/Flag.prefab"));
            Assert.That(command.OutPath, Is.EqualTo("Assets/Baked/Flag_baked.asset"));
            Assert.That(command.SpecPath, Is.EqualTo("Settings/flag-bake.json"));
        }

        [Test]
        public void TheEntryPointHasTheNameGivenToExecuteMethod()
        {
            Assert.That(typeof(ClothBakeCommandLine).FullName + "." + nameof(ClothBakeCommandLine.Run), Is.EqualTo("GameKit.Cloth.Editor.ClothBakeCommandLine.Run"));
        }

        [Test]
        public void ASceneCanBeTheTargetAndTheSpecIsOptional()
        {
            var command = ClothBakeCommandLine.Parse(new[]
            {
                "-clothBakeTarget", "Assets/GameKitClothDemo/ClothDemo.unity", "-clothBakeOut", "Assets/Skirt_baked.asset",
            });

            Assert.That(command.TargetPath, Is.EqualTo("Assets/GameKitClothDemo/ClothDemo.unity"));
            Assert.That(command.SpecPath, Is.Null);
        }

        [Test]
        public void AMissingTargetIsAnError()
        {
            Assert.Throws<ArgumentException>(() => ClothBakeCommandLine.Parse(new[] { "-clothBakeOut", "Assets/Skirt_baked.asset" }));
        }

        [Test]
        public void AMissingOutIsAnError()
        {
            Assert.Throws<ArgumentException>(() => ClothBakeCommandLine.Parse(new[] { "-clothBakeTarget", "Assets/Avatar.prefab" }));
        }

        [Test]
        public void NoArgumentsAreAnError()
        {
            Assert.Throws<ArgumentException>(() => ClothBakeCommandLine.Parse(new string[0]));
            Assert.Throws<ArgumentNullException>(() => ClothBakeCommandLine.Parse(null));
        }

        [Test]
        public void AnOptionWithoutAValueIsAnError()
        {
            Assert.Throws<ArgumentException>(() => ClothBakeCommandLine.Parse(new[]
            {
                "-clothBakeTarget", "Assets/Avatar.prefab", "-clothBakeOut", "Assets/Skirt_baked.asset", "-clothBakeSpec",
            }));
        }

        [TestCase("Assets/Avatar.fbx")]
        [TestCase("Assets/Avatar")]
        public void ATargetThatIsNotAPrefabOrSceneIsAnError(string target)
        {
            Assert.Throws<ArgumentException>(() => ClothBakeCommandLine.Parse(new[]
            {
                "-clothBakeTarget", target, "-clothBakeOut", "Assets/Skirt_baked.asset",
            }));
        }

        [TestCase("Skirt_baked.asset")]
        [TestCase("Assets/Skirt_baked.prefab")]
        [TestCase("Assets/../Skirt_baked.asset")]
        [TestCase("Packages/com.example/Skirt_baked.asset")]
        public void AnOutPathOutsideAssetsOrNotAnAssetIsAnError(string outPath)
        {
            Assert.Throws<ArgumentException>(() => ClothBakeCommandLine.Parse(new[]
            {
                "-clothBakeTarget", "Assets/Avatar.prefab", "-clothBakeOut", outPath,
            }));
        }

        [Test]
        public void WithoutASpecTheDefaultsAreUsed()
        {
            var spec = ClothBakeCommandLine.ReadSpec(null);

            Assert.That(spec.FrameRate, Is.EqualTo(ClothBakeSpec.DefaultFrameRate));
            Assert.That(spec.Duration, Is.EqualTo(ClothBakeSpec.DefaultDuration));
            Assert.That(spec.TexelLayout, Is.EqualTo(ClothBakeSpec.DefaultTexelLayout));
        }

        [Test]
        public void ASpecFileOverridesOnlyTheValuesItNames()
        {
            var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json");
            File.WriteAllText(path, "{\"_frameRate\":24,\"_duration\":0.5}");
            try
            {
                var spec = ClothBakeCommandLine.ReadSpec(path);

                Assert.That(spec.FrameRate, Is.EqualTo(24f));
                Assert.That(spec.Duration, Is.EqualTo(0.5f));
                Assert.That(spec.ToleranceMillimeters, Is.EqualTo(ClothBakeSpec.DefaultToleranceMillimeters));
                Assert.That(spec.TexelLayout, Is.EqualTo(ClothBakeSpec.DefaultTexelLayout));
                Assert.That(spec.FrameCount, Is.EqualTo(13));
            }
            finally
            {
                File.Delete(path);
            }
        }

        [Test]
        public void AMissingSpecFileIsAnError()
        {
            var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json");

            Assert.Throws<ArgumentException>(() => ClothBakeCommandLine.ReadSpec(path));
        }

        [TestCase("")]
        [TestCase("not json")]
        [TestCase("{\"_frameRate\":0}")]
        [TestCase("{\"_duration\":-1}")]
        public void ABadSpecIsAnError(string json)
        {
            Assert.Throws<ArgumentException>(() => ClothBakeCommandLine.ParseSpec(json, "test"));
        }

        [Test]
        public void BakingNeedsATargetAnOutAndASpec()
        {
            Assert.Throws<ArgumentException>(() => ClothBakeCommandLine.Bake(null, "Assets/Skirt_baked.asset", new ClothBakeSpec()));
            Assert.Throws<ArgumentException>(() => ClothBakeCommandLine.Bake("Assets/Avatar.prefab", null, new ClothBakeSpec()));
            Assert.Throws<ArgumentNullException>(() => ClothBakeCommandLine.Bake("Assets/Avatar.prefab", "Assets/Skirt_baked.asset", null));
        }

        [Test]
        public void ATargetThatIsNotThereIsAnError()
        {
            Assert.Throws<ArgumentException>(
                () => ClothBakeCommandLine.Bake("Assets/ClothBakeCommandLineTests_missing.prefab", "Assets/Skirt_baked.asset", new ClothBakeSpec()));
            Assert.Throws<ArgumentException>(
                () => ClothBakeCommandLine.Bake("Assets/ClothBakeCommandLineTests_missing.unity", "Assets/Skirt_baked.asset", new ClothBakeSpec()));
        }

        [Test]
        public void TheTargetMustHoldExactlyOneDeformer()
        {
            var none = new GameObject("None");
            var two = new GameObject("Two");
            try
            {
                var first = new GameObject("First", typeof(SkinnedMeshRenderer), typeof(ClothDeformer));
                first.transform.SetParent(two.transform, false);
                Assert.That(ClothBakeCommandLine.FindDeformer(new[] { two }, "target"), Is.SameAs(first.GetComponent<ClothDeformer>()));

                var second = new GameObject("Second", typeof(SkinnedMeshRenderer), typeof(ClothDeformer));
                second.transform.SetParent(two.transform, false);

                Assert.Throws<ArgumentException>(() => ClothBakeCommandLine.FindDeformer(new[] { none }, "target"));
                Assert.Throws<ArgumentException>(() => ClothBakeCommandLine.FindDeformer(new[] { two }, "target"));
            }
            finally
            {
                Object.DestroyImmediate(none);
                Object.DestroyImmediate(two);
            }
        }
    }
}
