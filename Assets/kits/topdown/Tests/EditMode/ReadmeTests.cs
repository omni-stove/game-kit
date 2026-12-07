using System.IO;
using NUnit.Framework;
using TopDown.Editor;

namespace TopDown.Tests
{
    public sealed class ReadmeTests
    {
        [Test]
        public void TheReadmeInstallsTheCoreFirstAtTheVersionTheKitNeeds()
        {
            var readme = File.ReadAllText(PathOf("README.md"));
            var package = File.ReadAllText(PathOf("package.json"));

            Assert.That(package, Does.Contain("\"version\": \"0.1.0\""));
            Assert.That(package, Does.Contain("\"com.omnistove.game-kit\": \"0.2.0\""));
            var core = readme.IndexOf("path=/Assets/kits/core#v0.2.0", System.StringComparison.Ordinal);
            var kit = readme.IndexOf("path=/Assets/kits/topdown#v0.1.0", System.StringComparison.Ordinal);
            Assert.That(core, Is.GreaterThanOrEqualTo(0));
            Assert.That(kit, Is.GreaterThan(core), "the core is added before the kit");
        }

        [Test]
        public void TheReadmeNamesTheSceneBuilderThatExists()
        {
            var readme = File.ReadAllText(PathOf("README.md"));

            Assert.That(readme, Does.Contain("`" + SceneBuilder.MenuPath.Replace("/", " > ") + "`"));
            Assert.That(readme, Does.Contain("`" + SceneBuilder.DefaultScenePath + "`"));
            Assert.That(readme, Does.Contain("-executeMethod " + typeof(SceneBuilder).FullName + "." + nameof(SceneBuilder.Build) + " "));
            Assert.That(readme, Does.Contain(SceneBuilder.ScenePathArgument + " " + SceneBuilder.DefaultScenePath));
        }

        // Unity はプロジェクトのルートで走らせるが、パッケージとして入れたプロジェクトには Assets/kits/topdown が無いので、見つからなければ飛ばす。
        private static string PathOf(string file)
        {
            for (var directory = new DirectoryInfo(Directory.GetCurrentDirectory()); directory != null; directory = directory.Parent)
            {
                var path = Path.Combine(directory.FullName, "Assets", "kits", "topdown", file);
                if (File.Exists(path))
                {
                    return path;
                }
            }

            Assert.Ignore("Assets/kits/topdown exists only in the game-kit repository, not in a project that installs the package");
            return null;
        }
    }
}
