using System.Collections.Generic;
using System.Text.RegularExpressions;
using GameKit.Core;
using Shooter.Core;
using Shooter.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Shooter.Tests.EditMode
{
    public sealed class KillCamViewTests
    {
        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            GameSignals.ResetAll();
            foreach (var created in _created)
            {
                if (created != null)
                {
                    Object.DestroyImmediate(created);
                }
            }

            _created.Clear();
        }

        private const int Enemy1 = 1;
        private const int Enemy2 = 2;
        private const int Player3 = 3;

        [Test]
        public void TheKillersNameInTheCaptionIsNotReadAsRichText()
        {
            var view = CreateHudView(out var element);
            Roster(new Participant(Player3, "<size=900>A", Team.Bravo, false));

            LogAssert.Expect(LogType.Log, new Regex(@"^\[KillCam\] showing the frame "".*<size=900>A.*""$"));
            GameSignals.KillCam.Publish(PlayerKill(Player3, 4f, 0f));

            var caption = element.Q<Label>(KillCamView.CaptionName);
            Assert.That(caption.text, Is.EqualTo(view.Caption));
            Assert.That(caption.text, Does.Contain("<size=900>A"));
            Assert.That(caption.enableRichText, Is.False);
        }

        [Test]
        public void CaptionNamesThePlayerFromTheRosterAndTheEnemyFromItsKey()
        {
            var roster = new ParticipantTable();
            roster.Set(new Participant(Player3, "Raven", Team.Bravo, false));

            var player = KillCamText.Caption(PlayerKill(Player3, 4f, 0f), roster);
            Assert.That(player.Key, Is.EqualTo("hud.killCam.caption"));
            Assert.That(Localizer.Resolve(player), Is.EqualTo("キルカム Raven"));

            var enemy = KillCamText.Caption(EnemyKill(Enemy1, "enemy.name.sniper", 4f, 0f), roster);
            Assert.That(Localizer.Resolve(enemy), Is.EqualTo("キルカム 狙撃兵"));
            Assert.That(Localizer.TableOf(GameLanguage.English).Resolve(enemy), Is.EqualTo("KILLCAM Sniper"));

            Assert.That(Localizer.Resolve(KillCamText.Caption(PlayerKill(7, 4f, 0f), roster)), Is.EqualTo("キルカム " + KillFeedText.Unknown(7)));
            Assert.That(Localizer.Resolve(KillCamText.Caption(PlayerKill(7, 4f, 0f), null)), Is.EqualTo("キルカム " + KillFeedText.Unknown(7)));
        }

        [Test]
        public void EveryEnemyArchetypeHasANameInEveryLanguage()
        {
            foreach (EnemyArchetype archetype in System.Enum.GetValues(typeof(EnemyArchetype)))
            {
                var key = EnemyDefinition.DefaultNameKeyOf(archetype);
                Assert.That(Localizer.TableOf(GameLanguage.Japanese).Contains(key), Is.True, key);
                Assert.That(Localizer.TableOf(GameLanguage.English).Contains(key), Is.True, key);
            }
        }

        [Test]
        public void RenamingTheEnemyObjectDoesNotChangeTheCaption()
        {
            var view = CreateHudView(out _);
            var enemy = new GameObject("EnemyRifleman(Clone)");
            _created.Add(enemy);
            var definition = ScriptableObject.CreateInstance<EnemyDefinition>();
            _created.Add(definition);
            enemy.AddComponent<EnemyAgent>().Definition = definition;

            LogAssert.Expect(LogType.Log, new Regex(@"^\[KillCam\] showing the frame "".*ライフル兵.*""$"));
            GameSignals.KillCam.Publish(EnemyKill(Enemy1, PlayerDeathCamera.EnemyNameKeyOf(enemy), 4f, 0f));
            var before = view.Caption;

            enemy.name = "Renamed";
            GameSignals.KillCam.Publish(EnemyKill(Enemy1, PlayerDeathCamera.EnemyNameKeyOf(enemy), 4f, 1f));

            Assert.That(view.Caption, Is.EqualTo(before));
            Assert.That(view.Caption, Does.Not.Contain("EnemyRifleman").And.Not.Contain("Renamed"));
        }

        [Test]
        public void WithoutAReplayTheFrameIsHidden()
        {
            CreateHudView(out var element);

            Assert.That(element.style.display.value, Is.EqualTo(DisplayStyle.None));
        }

        [Test]
        public void ThePublishedReplayShowsTheCaptionAndProgressUntilItIsCleared()
        {
            var view = CreateHudView(out var element);
            Roster(new Participant(Enemy1, "Enemy-1", Team.Bravo, false));
            var caption = KillCamText.Caption(LocalizedText.Literal("Enemy-1"));
            var status = PlayerKill(Enemy1, 4f, 0f);

            LogAssert.Expect(LogType.Log, new Regex(@"^\[KillCam\] showing the frame "".*Enemy-1.*""$"));
            GameSignals.KillCam.Publish(status);

            Assert.That(view.IsShown, Is.True);
            Assert.That(view.Caption, Is.EqualTo(Localizer.Resolve(caption)));
            Assert.That(view.Caption, Does.Contain("Enemy-1").And.Not.Contain("hud.killCam.caption"));
            Assert.That(element.Q<Label>(KillCamView.CaptionName).text, Is.EqualTo(view.Caption));
            Assert.That(element.style.display.value, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(view.Progress, Is.EqualTo(0f));

            GameSignals.KillCam.Publish(status.At(1f));
            Assert.That(view.Progress, Is.EqualTo(0.25f));
            Assert.That(element.Q(KillCamView.ProgressName).style.width.value, Is.EqualTo(Length.Percent(25f)));
            GameSignals.KillCam.Publish(status.At(4f));
            Assert.That(view.Progress, Is.EqualTo(1f));

            LogAssert.Expect(LogType.Log, "[KillCam] hiding the frame");
            GameSignals.KillCam.Clear();
            Assert.That(view.IsShown, Is.False);
            Assert.That(view.Caption, Is.Empty);
            Assert.That(element.style.display.value, Is.EqualTo(DisplayStyle.None));
        }

        [Test]
        public void AReplayOfAnotherKillerReplacesTheCaption()
        {
            var view = CreateHudView(out _);
            Roster(new Participant(Enemy1, "Enemy-1", Team.Bravo, false), new Participant(Enemy2, "Enemy-2", Team.Bravo, false));
            LogAssert.Expect(LogType.Log, new Regex(@"^\[KillCam\] showing the frame "".*Enemy-1.*""$"));
            GameSignals.KillCam.Publish(PlayerKill(Enemy1, 4f, 2f));

            LogAssert.Expect(LogType.Log, new Regex(@"^\[KillCam\] showing the frame "".*Enemy-2.*""$"));
            GameSignals.KillCam.Publish(PlayerKill(Enemy2, 2f, 0.5f));

            Assert.That(view.Caption, Does.Contain("Enemy-2").And.Not.Contain("Enemy-1"));
            Assert.That(view.Progress, Is.EqualTo(0.25f));
        }

        [Test]
        public void AReplayPublishedBeforeBindingAppearsWhenTheElementArrives()
        {
            var host = new GameObject("Hud");
            _created.Add(host);
            var view = host.AddComponent<KillCamView>();
            Roster(new Participant(Enemy1, "Enemy-1", Team.Bravo, false));
            GameSignals.KillCam.Publish(PlayerKill(Enemy1, 4f, 2f));
            Assert.That(view.IsShown, Is.False, "an unbound view does not follow the signal");

            var root = LoadLayout();
            LogAssert.Expect(LogType.Log, new Regex(@"^\[KillCam\] showing the frame "".*Enemy-1.*""$"));
            view.Bind(root);

            var element = root.Q(KillCamView.UxmlName);
            Assert.That(element.style.display.value, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(element.Q<Label>(KillCamView.CaptionName).text, Does.Contain("Enemy-1"));
            Assert.That(view.Progress, Is.EqualTo(0.5f));
        }

        [Test]
        public void AnUnboundViewStopsFollowingTheSignal()
        {
            var view = CreateHudView(out _);
            view.Unbind();

            GameSignals.KillCam.Publish(PlayerKill(Enemy1, 4f, 0f));

            Assert.That(view.IsShown, Is.False);
        }

        private static void Roster(params Participant[] participants)
        {
            var table = new ParticipantTable();
            foreach (var participant in participants)
            {
                table.Set(participant);
            }

            GameSignals.Participants.Publish(table);
        }

        private static KillCamStatus PlayerKill(int killerId, float duration, float elapsed)
        {
            return new KillCamStatus(killerId, string.Empty, "rifle", duration, elapsed, 1f);
        }

        private static KillCamStatus EnemyKill(int killerId, string nameKey, float duration, float elapsed)
        {
            return new KillCamStatus(killerId, nameKey, "rifle", duration, elapsed, 1f);
        }

        private KillCamView CreateHudView(out VisualElement element)
        {
            var hud = Hud.Create("KillCamViewTests.Hud");
            _created.Add(hud.gameObject);
            _created.Add(hud.OwnedPanelSettings);
            var view = hud.KillCam;
            Assert.That(view, Is.Not.Null, "the HUD carries the kill cam view");

            // Edit Mode では UIDocument が木を作らないことがあるので、同じレイアウトを読んで渡す
            var root = LoadLayout();
            view.Bind(root);
            element = root.Q(KillCamView.UxmlName);
            return view;
        }

        private static VisualElement LoadLayout()
        {
            var layout = Resources.Load<VisualTreeAsset>(Hud.LayoutResourcePath);
            Assert.That(layout, Is.Not.Null);
            return layout.Instantiate();
        }
    }
}
