using System.IO;
using NUnit.Framework;
using Platformer.Core;
using Platformer.Editor;
using Platformer.Runtime;

namespace Platformer.Tests
{
    public sealed class SceneBuilderEntryTests
    {
        // このリポジトリではキットが Assets の下にあり、パッケージとして入れたプロジェクトでは Packages の下にあるので、両方を探す。
        private const string RepositoryKit = "Assets/kits/platformer";

        [Test]
        public void TheMenuAndTheEntryExist()
        {
            Assert.That(SceneBuilder.MenuPath, Is.EqualTo("Tools/Game Kit/Platformer/Build Scene"));
            Assert.That(typeof(SceneBuilder).GetMethod(nameof(SceneBuilder.BuildFromMenu), System.Type.EmptyTypes)
                .GetCustomAttributes(typeof(UnityEditor.MenuItem), false), Is.Not.Empty);
            Assert.That(typeof(SceneBuilder).GetMethod(nameof(SceneBuilder.Build), System.Type.EmptyTypes), Is.Not.Null);
        }

        [Test]
        public void WhatTheReadmeStepsNameExists()
        {
            var readme = Read("README.md");

            Assert.That(readme, Does.Contain("`com.omnistove.game-kit`"));
            Assert.That(readme, Does.Contain("`" + SceneBuilder.MenuPath.Replace("/", " > ") + "`"));
            Assert.That(readme, Does.Contain("`" + SceneBuilder.DefaultScenePath + "`"));
            Assert.That(readme, Does.Contain("-executeMethod " + typeof(SceneBuilder).FullName + "." + nameof(SceneBuilder.Build) + " "));
            Assert.That(readme, Does.Contain(SceneBuilder.ScenePathArgument + " " + SceneBuilder.DefaultScenePath));

            foreach (var path in new[] { ResourcePaths.SoundsPath, ResourcePaths.FeedbackPath, ResourcePaths.TouchControlsPath, ResourcePaths.InputActionsPath })
            {
                Assert.That(readme, Does.Contain("`Resources/" + path + ".json`"), path);
            }

            Assert.That(readme, Does.Contain("`Create > " + MenuOf(typeof(GameKit.Runtime.SoundCatalog)).Replace("/", " > ") + "`"));
            Assert.That(readme, Does.Contain("`Create > " + MenuOf(typeof(GameKit.Runtime.MusicCatalog)).Replace("/", " > ") + "`"));
            Assert.That(readme, Does.Contain("`" + SoundKeys.PlayerHurt + "`"));
            foreach (var field in new[] { "_soundCatalog", "_musicCatalog", "_sounds", "_feedback" })
            {
                Assert.That(typeof(Bootstrap).GetField(field, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic), Is.Not.Null, field);
            }

            Assert.That(typeof(GameKit.Runtime.KitHost).GetField("_touchControls", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic), Is.Not.Null);
            Assert.That(typeof(GameKit.Runtime.SettingsMenuScreen).GetField("_viewPrefab", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic), Is.Not.Null);
        }

        [Test]
        public void TheKitFilesExist()
        {
            foreach (var file in new[] { ResourcePaths.EnemiesFile, ResourcePaths.BehaviorsFile, ResourcePaths.SoundsFile, ResourcePaths.TouchControlsFile })
            {
                Assert.That(File.Exists(Path.Combine(KitFolder(), "Resources", ResourcePaths.Folder, file + ".json")), Is.True, file);
            }
        }

        [Test]
        public void ThePressedKeysAreBound()
        {
            var input = Read("Resources/" + ResourcePaths.InputActionsPath + ".json");

            foreach (var key in new[] { "a", "d", "leftArrow", "rightArrow", "space", "j", "leftShift", "enter" })
            {
                Assert.That(input, Does.Contain("\"<Keyboard>/" + key + "\""), key);
            }

            foreach (var control in new[] { "leftStick", "dpad", "buttonSouth", "buttonWest", "rightShoulder", "start" })
            {
                Assert.That(input, Does.Contain("\"<Gamepad>/" + control + "\""), control);
            }
        }

        private static string MenuOf(System.Type type)
        {
            var menu = (UnityEngine.CreateAssetMenuAttribute)System.Attribute.GetCustomAttribute(type, typeof(UnityEngine.CreateAssetMenuAttribute));
            Assert.That(menu, Is.Not.Null, type.Name);
            return menu.menuName;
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
