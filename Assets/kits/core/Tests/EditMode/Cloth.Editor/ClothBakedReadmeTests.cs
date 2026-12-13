using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;

namespace GameKit.Cloth.Editor.Tests
{
    // README の焼いた布を流す手順が名指しするメニュー・メソッド・引数・キー・欄・ログの印が、コードに実在するかだけを見る。
    public sealed class ClothBakedReadmeTests
    {
        private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic;

        [Test]
        public void TheBakingStepsNameWhatExists()
        {
            var readme = ReadReadme();

            Assert.That(readme, Does.Contain("`" + LastSegment(ClothBakeMenu.MenuPath) + "`"));
            Assert.That(readme, Does.Contain("`" + LastSegment(ClothDctMenu.MenuPath) + "`"));
            Assert.That(readme, Does.Contain("-executeMethod " + typeof(ClothBakeCommandLine).FullName + "." + nameof(ClothBakeCommandLine.Run)));
            Assert.That(readme, Does.Contain("-executeMethod " + typeof(ClothDctCommandLine).FullName + "." + nameof(ClothDctCommandLine.Run)));
            Assert.That(readme, Does.Contain(ClothBakeCommandLine.TargetArgument + " "));
            Assert.That(readme, Does.Contain(ClothBakeCommandLine.OutArgument + " "));
            Assert.That(readme, Does.Contain(ClothBakeCommandLine.SpecArgument + " "));
            Assert.That(readme, Does.Contain(ClothDctCommandLine.SourceArgument + " "));
            Assert.That(readme, Does.Contain(ClothDctCommandLine.OutArgument + " "));
            Assert.That(readme, Does.Contain(ClothDctCommandLine.ToleranceArgument + " "));
            Assert.That(readme, Does.Contain("_" + ClothBaker.BakedFileSuffix + ".asset"));
            Assert.That(readme, Does.Contain("_" + ClothDctCompressor.OutSuffix + ".asset"));
            Assert.That(readme, Does.Contain("`" + ClothBaker.LogTag + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(ClothDeformer) + "`"));
        }

        [Test]
        public void TheSpecKeysAreFieldsOfTheBakeSpec()
        {
            var readme = ReadReadme();

            foreach (var key in new[] { "_frameRate", "_duration", "_warmUpSeconds", "_toleranceMillimeters", "_texelLayout" })
            {
                Assert.That(readme, Does.Contain("`" + key + "`"), key);
                Assert.That(typeof(ClothBakeSpec).GetField(key, Fields), Is.Not.Null, key);
            }

            Assert.That((int)ClothTexelLayoutKind.Linear, Is.EqualTo(0));
            Assert.That((int)ClothTexelLayoutKind.GeometryImage, Is.EqualTo(1));
        }

        [Test]
        public void ThePlayerStepsNameItsComponentAndFields()
        {
            var readme = ReadReadme();

            Assert.That(readme, Does.Contain("`" + ObjectNames.NicifyVariableName(nameof(ClothBakedPlayer)) + "`"));
            foreach (var field in new[] { "_clip", "_compressedClip", "_playback" })
            {
                Assert.That(typeof(ClothBakedPlayer).GetField(field, Fields), Is.Not.Null, field);
                Assert.That(readme, Does.Contain("`" + ObjectNames.NicifyVariableName(field) + "`"), field);
            }
        }

        [Test]
        public void TheLodStepNamesTheKeyAndFieldsAndItsJsonReads()
        {
            const string json = "{ \"_frameRate\": 30, \"_duration\": 2, \"_lod\": { \"_levels\": [ { \"_ratio\": 0.5, \"_maxError\": 0.01 } ] } }";
            var readme = ReadReadme();

            Assert.That(readme, Does.Contain("`_lod`"));
            Assert.That(typeof(ClothBakeSpec).GetField("_lod", Fields), Is.Not.Null);
            Assert.That(typeof(ClothPlaybackSpec).GetField("_lodTransitionHeights", Fields), Is.Not.Null);
            Assert.That(readme, Does.Contain("`" + ObjectNames.NicifyVariableName("_lodTransitionHeights") + "`"));
            Assert.That(readme, Does.Contain(json));

            var spec = ClothBakeCommandLine.ParseSpec(json, "README");

            Assert.That(spec.MakesLods, Is.True);
            Assert.That(spec.Lod.Levels.Count, Is.EqualTo(1));
            Assert.That(spec.Lod.Levels[0].Ratio, Is.EqualTo(0.5f));
        }

        [Test]
        public void TheDemoStepNamesItsMenuAndMethod()
        {
            var readme = ReadReadme();

            Assert.That(readme, Does.Contain("`" + ClothDemoBuilder.MenuPath.Replace("/", " > ") + "`"));
            Assert.That(readme, Does.Contain("-executeMethod " + typeof(ClothDemoBuilder).FullName + "." + nameof(ClothDemoBuilder.Build)));
        }

        private static string LastSegment(string menuPath)
        {
            return menuPath.Substring(menuPath.LastIndexOf('/') + 1);
        }

        private static string ReadReadme()
        {
            for (var directory = new DirectoryInfo(Directory.GetCurrentDirectory()); directory != null; directory = directory.Parent)
            {
                var path = Path.Combine(directory.FullName, "Assets", "kits", "core", "README.md");
                if (File.Exists(path))
                {
                    return File.ReadAllText(path);
                }
            }

            Assert.Ignore("Assets/kits/core/README.md exists only in the game-kit repository, not in a project that installs the package");
            return null;
        }
    }
}
