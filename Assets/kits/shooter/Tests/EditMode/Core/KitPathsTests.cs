using System;
using GameKit.Core;
using NUnit.Framework;

namespace Shooter.Core.Tests
{
    // Unity の EditMode テストと dotnet/Shooter.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class KitPathsTests
    {
        private const string _packageRoot = "Packages/com.omnistove.game-kit.shooter";

        [Test]
        public void DefaultRootIsTheRepositoryFolder()
        {
            Assert.That(KitPaths.NormalizeRoot(KitPaths.DefaultRoot), Is.EqualTo("Assets/kits/shooter"));
            Assert.That(KitPaths.Combine(KitPaths.DefaultRoot, KitPaths.ScenesFolderName), Is.EqualTo(KitPaths.DefaultScenesFolder));
        }

        [Test]
        public void ARelativeScenePathInTheTableIsPutUnderTheSceneRoot()
        {
            Assert.That(SceneTable.PathUnder(KitPaths.DefaultRoot, "Scenes/MainMenu.unity"), Is.EqualTo("Assets/kits/shooter/Scenes/MainMenu.unity"));
            Assert.That(SceneTable.PathUnder(_packageRoot, "Scenes\\Bootstrap.unity"), Is.EqualTo(_packageRoot + "/Scenes/Bootstrap.unity"));
            Assert.That(SceneTable.PathUnder(KitPaths.DefaultRoot, " /Scenes/Campaign01.unity "), Is.EqualTo("Assets/kits/shooter/Scenes/Campaign01.unity"));
        }

        [Test]
        public void AProjectPathInTheTableIsKeptAsItIs()
        {
            Assert.That(SceneTable.PathUnder(_packageRoot, "Assets/Game/Front/Title.unity"), Is.EqualTo("Assets/Game/Front/Title.unity"));
            Assert.That(SceneTable.PathUnder(KitPaths.DefaultRoot, "Packages/com.example.maps/Arena.unity"), Is.EqualTo("Packages/com.example.maps/Arena.unity"));
            Assert.That(SceneTable.PathUnder(KitPaths.DefaultRoot, "Assets\\Game\\Title.unity"), Is.EqualTo("Assets/Game/Title.unity"));
        }

        [Test]
        public void RootingTheTableKeepsTheIdsAndTheFadeLengths()
        {
            var spec = new SceneTransitionSpec(0.5f, 0.25f, 2f, new[]
            {
                new SceneEntry(MenuRoute.MainMenuSceneId, "Scenes/MainMenu.unity"),
                new SceneEntry("title", "Assets/Game/Front/Title.unity"),
            });

            var rooted = SceneTable.Rooted(spec, _packageRoot);

            Assert.That(rooted.FadeOutSeconds, Is.EqualTo(0.5f));
            Assert.That(rooted.FadeInSeconds, Is.EqualTo(0.25f));
            Assert.That(rooted.MinimumLoadingSeconds, Is.EqualTo(2f));
            Assert.That(rooted.Find(MenuRoute.MainMenuSceneId).ScenePath, Is.EqualTo(_packageRoot + "/Scenes/MainMenu.unity"));
            Assert.That(rooted.Find("title").ScenePath, Is.EqualTo("Assets/Game/Front/Title.unity"));
            Assert.That(spec.Find(MenuRoute.MainMenuSceneId).ScenePath, Is.EqualTo("Scenes/MainMenu.unity"), "the table read from the data is left as it is");
        }

        [Test]
        public void RootingTheTableNeedsATableAndAValidRoot()
        {
            Assert.Throws<ArgumentNullException>(() => SceneTable.Rooted(null, KitPaths.DefaultRoot));
            Assert.Throws<ArgumentException>(() => SceneTable.Rooted(SceneTransitionSpec.Default, ""));
            Assert.Throws<ArgumentException>(() => SceneTable.Rooted(SceneTransitionSpec.Default, "Assets/../Elsewhere"));
            Assert.Throws<ArgumentException>(() => SceneTable.PathUnder(KitPaths.DefaultRoot, " "));
            Assert.Throws<ArgumentException>(() => SceneTable.PathUnder(KitPaths.DefaultRoot, "../Scenes/MainMenu.unity"));
        }

        [Test]
        public void NormalizeRootUnifiesSeparatorsAndDropsTheTrailingSlash()
        {
            Assert.That(KitPaths.NormalizeRoot(" Assets\\Kit/ "), Is.EqualTo("Assets/Kit"));
            Assert.That(KitPaths.NormalizeRoot("Assets/kits/shooter//"), Is.EqualTo("Assets/kits/shooter"));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("/")]
        [TestCase("/Assets/kits/shooter")]
        [TestCase("Assets//game")]
        [TestCase("Assets/../game")]
        [TestCase("Assets/./game")]
        public void NormalizeRootRejectsBrokenRoots(string root)
        {
            Assert.Throws<ArgumentException>(() => KitPaths.NormalizeRoot(root));
        }

        [Test]
        public void CombinePutsTheRelativePathUnderTheRoot()
        {
            Assert.That(KitPaths.Combine("Assets/kits/shooter/", "Weapons/Rifle.asset"), Is.EqualTo("Assets/kits/shooter/Weapons/Rifle.asset"));
            Assert.That(KitPaths.Combine("Assets/kits/shooter", "/Rules\\Range.asset"), Is.EqualTo("Assets/kits/shooter/Rules/Range.asset"));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("../Rules")]
        [TestCase("Rules//Range.asset")]
        public void CombineRejectsBrokenRelativePaths(string relative)
        {
            Assert.Throws<ArgumentException>(() => KitPaths.Combine(KitPaths.DefaultRoot, relative));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("Sub/Scene")]
        [TestCase("Sub\\Scene")]
        public void ScenePathRejectsNamesThatAreNotFileNames(string sceneName)
        {
            Assert.Throws<ArgumentException>(() => KitPaths.ScenePath(KitPaths.DefaultRoot, sceneName));
        }
    }
}
