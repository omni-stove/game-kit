using System.IO;
using Adv.Editor;
using Adv.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace Adv.Tests
{
    // README の手順が名指す型・欄・キー・メニュー・引数・ファイルが実在するかだけを見る。
    public sealed class ReadmeTests
    {
        private const string SampleBuilder = "Samples~/Demo/Scripts/Editor/DemoSceneBuilder.cs";
        private const string SampleResources = "Samples~/Demo/Resources/AdvDemo";

        [Test]
        public void TheScreenStepsNameThePartsTheBootstrapTakes()
        {
            var readme = Read("README.md");

            Assert.That(readme, Does.Contain("`Bootstrap.StageTypes`"));
            Assert.That(Bootstrap.StageTypes, Is.Not.Null);
            foreach (var part in new[] { typeof(InvestigationView), typeof(ConfrontationView), typeof(MenuView) })
            {
                Assert.That(readme, Does.Contain("`" + part.Name + "`"));
                Assert.That(part.IsAbstract && typeof(MonoBehaviour).IsAssignableFrom(part), Is.True, part.Name);
            }

            Assert.That(readme, Does.Contain("`Bootstrap.Use(TextLookup)`"));
            Assert.That(typeof(Bootstrap).GetMethod(nameof(Bootstrap.Use), new[] { typeof(GameKit.Core.TextLookup) }), Is.Not.Null);
            Assert.That(typeof(Bootstrap).GetProperty(nameof(Bootstrap.Keys)), Is.Not.Null, "the Keys field");
        }

        [Test]
        public void ThePlayerStepsNameTheBoundKeys()
        {
            var readme = Read("README.md");
            var input = Resources.Load<TextAsset>(ResourcePaths.InputActionsPath).text;

            foreach (var (named, path) in new[]
            {
                ("Tab", "<Keyboard>/tab"),
                ("E ", "<Keyboard>/e"),
                ("X ", "<Keyboard>/x"),
                ("Enter", "<Keyboard>/enter"),
                ("Space", "<Keyboard>/space"),
                ("クリック", "<Mouse>/leftButton"),
                ("A ", "<Keyboard>/a"),
                ("Ctrl", "<Keyboard>/ctrl"),
                ("L ", "<Keyboard>/l"),
                ("M ", "<Keyboard>/m"),
                ("Esc", "<Keyboard>/escape"),
                ("← →", "<Keyboard>/leftArrow"),
                ("← →", "<Keyboard>/rightArrow"),
                ("↑ ↓", "<Keyboard>/upArrow"),
                ("↑ ↓", "<Keyboard>/downArrow"),
            })
            {
                Assert.That(readme, Does.Contain(named), named);
                Assert.That(input, Does.Contain("\"path\": \"" + path + "\""), path);
            }
        }

        [Test]
        public void TheKitStepsNameTheKitBuilderAndFiles()
        {
            var readme = Read("README.md");

            Assert.That(readme, Does.Contain("`" + SceneBuilder.MenuPath.Replace("/", " > ") + "`"));
            Assert.That(readme, Does.Contain("-executeMethod Adv.Editor.SceneBuilder.Build"));
            Assert.That(readme, Does.Contain(SceneBuilder.ScenePathArgument));
            Assert.That(readme, Does.Contain("`Resources/" + ResourcePaths.Folder + "/`"));
            Assert.That(readme, Does.Contain("`Resources/" + ResourcePaths.SaveSlotsPath + ".json`"));
            Assert.That(readme, Does.Contain("`slotPrefix`"));
            Assert.That(Resources.Load<TextAsset>(ResourcePaths.SaveSlotsPath).text, Does.Contain("\"slotPrefix\""));
        }

        [Test]
        public void TheSampleStepsNameWhatTheSampleHas()
        {
            var readme = Read("README.md");
            var builder = Read(SampleBuilder);

            Assert.That(Directory.Exists(Path.Combine(KitRoot(), SampleResources)), Is.True, SampleResources);
            Assert.That(readme, Does.Contain("`Resources/AdvDemo/`"));
            Assert.That(builder, Does.Contain("ResourcesFolder = \"AdvDemo\""));
            Assert.That(readme, Does.Contain("`ResourcesFolder`"));
            Assert.That(readme, Does.Contain("`Scripts/Editor/DemoSceneBuilder.cs`"));

            Assert.That(readme, Does.Contain("`Tools > Game Kit > Adv > Build Demo Sample Scene`"));
            Assert.That(builder, Does.Contain("MenuPath = \"Tools/Game Kit/Adv/Build Demo Sample Scene\""));
            Assert.That(readme, Does.Contain("-executeMethod Adv.Samples.Demo.Editor.DemoSceneBuilder.Build"));
            Assert.That(builder, Does.Contain("namespace Adv.Samples.Demo.Editor"));
            Assert.That(builder, Does.Contain("public static void Build()"));
            Assert.That(readme, Does.Contain("-advDemoScenePath"));
            Assert.That(builder, Does.Contain("ScenePathArgument = \"-advDemoScenePath\""));
            Assert.That(readme, Does.Contain("`Adv.Samples.Demo.Tests`"));
            Assert.That(File.Exists(Path.Combine(KitRoot(), "Samples~/Demo/Tests/EditMode/Adv.Samples.Demo.Tests.asmdef")), Is.True);
        }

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

        // Samples~ は Unity が取り込まないので AssetDatabase では引けず、リポジトリのファイルを直に読む。
        private static string KitRoot()
        {
            for (var directory = new DirectoryInfo(Directory.GetCurrentDirectory()); directory != null; directory = directory.Parent)
            {
                var root = Path.Combine(directory.FullName, "Assets", "kits", "adv");
                if (File.Exists(Path.Combine(root, "package.json")))
                {
                    return root;
                }
            }

            Assert.Ignore("Assets/kits/adv exists only in the game-kit repository, not in a project that installs the package");
            return null;
        }
    }
}
