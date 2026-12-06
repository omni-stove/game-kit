using System.IO;
using Brawler.Core;
using Brawler.Editor;
using Brawler.Runtime;
using NUnit.Framework;

namespace Brawler.Tests
{
    public sealed class SceneBuilderEntryTests
    {
        // このリポジトリではキットが Assets の下にあり、パッケージとして入れたプロジェクトでは Packages の下にあるので、両方を探す。
        private const string RepositoryKit = "Assets/kits/brawler";

        [Test]
        public void TheMenuAndTheEntryExist()
        {
            Assert.That(SceneBuilder.MenuPath, Is.EqualTo("Tools/Game Kit/Brawler/Build Scene"));
            Assert.That(typeof(SceneBuilder).GetMethod(nameof(SceneBuilder.BuildFromMenu), System.Type.EmptyTypes)
                .GetCustomAttributes(typeof(UnityEditor.MenuItem), false), Is.Not.Empty);
            Assert.That(typeof(SceneBuilder).GetMethod(nameof(SceneBuilder.Build), System.Type.EmptyTypes), Is.Not.Null);
        }

        [Test]
        public void TheKitFilesExist()
        {
            foreach (var file in new[] { ResourcePaths.StagesFile, ResourcePaths.EnemiesFile, ResourcePaths.MovesFile, ResourcePaths.TuningFile })
            {
                Assert.That(File.Exists(Path.Combine(KitFolder(), "Resources", ResourcePaths.Folder, file + ".json")), Is.True, file);
            }
        }

        [Test]
        public void ThePressedKeysAreBound()
        {
            var input = Read("Resources/" + ResourcePaths.InputActionsPath + ".json");

            foreach (var key in new[] { "w", "a", "s", "d", "upArrow", "downArrow", "leftArrow", "rightArrow", "leftShift", "j", "k", "space", "u", "l", "enter" })
            {
                Assert.That(input, Does.Contain("\"<Keyboard>/" + key + "\""), key);
            }

            foreach (var control in new[] { "leftStick", "dpad", "rightShoulder", "buttonWest", "buttonSouth", "buttonEast", "buttonNorth", "start" })
            {
                Assert.That(input, Does.Contain("\"<Gamepad>/" + control + "\""), control);
            }
        }

        private static string KitFolder()
        {
            var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(Bootstrap).Assembly);
            return package != null ? package.resolvedPath : RepositoryKit;
        }

        private static string Read(string relative)
        {
            var path = Path.Combine(KitFolder(), relative);
            if (!File.Exists(path))
            {
                Assert.Ignore("the Brawler Kit file is not at " + path);
            }

            return File.ReadAllText(path);
        }
    }
}
