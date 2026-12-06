using System.IO;
using NUnit.Framework;
using Shmup.Editor;
using Shmup.Runtime;

namespace Shmup.Tests
{
    // README の「遊ぶ」の手順が名指すメニュー・入口・引数・部品・キーが実在するかだけを見る。
    public sealed class SceneBuilderReadmeTests
    {
        // このリポジトリではキットが Assets の下にあり、パッケージとして入れたプロジェクトでは Packages の下にあるので、両方を探す。
        private const string RepositoryKit = "Assets/kits/shmup";

        [Test]
        public void ThePlayStepsNameTheMenuAndTheEntryThatExist()
        {
            var readme = Read("README.md");

            Assert.That(SceneBuilder.MenuPath, Is.EqualTo("Tools/Game Kit/Shmup/Build Scene"));
            Assert.That(readme, Does.Contain("`" + SceneBuilder.MenuPath.Replace("/", " > ") + "`"));
            Assert.That(typeof(SceneBuilder).GetMethod(nameof(SceneBuilder.Build), System.Type.EmptyTypes), Is.Not.Null);
            Assert.That(readme, Does.Contain("-executeMethod " + typeof(SceneBuilder).FullName + "." + nameof(SceneBuilder.Build) + "`"));
            Assert.That(readme, Does.Contain("`" + SceneBuilder.ScenePathArgument + " "));
        }

        [Test]
        public void TheReplaceStepsNameTheBuiltObjectAndItsSlots()
        {
            var readme = Read("README.md");

            Assert.That(readme, Does.Contain("`" + SceneBuilder.BootstrapName + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(Bootstrap) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(Bootstrap.Look) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(Bootstrap.Sounds) + "`"));
        }

        [Test]
        public void ThePressedKeysAreBound()
        {
            var input = Read("Resources/" + ResourcePaths.InputActionsPath + ".json");

            foreach (var key in new[] { "upArrow", "w", "a", "s", "d", "z", "leftShift", "x", "r" })
            {
                Assert.That(input, Does.Contain("\"<Keyboard>/" + key + "\""), key);
            }

            foreach (var control in new[] { "leftStick", "dpad", "buttonSouth", "rightShoulder", "buttonEast", "start" })
            {
                Assert.That(input, Does.Contain("\"<Gamepad>/" + control + "\""), control);
            }
        }

        private static string Read(string relative)
        {
            var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(Bootstrap).Assembly);
            var folder = package != null ? package.resolvedPath : RepositoryKit;
            var path = Path.Combine(folder, relative);
            if (!File.Exists(path))
            {
                Assert.Ignore("the Shmup Kit file is not at " + path);
            }

            return File.ReadAllText(path);
        }
    }
}
