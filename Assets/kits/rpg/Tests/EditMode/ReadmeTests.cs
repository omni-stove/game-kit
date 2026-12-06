using System.IO;
using NUnit.Framework;
using Rpg.Runtime;

namespace Rpg.Tests
{
    // README の手順が名指す部品とキーが実在するかだけを見る。
    public sealed class ReadmeTests
    {
        [Test]
        public void TheFieldStepsNameTheBootstrapAndTheBoundKeys()
        {
            var readme = Read("README.md");

            Assert.That(readme, Does.Contain("`" + typeof(Bootstrap).FullName + "`"));

            var input = Read("Resources/" + ResourcePaths.InputActionsPath + ".json");
            foreach (var key in new[] { "w", "a", "s", "d", "upArrow", "enter", "space", "e" })
            {
                Assert.That(input, Does.Contain("\"<Keyboard>/" + key + "\""), key);
            }

            Assert.That(input, Does.Contain("\"<Gamepad>/leftStick\""));
            Assert.That(input, Does.Contain("\"<Gamepad>/dpad\""));
            Assert.That(input, Does.Contain("\"<Gamepad>/buttonSouth\""));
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
                var root = Path.Combine(directory.FullName, "Assets", "kits", "rpg");
                if (File.Exists(Path.Combine(root, "package.json")))
                {
                    return root;
                }
            }

            Assert.Ignore("Assets/kits/rpg exists only in the game-kit repository, not in a project that installs the package");
            return null;
        }
    }
}
