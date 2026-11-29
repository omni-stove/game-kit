using System.IO;
using NUnit.Framework;
using Tactics.Editor;

namespace Tactics.Tests
{
    // README の手順が名指すメニュー・引数・ファイルが実在するかだけを見る。
    public sealed class TacticsReadmeTests
    {
        private const string SampleBuilder = "Samples~/Demo/Scripts/Editor/TacticsDemoSceneBuilder.cs";
        private const string SampleResources = "Samples~/Demo/Resources/TacticsDemo";

        [Test]
        public void TheKitStepsNameTheKitBuilder()
        {
            var readme = Read("README.md");

            Assert.That(readme, Does.Contain("`" + TacticsSceneBuilder.MenuPath.Replace("/", " > ") + "`"));
            Assert.That(readme, Does.Contain(TacticsSceneBuilder.ScenePathArgument));
        }

        [Test]
        public void TheSampleStepsNameWhatTheSampleHas()
        {
            var readme = Read("README.md");
            var builder = Read(SampleBuilder);

            Assert.That(Directory.Exists(Path.Combine(KitRoot(), SampleResources)), Is.True, SampleResources);
            Assert.That(readme, Does.Contain("`Resources/TacticsDemo/`"));
            Assert.That(builder, Does.Contain("ResourcesFolder = \"TacticsDemo\""));
            Assert.That(readme, Does.Contain("`ResourcesFolder`"));
            Assert.That(readme, Does.Contain("`Scripts/Editor/TacticsDemoSceneBuilder.cs`"));

            Assert.That(readme, Does.Contain("`Tools > Game Kit > Tactics > Build Demo Sample Scene`"));
            Assert.That(builder, Does.Contain("MenuPath = \"Tools/Game Kit/Tactics/Build Demo Sample Scene\""));
            Assert.That(readme, Does.Contain("-executeMethod Tactics.Samples.Demo.Editor.TacticsDemoSceneBuilder.Build"));
            Assert.That(builder, Does.Contain("namespace Tactics.Samples.Demo.Editor"));
            Assert.That(builder, Does.Contain("public static void Build()"));
            Assert.That(readme, Does.Contain("-tacticsDemoScenePath"));
            Assert.That(builder, Does.Contain("ScenePathArgument = \"-tacticsDemoScenePath\""));
            Assert.That(readme, Does.Contain("`Tactics.Samples.Demo.Tests`"));
            Assert.That(File.Exists(Path.Combine(KitRoot(), "Samples~/Demo/Tests/EditMode/Tactics.Samples.Demo.Tests.asmdef")), Is.True);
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
