using System.IO;
using GameKit.Runtime.Universal.Editor;
using NUnit.Framework;

namespace GameKit.Runtime.Universal.Tests
{
    // README の放射状ブラーの手順が名指しするメニュー・メソッド・項目が、コードに実在するかだけを見る。
    public sealed class RadialBlurReadmeTests
    {
        [Test]
        public void TheRadialBlurStepsNameWhatExists()
        {
            var readme = ReadReadme();

            Assert.That(readme, Does.Contain("`" + RadialBlurFeatureInstaller.MenuPath.Replace("/", " > ") + "`"));
            Assert.That(readme, Does.Contain("-executeMethod " + typeof(RadialBlurFeatureInstaller).FullName + "." + nameof(RadialBlurFeatureInstaller.InstallAll)));
            Assert.That(readme, Does.Contain("`" + RadialBlurFeatureInstaller.LogTag + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(RadialBlurFeature) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(RadialBlurVolume.intensity) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(RadialBlurVolume.center) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(RadialBlurVolume.sampleCount) + "`"));
            Assert.That(readme, Does.Contain("`Max Length`"));
            Assert.That(typeof(RadialBlurFeature).GetField("_maxLength", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic), Is.Not.Null);
            Assert.That(readme, Does.Contain("`Add Override > Game Kit > Radial Blur`"));
            Assert.That(typeof(RadialBlurVolume).GetCustomAttributes(typeof(UnityEngine.Rendering.VolumeComponentMenu), false), Has.Length.EqualTo(1));
            Assert.That(((UnityEngine.Rendering.VolumeComponentMenu)typeof(RadialBlurVolume).GetCustomAttributes(typeof(UnityEngine.Rendering.VolumeComponentMenu), false)[0]).menu, Is.EqualTo("Game Kit/Radial Blur"));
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
