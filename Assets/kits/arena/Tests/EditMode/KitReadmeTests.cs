using System.IO;
using Arena.Editor;
using NUnit.Framework;

namespace Arena.Tests
{
    // README の導入の手順が指す版が、キットの package.json と合っているかだけを確かめる。
    public sealed class KitReadmeTests
    {
        // このリポジトリではキットが Assets の下にあり、パッケージとして入れたプロジェクトでは Packages の下にあるので、両方を探す。
        private const string _repositoryKit = "Assets/kits/arena";

        [Test]
        public void TheReadmeInstallsTheVersionsOfThePackages()
        {
            var readme = ReadReadme();
            var package = File.ReadAllText(Path.Combine(KitFolder(), "package.json"));

            Assert.That(package, Does.Contain("\"version\": \"0.1.0\""));
            Assert.That(package, Does.Contain("\"com.omnistove.game-kit\": \"0.2.0\""));
            Assert.That(readme, Does.Contain("path=/Assets/kits/arena#v0.1.0"));
        }

        private static string KitFolder()
        {
            var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(SceneBuilder).Assembly);
            return package != null ? package.resolvedPath : _repositoryKit;
        }

        private static string ReadReadme()
        {
            var path = Path.Combine(KitFolder(), "README.md");
            if (!File.Exists(path))
            {
                Assert.Ignore("the Arena Robot Battle Kit README is not at " + path);
            }

            return File.ReadAllText(path);
        }
    }
}
