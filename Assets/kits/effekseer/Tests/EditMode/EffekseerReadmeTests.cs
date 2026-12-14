using System.IO;
using System.Reflection;
using GameKit.Effekseer.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GameKit.Effekseer.Tests
{
    // README の手順が名指しするメニュー・メソッド・引数・欄・ログの印・パッケージの版が、コードと設定に実在するかだけを見る。
    public sealed class EffekseerReadmeTests
    {
        private const string EffekseerPackage = "org.effekseer.effekseerforunity";
        private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic;

        [Test]
        public void TheDemoStepsNameItsMenuMethodArgumentAndLogTag()
        {
            var readme = ReadKitFile("README.md");

            Assert.That(readme, Does.Contain("`" + EffekseerDemoBuilder.MenuPath.Replace("/", " > ") + "`"));
            Assert.That(readme, Does.Contain("-executeMethod " + typeof(EffekseerDemoBuilder).FullName + "." + nameof(EffekseerDemoBuilder.Build)));
            Assert.That(readme, Does.Contain(EffekseerDemoBuilder.ScenePathArgument + " " + EffekseerDemoBuilder.DefaultScenePath));
            Assert.That(readme, Does.Contain("`" + EffekseerDemoBuilder.DefaultScenePath + "`"));
            Assert.That(readme, Does.Contain("`" + EffekseerDemoBuilder.EffectsFolderName + "`"));
            Assert.That(readme, Does.Contain("`" + EffekseerShowcase.LogTag + "`"));
        }

        [Test]
        public void TheAssetStepsNameItsCreateMenuAndFields()
        {
            var readme = ReadKitFile("README.md");
            var menu = typeof(EffekseerEffectAsset).GetCustomAttribute<CreateAssetMenuAttribute>();

            Assert.That(menu, Is.Not.Null);
            Assert.That(readme, Does.Contain("`Assets > Create > " + menu.menuName.Replace("/", " > ") + "`"));
            foreach (var field in new[] { "_effect", "_speed", "_scale", "_color", "_maxLifetime" })
            {
                Assert.That(typeof(EffekseerEffectAsset).GetField(field, Fields), Is.Not.Null, field);
                Assert.That(readme, Does.Contain("`" + ObjectNames.NicifyVariableName(field) + "`"), field);
            }

            foreach (var field in new[] { "_asset", "_prefab" })
            {
                Assert.That(typeof(GameKit.Runtime.EffectReference).GetField(field, Fields), Is.Not.Null, field);
            }

            Assert.That(readme, Does.Contain("`" + ObjectNames.NicifyVariableName("_asset") + "`"));
        }

        [Test]
        public void TheInstallStepsUseTheVersionsOfThePackages()
        {
            var readme = ReadKitFile("README.md");
            var package = ReadKitFile("package.json");

            Assert.That(package, Does.Contain("\"version\": \"0.1.0\""));
            Assert.That(package, Does.Contain("\"com.omnistove.game-kit\": \"0.2.0\""));
            Assert.That(readme, Does.Contain("path=/Assets/kits/effekseer#v0.1.0"));
            Assert.That(readme, Does.Contain("path=/Assets/kits/core#v0.2.0"));
        }

        // README の Effekseer の版とこのリポジトリの manifest の版がずれると、README のとおりに入れた版でこのキットを確かめていないことになる。
        [Test]
        public void TheReadmePinsTheSameEffekseerAsTheRepositoryManifest()
        {
            var manifest = Path.Combine(Directory.GetCurrentDirectory(), "Packages", "manifest.json");
            if (!File.Exists(Path.Combine(Directory.GetCurrentDirectory(), "Assets", "kits", "effekseer", "README.md")))
            {
                Assert.Ignore("the repository manifest is checked only in the game-kit repository, not in a project that installs the package");
            }

            var line = EffekseerLine(File.ReadAllText(manifest));
            Assert.That(line, Does.Contain("#"), "the Effekseer package is pinned to a tag or SHA");
            Assert.That(ReadKitFile("README.md"), Does.Contain(line));
            Assert.That(ReadKitFile("THIRD_PARTY_NOTICES.md"), Does.Contain(EffekseerPackage));
        }

        private static string EffekseerLine(string manifest)
        {
            foreach (var raw in manifest.Split('\n'))
            {
                var line = raw.Trim().TrimEnd(',');
                if (line.StartsWith("\"" + EffekseerPackage + "\"", System.StringComparison.Ordinal))
                {
                    return line;
                }
            }

            Assert.Fail(EffekseerPackage + " is not in Packages/manifest.json");
            return null;
        }

        private static string ReadKitFile(string name)
        {
            var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(EffekseerDemoBuilder).Assembly);
            var root = package != null
                ? package.resolvedPath
                : Path.Combine(Directory.GetCurrentDirectory(), "Assets", "kits", "effekseer");
            var path = Path.Combine(root, name);
            Assert.That(File.Exists(path), Is.True, path);
            return File.ReadAllText(path);
        }
    }
}
