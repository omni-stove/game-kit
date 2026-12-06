using System.IO;
using NUnit.Framework;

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
