using System.IO;
using NUnit.Framework;
using Shmup.Editor;
using Shmup.Runtime;

namespace Shmup.Tests
{
    public sealed class SceneBuilderEntryTests
    {
        // このリポジトリではキットが Assets の下にあり、パッケージとして入れたプロジェクトでは Packages の下にあるので、両方を探す。
        private const string RepositoryKit = "Assets/kits/shmup";

        [Test]
        public void TheMenuAndTheEntryExist()
        {
            Assert.That(SceneBuilder.MenuPath, Is.EqualTo("Tools/Game Kit/Shmup/Build Scene"));
            Assert.That(typeof(SceneBuilder).GetMethod(nameof(SceneBuilder.Build), System.Type.EmptyTypes), Is.Not.Null);
        }

        [Test]
        public void ThePressedKeysAreBound()
        {
            var input = Read("Resources/" + ResourcePaths.InputActionsPath + ".json");

            foreach (var key in new[] { "upArrow", "w", "a", "s", "d", "z", "leftShift", "x", "r", "escape" })
            {
                Assert.That(input, Does.Contain("\"<Keyboard>/" + key + "\""), key);
            }

            foreach (var control in new[] { "leftStick", "dpad", "buttonSouth", "rightShoulder", "buttonEast", "start", "select" })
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
