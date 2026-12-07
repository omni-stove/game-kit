using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using GameKit.Core;
using Shooter.Core;
using Shooter.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Shooter.Tests.EditMode
{
    public sealed class MenuNavigatorTests
    {
        private FakeHost _host;

        [SetUp]
        public void SetUp()
        {
            _host = new FakeHost();
            MenuNavigator.Host = _host;
            MenuNavigator.Scenes = MenuScenes.Default;
            MenuNavigator.Table = MenuTestScenes.Table;
            MenuNavigator.TakeTutorialRequest();
            MenuNavigator.TakeReturnReason();
            CampaignLaunchSelection.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            MenuNavigator.Host = null;
            MenuNavigator.Scenes = null;
            MenuNavigator.Table = null;
            MenuNavigator.TakeTutorialRequest();
            MenuNavigator.TakeReturnReason();
            CampaignLaunchSelection.Clear();
            GameUi.OnlineStarter = null;
            Time.timeScale = 1f;
        }

        [Test]
        public void TheOnlineStarterTakesQuickMatchWithoutLoadingAScene()
        {
            var starter = new FakeStarter();
            GameUi.OnlineStarter = starter;

            Assert.That(MenuNavigator.Go(MenuDestination.QuickMatch, out var refusal), Is.True);
            Assert.That(refusal.IsEmpty, Is.True);
            starter.Refusal = MenuReturnReason.OnlineFailed(3, "no lobby");
            LogAssert.Expect(LogType.Log, MenuNavigator.LogTag + " QuickMatch refused (return=OnlineFailed exit=3 detail=\"no lobby\")");
            Assert.That(MenuNavigator.Go(MenuDestination.QuickMatch, out refusal), Is.False);
            Assert.That(refusal, Is.EqualTo(LocalizedText.Literal("no lobby")), "the menu turns the typed refusal into text");

            starter.Refusal = MenuReturnReason.Disconnected(
                DisconnectNotice.Classify(
                    Shooter.Protocol.MatchProtocol.DisconnectReasons.Rejected(DisconnectNotice.ServerDrainingDetail), false, "0.1.0",
                    Shooter.Protocol.MatchProtocol.DisconnectReasons), 5);
            LogAssert.Expect(LogType.Log, new Regex(Regex.Escape(MenuNavigator.LogTag + " QuickMatch refused (return=Disconnected exit=5 kind=Rejected")));
            Assert.That(MenuNavigator.Go(MenuDestination.QuickMatch, out refusal), Is.False);
            Assert.That(refusal, Is.EqualTo(DisconnectNoticeText.ServerDrainingMessage));
            Assert.That(MenuNavigator.Go(MenuDestination.Range), Is.True, "only the online buttons go to the starter");

            Assert.That(starter.Started, Is.EqualTo(new[] { MenuDestination.QuickMatch, MenuDestination.QuickMatch, MenuDestination.QuickMatch }));
            Assert.That(_host.Switched, Is.EqualTo(new[] { MenuRoute.RangeSceneId }));
        }

        [Test]
        public void WithoutAnOnlineClientQuickMatchReportsAndStays()
        {
            GameUi.OnlineStarter = null;
            LogAssert.Expect(LogType.Error, new Regex("no online client is installed"));

            Assert.That(MenuNavigator.Go(MenuDestination.QuickMatch, out var refusal), Is.False);

            Assert.That(refusal.IsEmpty, Is.True);
            Assert.That(_host.Switched, Is.Empty);
        }

        [Test]
        public void GoSwitchesToTheCampaignSceneIdSetByTheData()
        {
            _host.Scenes.Add(MenuTestScenes.ChapterScene);
            MenuNavigator.Scenes = new MenuScenes(null, null, MenuTestScenes.ChapterId);

            Assert.That(MenuNavigator.Go(MenuDestination.Campaign), Is.True);
            Assert.That(MenuNavigator.Go(MenuDestination.Range), Is.True);

            Assert.That(_host.Switched, Is.EqualTo(new[] { MenuTestScenes.ChapterId, MenuRoute.RangeSceneId }),
                "only the overridden scene changes, and the scene is opened by its id, not by its file name");
            Assert.That(MenuNavigator.ScenePathOf(MenuDestination.Campaign), Is.EqualTo(MenuTestScenes.ChapterScene));
        }

        [Test]
        public void ReturnSwitchesToTheMenuSetByTheData()
        {
            _host.Scenes.Add(MenuTestScenes.TitleScene);
            MenuNavigator.Scenes = new MenuScenes(MenuTestScenes.TitleId, null, null);

            Assert.That(MenuNavigator.ReturnToMenu(), Is.True);

            Assert.That(_host.Switched, Is.EqualTo(new[] { MenuTestScenes.TitleId }));
        }

        [Test]
        public void ASceneSetByTheDataThatIsNotInTheBuildIsReported()
        {
            MenuNavigator.Scenes = new MenuScenes(null, null, MenuTestScenes.ChapterId);
            LogAssert.Expect(LogType.Error, new Regex(Regex.Escape(MenuTestScenes.ChapterScene) + ".*not in the build settings"));

            Assert.That(MenuNavigator.Go(MenuDestination.Campaign), Is.False);

            Assert.That(_host.Switched, Is.Empty, "the default campaign scene is not opened instead");
            Assert.That(MenuNavigator.Plan(MenuDestination.Campaign).SceneId, Is.EqualTo(MenuTestScenes.ChapterId));
        }

        [Test]
        public void AnIdMissingFromTheSceneTableIsReportedAndNotGuessed()
        {
            MenuNavigator.Scenes = new MenuScenes(null, null, "Chapter9");
            _host.Scenes.Add("Assets/kits/shooter/Scenes/Chapter9.unity");
            LogAssert.Expect(LogType.Error, new Regex(Regex.Escape(MenuNavigator.LogTag + " Chapter9 is not an id in the scene table")));

            Assert.That(MenuNavigator.Go(MenuDestination.Campaign), Is.False);

            Assert.That(_host.Switched, Is.Empty, "a scene whose file name matches the id is not opened");
            Assert.That(MenuNavigator.ScenePathOf(MenuDestination.Campaign), Is.EqualTo("Chapter9"), "the notice names the id when the path is unknown");
        }

        [Test]
        public void WithoutDataTheDefaultScenesAreUsed()
        {
            Assume.That(MenuSceneSettings.Load(), Is.Null, "this project provides its own Resources/" + MenuSceneSettings.ResourcePath);
            MenuNavigator.Scenes = null;

            Assert.That(MenuNavigator.Scenes.ToString(), Is.EqualTo(MenuScenes.Default.ToString()));
            Assert.That(MenuNavigator.Go(MenuDestination.Campaign), Is.True);
            Assert.That(_host.Switched, Is.EqualTo(new[] { MenuRoute.CampaignSceneId }));
        }

        [Test]
        public void WithoutATableTheShooterScenesTableIsUsed()
        {
            MenuNavigator.Table = null;
            var table = new SceneTransitionSpec(scenes: new[] { new SceneEntry(MenuRoute.RangeSceneId, "Assets/Game/Range.unity") });
            Scenes.Table = table;
            try
            {
                Assert.That(MenuNavigator.Table, Is.SameAs(table));
                Assert.That(MenuNavigator.ScenePathOf(MenuDestination.Range), Is.EqualTo("Assets/Game/Range.unity"));
            }
            finally
            {
                Scenes.Table = null;
            }
        }

        [TestCase(MenuDestination.Campaign, MenuRoute.CampaignSceneId)]
        [TestCase(MenuDestination.Range, MenuRoute.RangeSceneId)]
        [TestCase(MenuDestination.Tutorial, MenuRoute.RangeSceneId)]
        public void GoSwitchesToTheDestinationScene(MenuDestination destination, string sceneId)
        {
            Assert.That(MenuNavigator.Go(destination), Is.True);

            Assert.That(_host.Switched, Is.EqualTo(new[] { sceneId }));
            Assert.That(_host.QuitCount, Is.Zero);
        }

        [Test]
        public void TutorialLeavesTheRequestForTheRangeOnce()
        {
            MenuNavigator.Go(MenuDestination.Tutorial);

            Assert.That(MenuNavigator.PendingTutorial, Is.True);
            Assert.That(MenuNavigator.TakeTutorialRequest(), Is.True);
            Assert.That(MenuNavigator.TakeTutorialRequest(), Is.False, "the request is handed over only once");

            MenuNavigator.Go(MenuDestination.Tutorial);
            MenuNavigator.Go(MenuDestination.Range);
            Assert.That(MenuNavigator.PendingTutorial, Is.False, "the plain range clears an unused request");
        }

        [Test]
        public void TutorialLeavesNoRequestWhenTheRangeIsNotInTheBuild()
        {
            _host.Missing.Add(MenuTestScenes.RangeScene);
            LogAssert.Expect(LogType.Error, new Regex(Regex.Escape(MenuTestScenes.RangeScene) + ".*not in the build settings"));

            Assert.That(MenuNavigator.Go(MenuDestination.Tutorial), Is.False);

            Assert.That(MenuNavigator.PendingTutorial, Is.False);
        }

        [Test]
        public void TutorialLeavesNoRequestWhenTheSwitchCannotStart()
        {
            _host.Refuses = true;

            Assert.That(MenuNavigator.Go(MenuDestination.Tutorial), Is.False);

            Assert.That(MenuNavigator.PendingTutorial, Is.False, "no request is left behind for a switch that never starts");
        }

        [Test]
        public void ReturnToMenuDropsAnUnusedTutorialRequest()
        {
            MenuNavigator.Go(MenuDestination.Tutorial);

            Assert.That(MenuNavigator.ReturnToMenu(), Is.True);

            Assert.That(MenuNavigator.PendingTutorial, Is.False);
        }

        [Test]
        public void QuitQuitsWithoutLoading()
        {
            Assert.That(MenuNavigator.Go(MenuDestination.Quit), Is.True);

            Assert.That(_host.QuitCount, Is.EqualTo(1));
            Assert.That(_host.Switched, Is.Empty);
        }

        [Test]
        public void GoFailsAndKeepsStateWhenTheSceneIsNotInTheBuild()
        {
            _host.Missing.Add(MenuTestScenes.RangeScene);
            LogAssert.Expect(LogType.Error, new Regex(Regex.Escape(MenuTestScenes.RangeScene) + ".*not in the build settings"));

            Assert.That(MenuNavigator.Go(MenuDestination.Tutorial), Is.False);

            Assert.That(_host.Switched, Is.Empty);
            Assert.That(MenuNavigator.PendingTutorial, Is.False, "no request is left behind for a scene that never loads");
        }

        [Test]
        public void ReturnToMenuCleansUpThenSwitchesToTheMainMenuWithTheNotice()
        {
            MenuNavigator.Go(MenuDestination.Tutorial);
            _host.Switched.Clear();
            Time.timeScale = 0f;
            var reasons = Shooter.Protocol.MatchProtocol.DisconnectReasons;
            var reason = MenuReturnReason.Disconnected(DisconnectNotice.Classify(reasons.ServerStopped, true, "0.1.0", reasons), 0);
            var calls = new List<int>();
            void Handler() => calls.Add(_host.Switched.Count);
            MenuNavigator.ReturningToMenu += Handler;
            try
            {
                Assert.That(MenuNavigator.ReturnToMenu(reason), Is.True);
            }
            finally
            {
                MenuNavigator.ReturningToMenu -= Handler;
            }

            Assert.That(calls, Is.EqualTo(new[] { 0 }), "listeners run once, before the menu scene is opened");
            Assert.That(_host.Switched, Is.EqualTo(new[] { MenuRoute.MainMenuSceneId }));
            Assert.That(Time.timeScale, Is.EqualTo(1f), "a paused game is resumed");
            Assert.That(MenuNavigator.PendingTutorial, Is.False);
            Assert.That(MenuNavigator.TakeReturnReason(), Is.SameAs(reason), "the typed reason is kept for the menu to turn into text");
            Assert.That(MenuNavigator.TakeReturnReason(), Is.Null, "the reason is shown only once");
        }

        [Test]
        public void ReturnToMenuWithoutAReasonLeavesNone()
        {
            Assert.That(MenuNavigator.ReturnToMenu(MenuReturnReason.OnlineFailed(3, "stale")), Is.True);
            Assert.That(MenuNavigator.ReturnToMenu(), Is.True);

            Assert.That(MenuNavigator.PendingReturnReason, Is.Null, "returning without a reason drops an earlier one");
        }

        [Test]
        public void AFailingListenerDoesNotStopTheReturn()
        {
            var after = 0;
            void Throwing() => throw new System.InvalidOperationException("boom");
            void Counting() => after++;
            MenuNavigator.ReturningToMenu += Throwing;
            MenuNavigator.ReturningToMenu += Counting;
            LogAssert.Expect(LogType.Exception, new Regex("boom"));
            try
            {
                Assert.That(MenuNavigator.ReturnToMenu(), Is.True);
            }
            finally
            {
                MenuNavigator.ReturningToMenu -= Throwing;
                MenuNavigator.ReturningToMenu -= Counting;
            }

            Assert.That(after, Is.EqualTo(1));
            Assert.That(_host.Switched.Count(), Is.EqualTo(1));
        }

        [Test]
        public void ReturnToMenuStaysWhenTheMenuIsNotInTheBuild()
        {
            _host.Missing.Add(MenuTestScenes.MainMenuScene);
            var called = false;
            void Handler() => called = true;
            MenuNavigator.ReturningToMenu += Handler;
            LogAssert.Expect(LogType.Error, new Regex(Regex.Escape(MenuTestScenes.MainMenuScene) + ".*not in the build settings"));
            try
            {
                Assert.That(MenuNavigator.ReturnToMenu(MenuReturnReason.OnlineFailed(3, "bye")), Is.False);
            }
            finally
            {
                MenuNavigator.ReturningToMenu -= Handler;
            }

            Assert.That(called, Is.False, "nothing is torn down when the game cannot leave");
            Assert.That(_host.Switched, Is.Empty);
            Assert.That(MenuNavigator.PendingReturnReason, Is.Null);
        }

        [Test]
        public void ReturnToMenuStaysWhenTheMenuIdIsNotInTheTable()
        {
            MenuNavigator.Scenes = new MenuScenes("Lobby", null, null);
            var called = false;
            void Handler() => called = true;
            MenuNavigator.ReturningToMenu += Handler;
            LogAssert.Expect(LogType.Error, new Regex(Regex.Escape(MenuNavigator.LogTag + " Lobby is not an id in the scene table")));
            try
            {
                Assert.That(MenuNavigator.ReturnToMenu(), Is.False);
            }
            finally
            {
                MenuNavigator.ReturningToMenu -= Handler;
            }

            Assert.That(called, Is.False);
            Assert.That(_host.Switched, Is.Empty);
        }

        [Test]
        public void StartCampaignSelectsTheLaunchAndSwitchesToTheMissionSceneById()
        {
            using (var missions = new CampaignTestCatalog())
            {
                MenuNavigator.Go(MenuDestination.Tutorial);
                _host.Switched.Clear();
                var launch = new CampaignLaunch(CampaignTestCatalog.Mission01, CampaignDifficulty.Easy);
                var order = new List<string>();

                Assert.That(
                    MenuNavigator.StartCampaign(missions.Catalog, launch, () => order.Add("before:" + _host.Switched.Count)),
                    Is.True);

                Assert.That(order, Is.EqualTo(new[] { "before:0" }), "beforeLoad runs once, before the scene is opened");
                Assert.That(_host.Switched, Is.EqualTo(new[] { MenuRoute.CampaignSceneId }), "the mission's path is looked up in the table");
                Assert.That(CampaignLaunchSelection.Current.ToString(), Is.EqualTo(launch.ToString()));
                Assert.That(MenuNavigator.PendingTutorial, Is.False, "the campaign clears an unused tutorial request");
            }
        }

        [Test]
        public void StartCampaignDoesNothingWhenTheMissionSceneIsNotInTheBuild()
        {
            using (var missions = new CampaignTestCatalog())
            {
                var called = false;
                LogAssert.Expect(LogType.Error, new Regex(Regex.Escape(CampaignTestCatalog.NotBuiltScene) + ".*not in the build settings"));

                Assert.That(
                    MenuNavigator.StartCampaign(
                        missions.Catalog,
                        new CampaignLaunch(CampaignTestCatalog.Mission02, CampaignDifficulty.Hard),
                        () => called = true),
                    Is.False);

                Assert.That(called, Is.False, "the save is not deleted for a mission that cannot start");
                Assert.That(_host.Switched, Is.Empty);
                Assert.That(CampaignLaunchSelection.Current, Is.Null);
            }
        }

        [Test]
        public void StartCampaignDoesNothingWhenTheMissionSceneIsNotInTheTable()
        {
            using (var missions = new CampaignTestCatalog())
            {
                MenuNavigator.Table = new SceneTransitionSpec(scenes: new[] { new SceneEntry(MenuRoute.MainMenuSceneId, MenuTestScenes.MainMenuScene) });
                var called = false;
                LogAssert.Expect(LogType.Error, new Regex(Regex.Escape(MenuTestScenes.CampaignScene) + " is not in the scene table"));

                Assert.That(
                    MenuNavigator.StartCampaign(
                        missions.Catalog,
                        new CampaignLaunch(CampaignTestCatalog.Mission01, CampaignDifficulty.Normal),
                        () => called = true),
                    Is.False);

                Assert.That(called, Is.False, "the save is not deleted for a mission that cannot start");
                Assert.That(_host.Switched, Is.Empty);
                Assert.That(CampaignLaunchSelection.Current, Is.Null);
            }
        }

        [Test]
        public void StartCampaignKeepsNoSelectionWhenTheSwitchCannotStart()
        {
            using (var missions = new CampaignTestCatalog())
            {
                _host.Refuses = true;
                LogAssert.Expect(LogType.Log, new Regex(@"^\[Campaign\] selected launch "));
                LogAssert.Expect(LogType.Error, new Regex(Regex.Escape(MenuNavigator.LogTag) + " campaign .* did not start: cannot switch to Campaign01"));

                Assert.That(
                    MenuNavigator.StartCampaign(missions.Catalog, new CampaignLaunch(CampaignTestCatalog.Mission01, CampaignDifficulty.Normal)),
                    Is.False);

                Assert.That(CampaignLaunchSelection.Current, Is.Null);
            }
        }

        [Test]
        public void StartCampaignLeavesEverythingWhenBeforeLoadFails()
        {
            using (var missions = new CampaignTestCatalog())
            {
                var launch = new CampaignLaunch(CampaignTestCatalog.Mission01, CampaignDifficulty.Normal);

                Assert.Throws<System.IO.IOException>(
                    () => MenuNavigator.StartCampaign(missions.Catalog, launch, () => throw new System.IO.IOException("locked")));

                Assert.That(_host.Switched, Is.Empty);
                Assert.That(CampaignLaunchSelection.Current, Is.Null);
            }
        }

        [Test]
        public void StartCampaignRejectsAnUnknownMission()
        {
            using (var missions = new CampaignTestCatalog())
            {
                Assert.Throws<System.ArgumentException>(
                    () => MenuNavigator.StartCampaign(missions.Catalog, new CampaignLaunch("Elsewhere", CampaignDifficulty.Normal)));
                Assert.Throws<System.ArgumentNullException>(
                    () => MenuNavigator.StartCampaign(null, new CampaignLaunch("Elsewhere", CampaignDifficulty.Normal)));
                Assert.Throws<System.ArgumentNullException>(() => MenuNavigator.StartCampaign(missions.Catalog, null));
                Assert.That(_host.Switched, Is.Empty);
            }
        }

        [Test]
        public void HostFallsBackToTheSceneManager()
        {
            MenuNavigator.Host = null;

            Assert.That(MenuNavigator.Host, Is.Not.Null);
            Assert.That(MenuNavigator.Host, Is.Not.SameAs(_host));
        }

        private sealed class FakeHost : IMenuSceneHost
        {
            public readonly List<string> Scenes = new List<string>
            {
                MenuTestScenes.MainMenuScene, MenuTestScenes.RangeScene, MenuTestScenes.CampaignScene,
            };

            public readonly HashSet<string> Missing = new HashSet<string>();
            public readonly List<string> Switched = new List<string>();
            public bool Refuses;
            public int QuitCount;

            public int BuildIndexOf(string path)
            {
                return Missing.Contains(path) ? -1 : Scenes.IndexOf(path);
            }

            public bool Go(string sceneId)
            {
                if (Refuses)
                {
                    return false;
                }

                Switched.Add(sceneId);
                return true;
            }

            public void Quit()
            {
                QuitCount++;
            }
        }

        private sealed class FakeStarter : IOnlineMatchStarter
        {
            public List<MenuDestination> Started { get; } = new List<MenuDestination>();

            public MenuReturnReason Refusal { get; set; }

            public bool Start(MenuDestination destination, out MenuReturnReason refusal)
            {
                Started.Add(destination);
                refusal = Refusal;
                return Refusal == null;
            }
        }
    }
}
