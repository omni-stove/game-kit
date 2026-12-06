using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Platformer.Core;
using Platformer.Editor;
using Platformer.Runtime;

namespace Platformer.Tests
{
    // README の「遊ぶ」と「差し替える」の手順が名指すメニュー・入口・引数・部品・ファイル・キーが実在するかだけを見る。
    public sealed class SceneBuilderReadmeTests
    {
        // このリポジトリではキットが Assets の下にあり、パッケージとして入れたプロジェクトでは Packages の下にあるので、両方を探す。
        private const string RepositoryKit = "Assets/kits/platformer";

        [Test]
        public void ThePlayStepsNameTheMenuAndTheEntryThatExist()
        {
            var readme = Read("README.md");

            Assert.That(SceneBuilder.MenuPath, Is.EqualTo("Tools/Game Kit/Platformer/Build Scene"));
            Assert.That(readme, Does.Contain("`" + SceneBuilder.MenuPath.Replace("/", " > ") + "`"));
            Assert.That(typeof(SceneBuilder).GetMethod(nameof(SceneBuilder.BuildFromMenu), System.Type.EmptyTypes)
                .GetCustomAttributes(typeof(UnityEditor.MenuItem), false), Is.Not.Empty);
            Assert.That(typeof(SceneBuilder).GetMethod(nameof(SceneBuilder.Build), System.Type.EmptyTypes), Is.Not.Null);
            Assert.That(readme, Does.Contain("-executeMethod " + typeof(SceneBuilder).FullName + "." + nameof(SceneBuilder.Build) + "`"));
            Assert.That(readme, Does.Contain("`" + SceneBuilder.ScenePathArgument + " "));
            Assert.That(readme, Does.Contain("`" + Log.Tag + "`"));
        }

        [Test]
        public void TheReplaceStepsNameTheBuiltObjectAndItsSlots()
        {
            var readme = Read("README.md");

            Assert.That(readme, Does.Contain("`" + SceneBuilder.BootstrapName + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(Bootstrap) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(Bootstrap.Look) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(Bootstrap.Sounds) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(Look.Entries) + "`"));
            foreach (var slot in new[] { nameof(Look.Solid), nameof(Look.Platform), nameof(Look.Spike), nameof(Look.Player), nameof(Look.Shot), nameof(Look.Attack) })
            {
                Assert.That(readme, Does.Contain("`" + slot + "`"), slot);
            }

            // Inspector は savePoint を Save Point と見せるので、README はその見え方で書く。
            Assert.That(nameof(Look.SavePoint), Is.EqualTo("SavePoint"));
            Assert.That(readme, Does.Contain("`Save Point`"));
        }

        [Test]
        public void TheNamedFilesExist()
        {
            var readme = Read("README.md");

            var named = Regex.Matches(readme, @"`(Resources/Platformer/[^`]+)`");
            Assert.That(named, Is.Not.Empty);
            foreach (Match match in named)
            {
                Assert.That(File.Exists(Path.Combine(KitFolder(), match.Groups[1].Value)), Is.True, match.Groups[1].Value);
            }

            foreach (var file in new[] { ResourcePaths.EnemiesFile, ResourcePaths.BehaviorsFile })
            {
                Assert.That(readme, Does.Contain("`" + file + ".json`"), file);
                Assert.That(File.Exists(Path.Combine(KitFolder(), "Resources", ResourcePaths.Folder, file + ".json")), Is.True, file);
            }
        }

        [Test]
        public void TheNamedActionsAndPressedKeysAreBound()
        {
            var readme = Read("README.md");
            var input = Read("Resources/" + ResourcePaths.InputActionsPath + ".json");

            foreach (var action in InputActions.All)
            {
                Assert.That(readme, Does.Contain("`" + action + "`"), action);
            }

            foreach (var key in new[] { "a", "d", "leftArrow", "rightArrow", "space", "j", "leftShift", "enter" })
            {
                Assert.That(input, Does.Contain("\"<Keyboard>/" + key + "\""), key);
            }

            foreach (var control in new[] { "leftStick", "dpad", "buttonSouth", "buttonWest", "rightShoulder", "start" })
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
                Assert.Ignore("the Platformer Kit file is not at " + path);
            }

            return File.ReadAllText(path);
        }
    }
}
