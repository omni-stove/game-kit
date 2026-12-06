using System.IO;
using NUnit.Framework;
using RailShooter.Editor;
using RailShooter.Runtime;

namespace RailShooter.Tests
{
    public sealed class SceneBuilderEntryTests
    {
        // このリポジトリではキットが Assets の下にあり、パッケージとして入れたプロジェクトでは Packages の下にあるので、両方を探す。
        private const string RepositoryKit = "Assets/kits/railshooter";

        [Test]
        public void TheMenuAndTheEntryExist()
        {
            Assert.That(SceneBuilder.MenuPath, Is.EqualTo("Tools/Game Kit/Rail Shooter/Build Scene"));
            Assert.That(typeof(SceneBuilder).GetMethod(nameof(SceneBuilder.Build), System.Type.EmptyTypes), Is.Not.Null);
        }

        [Test]
        public void ThePressedKeysAreBound()
        {
            var input = Read("Resources/" + ResourcePaths.InputActionsPath + ".json");

            foreach (var key in new[] { "w", "a", "s", "d", "upArrow", "downArrow", "leftArrow", "rightArrow", "j", "space", "leftShift", "leftCtrl", "enter" })
            {
                Assert.That(input, Does.Contain("\"<Keyboard>/" + key + "\""), key);
            }

            foreach (var control in new[] { "delta", "leftButton", "rightButton" })
            {
                Assert.That(input, Does.Contain("\"<Mouse>/" + control + "\""), control);
            }

            foreach (var control in new[] { "leftStick", "rightStick", "buttonSouth", "buttonEast", "rightTrigger", "leftTrigger", "start" })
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
                Assert.Ignore("the Rail Shooter Kit file is not at " + path);
            }

            return File.ReadAllText(path);
        }
    }
}
