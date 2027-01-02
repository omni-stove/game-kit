using System.IO;
using System.Reflection;
using GameKit.Runtime;
using NUnit.Framework;
using Tactics.Editor;
using Tactics.Runtime;
using UnityEditor;
using UnityEngine;

namespace Tactics.Tests
{
    public sealed class PackageTests
    {
        [Test]
        public void ThePackageListsTheDemoSample()
        {
            var package = Read("package.json");

            Assert.That(package, Does.Contain("\"path\": \"Samples~/Demo\""));
            Assert.That(package, Does.Contain("\"displayName\": \"Demo\""));
        }

        // README の手順が名指しするメニュー・メソッド・引数・保存先が、コードにあるかだけを見る。
        [Test]
        public void TheReadmeNamesTheSceneBuilderThatExists()
        {
            var readme = Read("README.md");

            Assert.That(readme, Does.Contain("`com.omnistove.game-kit`"));
            Assert.That(readme, Does.Contain("`" + SceneBuilder.MenuPath.Replace("/", " > ") + "`"));
            Assert.That(readme, Does.Contain("`" + SceneBuilder.DefaultScenePath + "`"));
            Assert.That(readme, Does.Contain(typeof(SceneBuilder).FullName + "." + nameof(SceneBuilder.Build)));
            Assert.That(readme, Does.Contain(SceneBuilder.ScenePathArgument + " " + SceneBuilder.DefaultScenePath));
        }

        // 音・BGM・手触り・タッチ操作・入力の手順が名指しする欄・ファイル・キー・メニューが、コードとキットのフォルダにあるかだけを見る。
        [Test]
        public void TheReadmeNamesTheFieldsFilesAndKeysThatExist()
        {
            var readme = Read("README.md");

            foreach (var field in new[] { "_soundCatalog", "_musicCatalog", "_soundList", "_feedback", "_touchControls", "_inputActions" })
            {
                Assert.That(typeof(Bootstrap).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic), Is.Not.Null, field);
                Assert.That(readme, Does.Contain("`" + ObjectNames.NicifyVariableName(field) + "`"), field);
            }

            foreach (var path in new[] { ResourcePaths.SoundsPath, ResourcePaths.FeedbackPath, ResourcePaths.TouchControlsPath, ResourcePaths.InputActionsPath })
            {
                Assert.That(readme, Does.Contain("`Resources/" + path + ".json`"), path);
                Assert.That(File.Exists(Path.Combine(KitRoot(), "Resources", path + ".json")), Is.True, path);
            }

            foreach (var key in SoundKeys.All)
            {
                Assert.That(readme, Does.Contain("`" + key + "`"), key);
            }

            foreach (var action in Controls.ActionNames)
            {
                Assert.That(readme, Does.Contain("`" + action + "`"), action);
            }

            Assert.That(readme, Does.Contain("`Assets > Create > " + MenuOf<SoundCatalog>().Replace("/", " > ") + "`"));
            Assert.That(readme, Does.Contain("`Assets > Create > " + MenuOf<MusicCatalog>().Replace("/", " > ") + "`"));
            Assert.That(readme, Does.Contain("`" + SceneBuilder.BootstrapName + "` の Bootstrap"));
        }

        private static string MenuOf<T>()
        {
            var menu = typeof(T).GetCustomAttribute<CreateAssetMenuAttribute>();
            Assert.That(menu, Is.Not.Null, typeof(T).Name);
            return menu.menuName;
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
