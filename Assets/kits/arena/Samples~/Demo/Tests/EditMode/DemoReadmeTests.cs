using System.IO;
using Arena.Editor;
using Arena.Samples.Demo.Editor;
using NUnit.Framework;

namespace Arena.Samples.Demo.Tests
{
    // キットの README の「差し替える」の手順が、サンプルにあるものを指しているかだけを確かめる。
    public sealed class DemoReadmeTests
    {
        // このリポジトリではキットが Assets の下にあり、パッケージとして入れたプロジェクトでは Packages の下にあるので、両方を探す。
        private const string _repositoryKit = "Assets/kits/arena";

        [Test]
        public void TheReadmeStepsNameWhatTheSampleHas()
        {
            var readme = ReadReadme();

            Assert.That(readme, Does.Contain("`" + DemoSceneBuilder.MenuPath.Replace("/", " > ") + "`"));
            Assert.That(readme, Does.Contain("-executeMethod " + typeof(DemoSceneBuilder).FullName + "." + nameof(DemoSceneBuilder.Build)));
            Assert.That(readme, Does.Contain("`" + DemoSceneBuilder.ScenePathArgument + " "));
            Assert.That(readme, Does.Contain("`Resources/" + DemoSceneBuilder.ResourcesFolder + "/`"));
            Assert.That(readme, Does.Contain("`" + nameof(DemoSceneBuilder) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(DemoSceneBuilder.ResourcesFolder) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(DemoSceneBuilder.MenuPath) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(DemoSceneBuilder.ScenePathArgument) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(DemoSceneBuilder.PartsSlot) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(DemoSceneBuilder.ProgressSlot) + "`"));
        }

        private static string ReadReadme()
        {
            var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(SceneBuilder).Assembly);
            var folder = package != null ? package.resolvedPath : _repositoryKit;
            var path = Path.Combine(folder, "README.md");
            if (!File.Exists(path))
            {
                Assert.Ignore("the Arena Robot Battle Kit README is not at " + path);
            }

            return File.ReadAllText(path);
        }
    }
}
