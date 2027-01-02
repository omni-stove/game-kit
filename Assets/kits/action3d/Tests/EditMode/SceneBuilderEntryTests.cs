using System.IO;
using Action3D.Editor;
using Action3D.Runtime;
using NUnit.Framework;

namespace Action3D.Tests
{
    public sealed class SceneBuilderEntryTests
    {
        // このリポジトリではキットが Assets の下にあり、パッケージとして入れたプロジェクトでは Packages の下にあるので、両方を探す。
        private const string RepositoryKit = "Assets/kits/action3d";

        [Test]
        public void TheMenuAndTheEntryExist()
        {
            Assert.That(SceneBuilder.MenuPath, Is.EqualTo("Tools/Game Kit/Action 3D/Build Scene"));
            Assert.That(typeof(SceneBuilder).GetMethod(nameof(SceneBuilder.Build), System.Type.EmptyTypes), Is.Not.Null);
        }

        [Test]
        public void TheReadmeNamesTheMenuTheEntryAndTheScenePathThatExist()
        {
            var readme = Read("README.md");

            Assert.That(readme, Does.Contain("`" + SceneBuilder.MenuPath.Replace("/", " > ") + "`"));
            Assert.That(readme, Does.Contain("-executeMethod " + typeof(SceneBuilder).FullName + "." + nameof(SceneBuilder.Build) + " "));
            Assert.That(readme, Does.Contain(SceneBuilder.ScenePathArgument + " " + SceneBuilder.DefaultScenePath));
            Assert.That(readme, Does.Contain("`" + SceneBuilder.DefaultScenePath + "`"));
            Assert.That(readme, Does.Contain("`com.omnistove.game-kit`"));
        }

        [Test]
        public void TheKitFilesExist()
        {
            foreach (var path in new[]
            {
                ResourcePaths.TuningPath, ResourcePaths.EnemiesPath, ResourcePaths.StagesPath, ResourcePaths.CameraPath, ResourcePaths.InputActionsPath,
                ResourcePaths.FeedbackPath, ResourcePaths.SoundsPath, ResourcePaths.TouchControlsPath,
            })
            {
                var file = "Resources/" + path + ".json";
                Assert.That(File.Exists(Path.Combine(KitFolder(), file)), Is.True, file);
            }
        }

        [Test]
        public void TheReadmeNamesTheSoundAndTouchFilesAndMenusThatExist()
        {
            var readme = Read("README.md");

            foreach (var path in new[] { ResourcePaths.SoundsPath, ResourcePaths.FeedbackPath, ResourcePaths.TouchControlsPath })
            {
                Assert.That(readme, Does.Contain("`Resources/" + path + ".json`"), path);
            }

            Assert.That(readme, Does.Contain("`Create > GameKit > Sound Catalog`"));
            Assert.That(readme, Does.Contain("`Create > GameKit > Music Catalog`"));
            Assert.That(readme, Does.Contain("`Add Component > GameKit > Kit Host`"));
            Assert.That(MenuOf<GameKit.Runtime.SoundCatalog>(), Is.EqualTo("GameKit/Sound Catalog"));
            Assert.That(MenuOf<GameKit.Runtime.MusicCatalog>(), Is.EqualTo("GameKit/Music Catalog"));
            var hostMenu = (UnityEngine.AddComponentMenu)System.Attribute.GetCustomAttribute(typeof(GameKit.Runtime.KitHost), typeof(UnityEngine.AddComponentMenu));
            Assert.That(hostMenu.componentMenu, Is.EqualTo("GameKit/Kit Host"));

            foreach (var field in new[] { "_soundCatalog", "_soundJson", "_musicCatalog", "_feedback" })
            {
                Assert.That(typeof(Bootstrap).GetField(field, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic), Is.Not.Null, field);
            }

            Assert.That(typeof(GameKit.Runtime.KitHost).GetField("_touchControls", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic), Is.Not.Null);
        }

        private static string MenuOf<T>()
        {
            var menu = (UnityEngine.CreateAssetMenuAttribute)System.Attribute.GetCustomAttribute(typeof(T), typeof(UnityEngine.CreateAssetMenuAttribute));
            return menu?.menuName;
        }

        [Test]
        public void ThePressedKeysAreBound()
        {
            var input = Read("Resources/" + ResourcePaths.InputActionsPath + ".json");

            foreach (var key in new[] { "w", "a", "s", "d", "upArrow", "downArrow", "leftArrow", "rightArrow", "space", "leftShift", "enter" })
            {
                Assert.That(input, Does.Contain("\"<Keyboard>/" + key + "\""), key);
            }

            foreach (var control in new[] { "delta", "leftButton" })
            {
                Assert.That(input, Does.Contain("\"<Mouse>/" + control + "\""), control);
            }

            foreach (var control in new[] { "leftStick", "rightStick", "buttonSouth", "buttonWest", "start" })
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
                Assert.Ignore("the 3D Action Kit file is not at " + path);
            }

            return File.ReadAllText(path);
        }
    }
}
