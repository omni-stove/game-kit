using System.IO;
using System.Reflection;
using GameKit.Core;
using GameKit.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GameKit.Editor.Tests
{
    // README のノイズを使う手順が名指しするメニュー・メソッド・引数・欄・ログの印と、THIRD_PARTY_NOTICES の節が実在するかだけを見る。
    public sealed class NoiseReadmeTests
    {
        private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic;
        private const string ExampleJson = "{ \"seed\": 1337, \"root\": { \"type\": \"FBm\", \"octaves\": 4, \"source\": { \"type\": \"OpenSimplex2\", \"frequency\": 0.02 } } }";

        [Test]
        public void TheBakingStepsNameWhatExists()
        {
            var readme = ReadKitFile("README.md");

            Assert.That(readme, Does.Contain("`" + NoisePreviewBaker.MenuPath.Replace("/", " > ") + "`"));
            Assert.That(readme, Does.Contain("-executeMethod " + typeof(NoisePreviewBaker).FullName + "." + nameof(NoisePreviewBaker.BakeFromCommandLine)));
            Assert.That(readme, Does.Contain(NoisePreviewBaker.SettingArgument + " "));
            Assert.That(readme, Does.Contain(NoisePreviewBaker.OutArgument + " "));
            Assert.That(readme, Does.Contain("`" + NoisePreviewBaker.LogTag + "`"));
            Assert.That(readme, Does.Contain("`<設定の名前>" + NoisePreviewBaker.PngExtension + "`"));
        }

        [Test]
        public void TheSettingStepsNameItsMenuAndFields()
        {
            var readme = ReadKitFile("README.md");
            var menu = typeof(NoiseSetting).GetCustomAttribute<CreateAssetMenuAttribute>();

            Assert.That(menu, Is.Not.Null);
            Assert.That(readme, Does.Contain("`Assets > Create > " + menu.menuName.Replace("/", " > ") + "`"));
            foreach (var field in new[] { "_spec", "_previewWidth", "_previewHeight", "_previewOrigin", "_previewUnitsPerPixel", "_previewRange" })
            {
                Assert.That(typeof(NoiseSetting).GetField(field, Fields), Is.Not.Null, field);
                Assert.That(readme, Does.Contain("`" + ObjectNames.NicifyVariableName(field) + "`"), field);
            }
        }

        [Test]
        public void TheExampleJsonIsInTheReadmeAndReads()
        {
            Assert.That(ReadKitFile("README.md"), Does.Contain(ExampleJson));

            var spec = NoiseJson.Parse(ExampleJson, "README");

            Assert.That(spec.Seed, Is.EqualTo(1337));
            Assert.That(spec.Root, Is.InstanceOf<NoiseFractalSpec>());
        }

        [Test]
        public void TheNoticesCarryTheFastNoiseLiteLicense()
        {
            var notices = ReadKitFile("THIRD_PARTY_NOTICES.md");

            Assert.That(notices, Does.Contain("## FastNoise Lite"));
            Assert.That(notices, Does.Contain("Copyright(c) 2023 Jordan Peck"));
            Assert.That(notices, Does.Contain("`Scripts/Core/Noise`"));
        }

        private static string ReadKitFile(string fileName)
        {
            for (var directory = new DirectoryInfo(Directory.GetCurrentDirectory()); directory != null; directory = directory.Parent)
            {
                var path = Path.Combine(directory.FullName, "Assets", "kits", "core", fileName);
                if (File.Exists(path))
                {
                    return File.ReadAllText(path);
                }
            }

            Assert.Ignore($"Assets/kits/core/{fileName} exists only in the game-kit repository, not in a project that installs the package");
            return null;
        }
    }
}
