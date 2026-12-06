using System.IO;
using GameKit.Runtime.Universal.Editor;
using NUnit.Framework;

namespace GameKit.Runtime.Universal.Tests
{
    // README の放射状ブラーを付ける手順が名指しするメニュー・メソッド・ログの印が、コードに実在するかだけを見る。
    public sealed class RadialBlurReadmeTests
    {
        [Test]
        public void TheRadialBlurStepsNameWhatExists()
        {
            var readme = ReadReadme();

            Assert.That(readme, Does.Contain("`" + RadialBlurFeatureInstaller.MenuPath.Replace("/", " > ") + "`"));
            Assert.That(readme, Does.Contain("-executeMethod " + typeof(RadialBlurFeatureInstaller).FullName + "." + nameof(RadialBlurFeatureInstaller.InstallAll)));
            Assert.That(readme, Does.Contain("`" + RadialBlurFeatureInstaller.LogTag + "`"));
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
