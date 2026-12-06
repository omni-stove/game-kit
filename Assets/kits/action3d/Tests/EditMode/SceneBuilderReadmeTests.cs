using System.IO;
using Action3D.Editor;
using Action3D.Runtime;
using NUnit.Framework;

namespace Action3D.Tests
{
    // README の「遊ぶ」「差し替える」の手順が名指すメニュー・入口・引数・部品・ファイル・キーが実在するかだけを見る。
    public sealed class SceneBuilderReadmeTests
    {
        // このリポジトリではキットが Assets の下にあり、パッケージとして入れたプロジェクトでは Packages の下にあるので、両方を探す。
        private const string RepositoryKit = "Assets/kits/action3d";

        [Test]
        public void ThePlayStepsNameTheMenuAndTheEntryThatExist()
        {
            var readme = Read("README.md");

            Assert.That(SceneBuilder.MenuPath, Is.EqualTo("Tools/Game Kit/Action 3D/Build Scene"));
            Assert.That(readme, Does.Contain("`" + SceneBuilder.MenuPath.Replace("/", " > ") + "`"));
            Assert.That(typeof(SceneBuilder).GetMethod(nameof(SceneBuilder.Build), System.Type.EmptyTypes), Is.Not.Null);
            Assert.That(readme, Does.Contain("-executeMethod " + typeof(SceneBuilder).FullName + "." + nameof(SceneBuilder.Build) + "`"));
            Assert.That(readme, Does.Contain("`" + SceneBuilder.ScenePathArgument + " "));
            Assert.That(readme, Does.Contain("`" + Action3D.Core.Log.Tag + "`"));
        }

        [Test]
        public void TheReplaceStepsNameTheBuiltObjectItsSlotsAndTheFiles()
        {
            var readme = Read("README.md");

            Assert.That(readme, Does.Contain("`" + SceneBuilder.BootstrapName + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(Bootstrap) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(Bootstrap.Look) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(Bootstrap.Sounds) + "`"));
            foreach (var path in new[] { ResourcePaths.TuningPath, ResourcePaths.EnemiesPath, ResourcePaths.StagesPath, ResourcePaths.CameraPath, ResourcePaths.InputActionsPath })
            {
                var file = "Resources/" + path + ".json";
                Assert.That(readme, Does.Contain("`" + file + "`"), file);
                Assert.That(File.Exists(Path.Combine(KitFolder(), file)), Is.True, file);
            }
        }

        [Test]
        public void ThePressedKeysAreBound()
        {
            var input = Read("Resources/" + ResourcePaths.InputActionsPath + ".json");

            foreach (var key in new[] { "w", "a", "s", "d", "upArrow", "downArrow", "leftArrow", "rightArrow", "space", "leftShift", "enter" })
            {
                Assert.That(input, Does.Contain("\"<Keyboard>/" + key + "\""), key);
            }

            foreach (var control in new[] { "delta", "leftButton" })
            {
                Assert.That(input, Does.Contain("\"<Mouse>/" + control + "\""), control);
            }

            foreach (var control in new[] { "leftStick", "rightStick", "buttonSouth", "buttonWest", "start" })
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
                Assert.Ignore("the 3D Action Kit file is not at " + path);
            }

            return File.ReadAllText(path);
        }
    }
}
