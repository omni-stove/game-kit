using System.IO;
using Action3D.Editor;
using Action3D.Samples.Demo.Editor;
using NUnit.Framework;

namespace Action3D.Samples.Demo.Tests
{
    // キットの README の「差し替える」の手順が、サンプルにあるものを指しているかだけを確かめる。
    public sealed class DemoReadmeTests
    {
        // このリポジトリではキットが Assets の下にあり、パッケージとして入れたプロジェクトでは Packages の下にあるので、両方を探す。
        private const string _repositoryKit = "Assets/kits/action3d";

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
            Assert.That(readme, Does.Contain("`" + nameof(DemoSceneBuilder.SaveSlot) + "`"));
        }

        private static string ReadReadme()
        {
            var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(SceneBuilder).Assembly);
            var folder = package != null ? package.resolvedPath : _repositoryKit;
            var path = Path.Combine(folder, "README.md");
            if (!File.Exists(path))
            {
                Assert.Ignore("the 3D Action Kit README is not at " + path);
            }

            return File.ReadAllText(path);
        }
    }
}
