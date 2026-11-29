using System;
using GameKit.Core;
using NUnit.Framework;

namespace Shooter.Core.Tests
{
    // Unity の EditMode テストと dotnet/Shooter.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class MenuScenesTests
    {
        [Test]
        public void TheDefaultsAreTheMenuRouteIds()
        {
            var scenes = MenuScenes.Default;

            Assert.That(scenes.MainMenu, Is.EqualTo(MenuRoute.MainMenuSceneId));
            Assert.That(scenes.Range, Is.EqualTo(MenuRoute.RangeSceneId));
            Assert.That(scenes.Campaign, Is.EqualTo(MenuRoute.CampaignSceneId));
        }

        [Test]
        public void EachIdOverridesOnlyItsOwnScene()
        {
            var scenes = new MenuScenes("title", "training", "chapter-1");

            Assert.That(scenes.MainMenu, Is.EqualTo("title"));
            Assert.That(scenes.Range, Is.EqualTo("training"));
            Assert.That(scenes.Campaign, Is.EqualTo("chapter-1"));
            Assert.That(scenes.ToString(), Is.EqualTo("mainMenu=title range=training campaign=chapter-1"));
        }

        [Test]
        public void ABlankIdKeepsTheDefault()
        {
            var scenes = new MenuScenes(null, "", " chapter-1 ");

            Assert.That(scenes.MainMenu, Is.EqualTo(MenuRoute.MainMenuSceneId));
            Assert.That(scenes.Range, Is.EqualTo(MenuRoute.RangeSceneId));
            Assert.That(scenes.Campaign, Is.EqualTo("chapter-1"), "surrounding spaces are dropped");
        }

        [TestCase("Levels/Chapter1")]
        [TestCase("Levels\\Chapter1")]
        [TestCase("Chapter1.unity")]
        [TestCase("Chapter1.UNITY")]
        [TestCase("Assets/Game/Scenes/Chapter1.unity")]
        public void RejectsAPathOrAFileNameInsteadOfAnId(string id)
        {
            var e = Assert.Throws<ArgumentException>(() => new MenuScenes(null, null, id));

            Assert.That(e.ParamName, Is.EqualTo("campaign"));
            Assert.That(e.Message, Does.Contain(id));
            Assert.That(e.Message, Does.Contain("scene table"));
        }

        [Test]
        public void PlanSwitchesToTheConfiguredIds()
        {
            var scenes = new MenuScenes("title", "training", "chapter-1");

            Assert.That(MenuRoute.Plan(MenuDestination.Campaign, scenes).SceneId, Is.EqualTo("chapter-1"));
            Assert.That(MenuRoute.Plan(MenuDestination.Range, scenes).SceneId, Is.EqualTo("training"));
            Assert.That(MenuRoute.Plan(MenuDestination.Tutorial, scenes).SceneId, Is.EqualTo("training"));
            Assert.That(MenuRoute.Plan(MenuDestination.Tutorial, scenes).StartsTutorial, Is.True);
            Assert.That(MenuRoute.BackToMenu(scenes).SceneId, Is.EqualTo("title"));
            Assert.That(MenuRoute.Plan(MenuDestination.Quit, scenes).Kind, Is.EqualTo(MenuTransitionKind.Quit));
        }

        [Test]
        public void TheConfiguredIdsAreLookedUpInTheSceneTable()
        {
            var scenes = new MenuScenes(null, null, "chapter-1");
            var table = new SceneTransitionSpec(scenes: new[]
            {
                new SceneEntry("chapter-1", "Assets/Game/Levels/One/Opening.unity"),
                new SceneEntry(MenuRoute.MainMenuSceneId, "Assets/Game/Front/Title.unity"),
            });

            Assert.That(table.Find(MenuRoute.Plan(MenuDestination.Campaign, scenes).SceneId).ScenePath,
                Is.EqualTo("Assets/Game/Levels/One/Opening.unity"), "the file name does not have to match the id");
            Assert.That(table.Find(MenuRoute.BackToMenu(scenes).SceneId).ScenePath, Is.EqualTo("Assets/Game/Front/Title.unity"));
            Assert.That(table.Find(MenuRoute.Plan(MenuDestination.Range, scenes).SceneId), Is.Null, "an id missing from the table is not guessed");
        }

        [Test]
        public void WithoutDataTheRoutesAreTheDefaults()
        {
            foreach (var destination in MenuRoute.Destinations)
            {
                if (destination == MenuDestination.QuickMatch)
                {
                    continue;
                }

                Assert.That(
                    MenuRoute.Plan(destination, MenuScenes.Default).SceneId,
                    Is.EqualTo(MenuRoute.Plan(destination).SceneId),
                    destination.ToString());
            }

            Assert.That(MenuRoute.Plan(MenuDestination.Campaign, MenuScenes.Default).SceneId, Is.EqualTo(MenuRoute.CampaignSceneId));
            Assert.That(MenuRoute.BackToMenu(MenuScenes.Default).SceneId, Is.EqualTo(MenuRoute.MainMenuSceneId));
        }

        [Test]
        public void RejectsMissingScenes()
        {
            Assert.Throws<ArgumentNullException>(() => MenuRoute.Plan(MenuDestination.Campaign, null));
            Assert.Throws<ArgumentNullException>(() => MenuRoute.Plan(MenuDestination.Quit, null));
            Assert.Throws<ArgumentNullException>(() => MenuRoute.BackToMenu(null));
        }
    }
}
