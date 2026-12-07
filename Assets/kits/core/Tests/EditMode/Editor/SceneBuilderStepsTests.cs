using System;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.SceneManagement;

namespace GameKit.Editor.Tests
{
    public sealed class SceneBuilderStepsTests
    {
        private const string Root = "Assets/GameKitSceneBuilderStepsTests";

        [TearDown]
        public void TearDown()
        {
            if (AssetDatabase.IsValidFolder(Root))
            {
                AssetDatabase.DeleteAsset(Root);
            }
        }

        [Test]
        public void TheStepsArePublicInTheGameKitEditor()
        {
            Assert.That(typeof(SceneBuilderSteps).Namespace, Is.EqualTo("GameKit.Editor"));
            Assert.That(typeof(SceneBuilderSteps).Assembly, Is.SameAs(typeof(ScenePathArgument).Assembly));
            Assert.That(typeof(SceneBuilderSteps).IsPublic, Is.True);
            Assert.That(typeof(SceneBuilderSteps).IsAbstract && typeof(SceneBuilderSteps).IsSealed, Is.True);
        }

        [Test]
        public void PlayModeIsRefusedWithTheKindOfScene()
        {
            var e = Assert.Throws<InvalidOperationException>(() => SceneBuilderSteps.RefuseInPlayMode("platformer", true));

            Assert.That(e.Message, Is.EqualTo("leave Play Mode before building the platformer scene"));
        }

        [Test]
        public void OutsidePlayModeNothingIsRefused()
        {
            Assert.DoesNotThrow(() => SceneBuilderSteps.RefuseInPlayMode("rpg", false));
            Assert.DoesNotThrow(() => SceneBuilderSteps.RefuseInPlayMode("rpg"));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("  ")]
        public void AnEmptyKindIsRefused(string kind)
        {
            Assert.Throws<ArgumentException>(() => SceneBuilderSteps.RefuseInPlayMode(kind, false));
        }

        [Test]
        public void EnsureFolderMakesEveryMissingFolder()
        {
            SceneBuilderSteps.EnsureFolder(Root + "/Game/Scenes");

            Assert.That(AssetDatabase.IsValidFolder(Root), Is.True);
            Assert.That(AssetDatabase.IsValidFolder(Root + "/Game"), Is.True);
            Assert.That(AssetDatabase.IsValidFolder(Root + "/Game/Scenes"), Is.True);
        }

        [Test]
        public void EnsureFolderKeepsAnExistingFolderAndAcceptsBackslashes()
        {
            SceneBuilderSteps.EnsureFolder(Root + "/Game");
            SceneBuilderSteps.EnsureFolder(Root.Replace('/', '\\') + "\\Game\\");

            Assert.That(AssetDatabase.GetSubFolders(Root), Is.EqualTo(new[] { Root + "/Game" }));
        }

        [Test]
        public void EnsureFolderAcceptsAssetsItself()
        {
            Assert.DoesNotThrow(() => SceneBuilderSteps.EnsureFolder("Assets"));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("Packages/Game")]
        [TestCase("AssetsGame")]
        [TestCase("Assets//Game")]
        [TestCase("Assets/../Game")]
        [TestCase("Assets/./Game")]
        public void EnsureFolderRefusesFoldersOutsideAssets(string folder)
        {
            Assert.Throws<ArgumentException>(() => SceneBuilderSteps.EnsureFolder(folder));
            Assert.That(AssetDatabase.IsValidFolder(Root), Is.False);
        }

        [Test]
        public void TheFolderOfAScenePathIsItsParent()
        {
            Assert.That(SceneBuilderSteps.FolderOf("Assets/Game/Scenes/Game.unity"), Is.EqualTo("Assets/Game/Scenes"));
            Assert.That(SceneBuilderSteps.FolderOf("Assets/Game.unity"), Is.EqualTo("Assets"));
        }

        [TestCase("Game.unity")]
        [TestCase("Assets/Game/Scenes/Game.scene")]
        [TestCase("Assets/../Game.unity")]
        public void ABadScenePathIsRefusedBeforeAnythingIsMade(string path)
        {
            Assert.Throws<ArgumentException>(() => SceneBuilderSteps.Begin(path, "platformer"));
            Assert.Throws<ArgumentException>(() => SceneBuilderSteps.FolderOf(path));
        }

        [Test]
        public void SavingAnInvalidSceneIsRefused()
        {
            Assert.Throws<ArgumentException>(() => SceneBuilderSteps.Save(default(Scene), Root + "/Game.unity", "platformer"));
            Assert.That(AssetDatabase.IsValidFolder(Root), Is.False);
        }

        [Test]
        public void SavingToABadPathIsRefused()
        {
            Assert.Throws<ArgumentException>(() => SceneBuilderSteps.Save(SceneManager.GetActiveScene(), "Game.unity", "platformer"));
        }

        [Test]
        public void OnlyALoadedSceneIsAccepted()
        {
            Assert.Throws<ArgumentException>(() => SceneBuilderSteps.RequireLoaded(default(Scene)));
            Assert.DoesNotThrow(() => SceneBuilderSteps.RequireLoaded(SceneManager.GetActiveScene()));
        }
    }
}
