using System.IO;
using NUnit.Framework;
using TopDown.Editor;
using TopDown.Samples.Demo.Editor;

namespace TopDown.Samples.Demo.Tests
{
    // キットの README の「差し替える」の手順が、サンプルにあるものを指しているかだけを確かめる。
    public sealed class TopDownDemoReadmeTests
    {
        // このリポジトリではキットが Assets の下にあり、パッケージとして入れたプロジェクトでは Packages の下にあるので、両方を探す。
        private const string _repositoryKit = "Assets/kits/topdown";

        [Test]
        public void TheReadmeStepsNameWhatTheSampleHas()
        {
            var readme = ReadReadme();

            Assert.That(readme, Does.Contain("`" + TopDownDemoSceneBuilder.MenuPath.Replace("/", " > ") + "`"));
            Assert.That(readme, Does.Contain("-executeMethod " + typeof(TopDownDemoSceneBuilder).FullName + "." + nameof(TopDownDemoSceneBuilder.Build)));
            Assert.That(readme, Does.Contain("`" + TopDownDemoSceneBuilder.ScenePathArgument + " "));
            Assert.That(readme, Does.Contain("`Resources/" + TopDownDemoSceneBuilder.ResourcesFolder + "/`"));
            Assert.That(readme, Does.Contain("`" + nameof(TopDownDemoSceneBuilder) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(TopDownDemoSceneBuilder.ResourcesFolder) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(TopDownDemoSceneBuilder.MenuPath) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(TopDownDemoSceneBuilder.ScenePathArgument) + "`"));
        }

        private static string ReadReadme()
        {
            var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(TopDownSceneBuilder).Assembly);
            var folder = package != null ? package.resolvedPath : _repositoryKit;
            var path = Path.Combine(folder, "README.md");
            if (!File.Exists(path))
            {
                Assert.Ignore("the Top-Down Action Kit README is not at " + path);
            }

            return File.ReadAllText(path);
        }
    }
}
