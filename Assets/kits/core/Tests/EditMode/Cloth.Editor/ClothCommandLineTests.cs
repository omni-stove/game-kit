using System;
using NUnit.Framework;

namespace GameKit.Cloth.Editor.Tests
{
    public sealed class ClothCommandLineTests
    {
        [Test]
        public void TheTargetPresetAndOutAreRead()
        {
            var command = ClothCommandLine.Parse(new[]
            {
                "Unity", "-batchmode",
                "-clothTarget", "Assets\\Models\\Avatar.prefab",
                "-clothPreset", "skirt",
                "-clothOut", "Assets/Cloth/Avatar_skirt.asset",
            });

            Assert.That(command.TargetPath, Is.EqualTo("Assets/Models/Avatar.prefab"));
            Assert.That(command.PresetId, Is.EqualTo("skirt"));
            Assert.That(command.OutPath, Is.EqualTo("Assets/Cloth/Avatar_skirt.asset"));
            Assert.That(command.RendererPath, Is.Null);
        }

        [Test]
        public void TheRendererPathIsOptional()
        {
            var command = ClothCommandLine.Parse(new[]
            {
                "-clothTarget", "Assets/Avatar.prefab", "-clothPreset", "hair", "-clothOut", "Assets/Hair.asset", "-clothRenderer", "Body/Hair",
            });

            Assert.That(command.RendererPath, Is.EqualTo("Body/Hair"));
        }

        [Test]
        public void AMissingPresetIsAnError()
        {
            Assert.Throws<ArgumentException>(() => ClothCommandLine.Parse(new[]
            {
                "-clothTarget", "Assets/Avatar.prefab", "-clothOut", "Assets/Skirt.asset",
            }));
        }

        [Test]
        public void AnOptionWithoutAValueIsAnError()
        {
            Assert.Throws<ArgumentException>(() => ClothCommandLine.Parse(new[]
            {
                "-clothTarget", "Assets/Avatar.prefab", "-clothPreset", "-clothOut", "Assets/Skirt.asset",
            }));
        }

        [Test]
        public void ARepeatedOptionIsAnError()
        {
            Assert.Throws<ArgumentException>(() => ClothCommandLine.Parse(new[]
            {
                "-clothTarget", "Assets/A.prefab", "-clothTarget", "Assets/B.prefab", "-clothPreset", "skirt", "-clothOut", "Assets/Skirt.asset",
            }));
        }

        [TestCase("Skirt.asset")]
        [TestCase("Assets/Skirt.prefab")]
        [TestCase("Assets/../Skirt.asset")]
        [TestCase("Assets//Skirt.asset")]
        [TestCase("Packages/com.example/Skirt.asset")]
        public void AnOutPathOutsideAssetsOrNotAnAssetIsAnError(string outPath)
        {
            Assert.Throws<ArgumentException>(() => ClothCommandLine.Parse(new[]
            {
                "-clothTarget", "Assets/Avatar.prefab", "-clothPreset", "skirt", "-clothOut", outPath,
            }));
        }

        [Test]
        public void TheFileNameJoinsTheMeshAndThePreset()
        {
            Assert.That(ClothAssetPaths.FileNameFor("Body", "skirt"), Is.EqualTo("Body_skirt.asset"));
            Assert.That(ClothAssetPaths.FileNameFor("A/B", "skirt"), Is.EqualTo("A_B_skirt.asset"));
        }
    }
}
