using System.IO;
using NUnit.Framework;
using Tactics.Editor;

namespace Tactics.Tests
{
    public sealed class PackageTests
    {
        [Test]
        public void ThePackageListsTheDemoSample()
        {
            var package = Read("package.json");

            Assert.That(package, Does.Contain("\"path\": \"Samples~/Demo\""));
            Assert.That(package, Does.Contain("\"displayName\": \"Demo\""));
        }

        // README の手順が名指しするメニュー・メソッド・引数・保存先が、コードにあるかだけを見る。
        [Test]
        public void TheReadmeNamesTheSceneBuilderThatExists()
        {
            var readme = Read("README.md");

            Assert.That(readme, Does.Contain("`com.omnistove.game-kit`"));
            Assert.That(readme, Does.Contain("`" + SceneBuilder.MenuPath.Replace("/", " > ") + "`"));
            Assert.That(readme, Does.Contain("`" + SceneBuilder.DefaultScenePath + "`"));
            Assert.That(readme, Does.Contain(typeof(SceneBuilder).FullName + "." + nameof(SceneBuilder.Build)));
            Assert.That(readme, Does.Contain(SceneBuilder.ScenePathArgument + " " + SceneBuilder.DefaultScenePath));
        }

        private static string Read(string relative)
        {
            var path = Path.Combine(KitRoot(), relative);
            Assert.That(File.Exists(path), Is.True, path);
            return File.ReadAllText(path);
        }

        private static string KitRoot()
        {
            for (var directory = new DirectoryInfo(Directory.GetCurrentDirectory()); directory != null; directory = directory.Parent)
            {
                var root = Path.Combine(directory.FullName, "Assets", "kits", "tactics");
                if (File.Exists(Path.Combine(root, "package.json")))
                {
                    return root;
                }
            }

            Assert.Ignore("Assets/kits/tactics exists only in the game-kit repository, not in a project that installs the package");
            return null;
        }
    }
}
