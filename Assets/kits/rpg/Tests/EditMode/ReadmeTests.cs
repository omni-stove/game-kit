using System.IO;
using GameKit.Core;
using NUnit.Framework;
using Rpg.Core;
using Rpg.Editor;
using Rpg.Runtime;
using UnityEngine;

namespace Rpg.Tests
{
    // README の手順が名指す型・欄・メニュー・部品・キー・引数・ファイルが実在するかだけを見る。
    public sealed class ReadmeTests
    {
        private const string SampleBuilder = "Samples~/Demo/Scripts/Editor/DemoSceneBuilder.cs";
        private const string SampleResources = "Samples~/Demo/Resources/RpgDemo";

        [Test]
        public void ThePlayStepsNameTheSceneBuilder()
        {
            var readme = Read("README.md");

            Assert.That(readme, Does.Contain("`" + SceneBuilder.MenuPath.Replace("/", " > ") + "`"));
            Assert.That(readme, Does.Contain("`" + SceneBuilder.DefaultScenePath + "`"));
            Assert.That(readme, Does.Contain("-executeMethod Rpg.Editor.SceneBuilder.Build"));
            Assert.That(typeof(SceneBuilder).GetMethod(nameof(SceneBuilder.Build), System.Type.EmptyTypes), Is.Not.Null);
            Assert.That(readme, Does.Contain("`" + SceneBuilder.ScenePathArgument + " Assets/....unity`"));
        }

        [Test]
        public void TheReplaceStepsNameTheFilesTheCommandsAndTheParts()
        {
            var readme = Read("README.md");

            foreach (var file in new[] { ResourcePaths.StringsFile, FieldFiles.NameOf(FieldFile.Scripts), ResourcePaths.SaveSlotsFile })
            {
                Assert.That(readme, Does.Contain("`" + (file == ResourcePaths.SaveSlotsFile ? "Resources/Rpg/" : string.Empty) + file + ".json`"), file);
                Assert.That(File.Exists(Path.Combine(KitRoot(), "Resources", ResourcePaths.Folder, file + ".json")), Is.True, file);
            }

            Assert.That(readme, Does.Contain("`Resources/Rpg/`"));
            Assert.That(readme, Does.Contain("`" + StorySaveSlotJson.SlotPrefixItem + "`"));
            foreach (var command in new[] { FieldCommands.ShopId, FieldCommands.InnId, FieldCommands.BattleId, FieldCommands.SaveId, FieldCommands.ClearId })
            {
                Assert.That(readme, Does.Contain("\"" + command + "\""), command);
            }

            Assert.That(readme, Does.Contain("`\"type\": \"shop\"`"));
            foreach (var part in new[] { typeof(Bootstrap), typeof(Adventure), typeof(BattleScreen), typeof(MenuScreen) })
            {
                Assert.That(readme, Does.Contain("`" + part.Name + "`"), part.Name);
            }
        }

        [Test]
        public void TheSampleStepsNameTheSampleFilesTheMenuAndTheArgument()
        {
            var readme = Read("README.md");
            var builder = Read(SampleBuilder);

            Assert.That(Directory.Exists(Path.Combine(KitRoot(), SampleResources)), Is.True, SampleResources);
            Assert.That(readme, Does.Contain("`Resources/RpgDemo/`"));
            Assert.That(builder, Does.Contain("ResourcesFolder = \"RpgDemo\""));
            Assert.That(readme, Does.Contain("`ResourcesFolder`"));
            Assert.That(readme, Does.Contain("`Scripts/Editor/DemoSceneBuilder.cs`"));

            Assert.That(readme, Does.Contain("`Tools > Game Kit > Rpg > Build Demo Sample Scene`"));
            Assert.That(builder, Does.Contain("MenuPath = \"Tools/Game Kit/Rpg/Build Demo Sample Scene\""));
            Assert.That(readme, Does.Contain("-executeMethod Rpg.Samples.Demo.Editor.DemoSceneBuilder.Build"));
            Assert.That(builder, Does.Contain("namespace Rpg.Samples.Demo.Editor"));
            Assert.That(builder, Does.Contain("public static void Build()"));
            Assert.That(readme, Does.Contain("-rpgDemoScenePath"));
            Assert.That(builder, Does.Contain("ScenePathArgument = \"-rpgDemoScenePath\""));
            Assert.That(readme, Does.Contain("`Rpg.Samples.Demo.Tests`"));
            Assert.That(File.Exists(Path.Combine(KitRoot(), "Samples~/Demo/Tests/EditMode/Rpg.Samples.Demo.Tests.asmdef")), Is.True);
        }

        [Test]
        public void ThePackageListsTheDemoSample()
        {
            var package = Read("package.json");

            Assert.That(package, Does.Contain("\"path\": \"Samples~/Demo\""));
            Assert.That(package, Does.Contain("\"displayName\": \"Demo\""));
        }

        [Test]
        public void TheTrialStepsNameTheBuilder()
        {
            var readme = Read("README.md");

            Assert.That(readme, Does.Contain("`" + ScreenTrialBuilder.MenuPath + "`"));
            Assert.That(readme, Does.Contain("`" + ScreenTrialBuilder.DefaultScenePath + "`"));
        }

        [Test]
        public void TheScreenStepsNameThePartsTheScreensTake()
        {
            var readme = Read("README.md");

            Assert.That(readme, Does.Contain("`Game.Modes`"));
            Assert.That(typeof(Game).GetProperty(nameof(Game.Modes)), Is.Not.Null);
            foreach (var mode in new[] { typeof(BattleMode), typeof(MenuMode) })
            {
                Assert.That(readme, Does.Contain("`" + mode.Name + "`"));
                Assert.That(typeof(IMode).IsAssignableFrom(mode), Is.True, mode.Name);
            }

            Assert.That(readme, Does.Contain("`BattleScreen.Begin`"));
            Assert.That(typeof(BattleScreen).GetMethod(nameof(BattleScreen.Begin)), Is.Not.Null);
            Assert.That(readme, Does.Contain("`MenuScreen.Begin`"));
            Assert.That(typeof(MenuScreen).GetMethod(nameof(MenuScreen.Begin)), Is.Not.Null);
            Assert.That(readme, Does.Contain("`Tick`"));
            Assert.That(typeof(BattleScreen).GetMethod(nameof(BattleScreen.Tick)), Is.Not.Null);
            Assert.That(typeof(MenuScreen).GetMethod(nameof(MenuScreen.Tick)), Is.Not.Null);

            foreach (var part in new[] { typeof(BattleView), typeof(MenuView) })
            {
                Assert.That(readme, Does.Contain("`" + part.Name + "`"));
                Assert.That(part.IsAbstract && typeof(MonoBehaviour).IsAssignableFrom(part), Is.True, part.Name);
            }

            Assert.That(readme, Does.Contain("View Prefab"));
            Assert.That(typeof(BattleScreen).GetField("_viewPrefab", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic), Is.Not.Null);
            Assert.That(typeof(MenuScreen).GetField("_viewPrefab", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic), Is.Not.Null);
            Assert.That(typeof(BattleScreen).GetProperty(nameof(BattleScreen.Look)), Is.Not.Null, "the Look field");
            Assert.That(typeof(BattleScreen).GetProperty(nameof(BattleScreen.Keys)), Is.Not.Null, "the Keys field");
            Assert.That(typeof(MenuScreen).GetProperty(nameof(MenuScreen.Keys)), Is.Not.Null, "the Keys field");

            Assert.That(readme, Does.Contain("`BattleScreen.Use(TextLookup)`"));
            Assert.That(typeof(BattleScreen).GetMethod(nameof(BattleScreen.Use), new[] { typeof(TextLookup) }), Is.Not.Null);
            Assert.That(readme, Does.Contain("`MenuScreen.Use(TextLookup)`"));
            Assert.That(typeof(MenuScreen).GetMethod(nameof(MenuScreen.Use), new[] { typeof(TextLookup) }), Is.Not.Null);
        }

        [Test]
        public void ThePlayerStepsNameTheBoundKeys()
        {
            var readme = Read("README.md");
            var input = ScreenResources.LoadInput().text;

            foreach (var (named, path) in new[]
            {
                ("↑ ↓", "<Keyboard>/upArrow"),
                ("↑ ↓", "<Keyboard>/downArrow"),
                ("← →", "<Keyboard>/leftArrow"),
                ("← →", "<Keyboard>/rightArrow"),
                ("Enter", "<Keyboard>/enter"),
                ("Esc", "<Keyboard>/escape"),
            })
            {
                Assert.That(readme, Does.Contain(named), named);
                Assert.That(input, Does.Contain("\"path\": \"" + path + "\""), path);
            }
        }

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
