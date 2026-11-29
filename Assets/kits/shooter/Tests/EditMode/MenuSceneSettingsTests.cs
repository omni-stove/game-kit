using Shooter.Core;
using Shooter.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace Shooter.Tests.EditMode
{
    public sealed class MenuSceneSettingsTests
    {
        private MenuSceneSettings _settings;

        [SetUp]
        public void SetUp()
        {
            _settings = ScriptableObject.CreateInstance<MenuSceneSettings>();
            _settings.name = "GameMenuScenes";
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_settings);
        }

        [Test]
        public void ANewAssetStartsWithTheDefaultIds()
        {
            Assert.That(_settings.MainMenu, Is.EqualTo(MenuRoute.MainMenuSceneId));
            Assert.That(_settings.Range, Is.EqualTo(MenuRoute.RangeSceneId));
            Assert.That(_settings.Campaign, Is.EqualTo(MenuRoute.CampaignSceneId));
            Assert.That(_settings.ToScenes().ToString(), Is.EqualTo(MenuScenes.Default.ToString()));
        }

        [Test]
        public void TheAssetOverridesTheCampaignSceneId()
        {
            _settings.Campaign = "chapter-1";

            var scenes = _settings.ToScenes();

            Assert.That(scenes.Campaign, Is.EqualTo("chapter-1"));
            Assert.That(scenes.MainMenu, Is.EqualTo(MenuRoute.MainMenuSceneId));
            Assert.That(MenuRoute.Plan(MenuDestination.Campaign, scenes).SceneId, Is.EqualTo("chapter-1"));
        }

        [Test]
        public void AnEmptyFieldFallsBackToTheDefault()
        {
            _settings.MainMenu = "";
            _settings.Campaign = null;

            var scenes = _settings.ToScenes();

            Assert.That(scenes.MainMenu, Is.EqualTo(MenuRoute.MainMenuSceneId));
            Assert.That(scenes.Campaign, Is.EqualTo(MenuRoute.CampaignSceneId));
        }

        [Test]
        public void APathInsteadOfAnIdIsReportedWithTheAssetName()
        {
            _settings.Range = "Levels/Training.unity";

            var e = Assert.Throws<MenuSceneSettingsException>(() => _settings.ToScenes());

            Assert.That(e.Message, Does.StartWith("menu scene settings 'GameMenuScenes': "));
            Assert.That(e.Message, Does.Contain("Levels/Training.unity"));
            Assert.That(e.Message, Does.Contain("scene table"));
            Assert.That(e.InnerException, Is.InstanceOf<System.ArgumentException>());
        }

        [Test]
        public void ResetToDefaultsRestoresTheIds()
        {
            _settings.MainMenu = "title";
            _settings.Range = "training";
            _settings.Campaign = "chapter-1";

            _settings.ResetToDefaults();

            Assert.That(_settings.ToScenes().ToString(), Is.EqualTo(MenuScenes.Default.ToString()));
        }

        [Test]
        public void AnEmptySceneRootIsTheKitRoot()
        {
            Assert.That(_settings.ToSceneRoot(), Is.EqualTo(KitPaths.DefaultRoot));

            _settings.SceneRoot = "  ";

            Assert.That(_settings.ToSceneRoot(), Is.EqualTo(KitPaths.DefaultRoot));
        }

        [Test]
        public void TheSceneRootIsNormalizedAndResetClearsIt()
        {
            _settings.SceneRoot = "Assets\\MyGame\\";

            Assert.That(_settings.ToSceneRoot(), Is.EqualTo("Assets/MyGame"));

            _settings.ResetToDefaults();

            Assert.That(_settings.SceneRoot, Is.Empty);
        }

        [Test]
        public void AnInvalidSceneRootIsReportedWithTheAssetName()
        {
            _settings.name = "BrokenRoot";
            _settings.SceneRoot = "Assets/../Elsewhere";

            var e = Assert.Throws<MenuSceneSettingsException>(() => _settings.ToSceneRoot());

            Assert.That(e.Message, Does.Contain("BrokenRoot"));
        }

        [Test]
        public void WithoutAnAssetTheDefaultsAreLoaded()
        {
            Assume.That(MenuSceneSettings.Load(), Is.Null, "this project provides its own Resources/" + MenuSceneSettings.ResourcePath);

            Assert.That(MenuSceneSettings.LoadScenes(), Is.SameAs(MenuScenes.Default));
            Assert.That(MenuSceneSettings.LoadSceneRoot(), Is.EqualTo(KitPaths.DefaultRoot));
        }
    }
}
