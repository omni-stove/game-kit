using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using GameKit.Core;
using GameKit.Runtime;
using Shooter.Core;
using Shooter.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Shooter.Tests.EditMode
{
    // Edit Mode では MonoBehaviour の OnEnable が走らず SubtitleFeed を購読しないので、Show と Tick を直接呼ぶ。
    public sealed class SubtitleViewTests
    {
        private readonly List<Object> _created = new List<Object>();
        private ControlSettings _appliedBefore;
        private float _volumeBefore;

        [SetUp]
        public void SetUp()
        {
            _appliedBefore = AppliedControlSettings.Current;
            _volumeBefore = AudioListener.volume;
            AppliedControlSettings.Apply(ControlSettings.Default.WithShowSubtitles(true));
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var created in _created)
            {
                if (created != null)
                {
                    Object.DestroyImmediate(created);
                }
            }

            _created.Clear();
            SubtitleFeed.ClearSubscribers();
            SquadReplyFeed.ClearSubscribers();
            SpeechFeed.ClearSubscribers();
            AppliedControlSettings.Apply(_appliedBefore);
            AudioListener.volume = _volumeBefore;
        }

        [Test]
        public void TheLayoutHasTheSubtitleArea()
        {
            Assert.That(CloneLayout().Q<VisualElement>(SubtitleView.UxmlName), Is.Not.Null);
        }

        [Test]
        public void HudAddViewsAttachesTheSubtitles()
        {
            var hud = Hud.Create("SubtitleViewTests.Hud");
            _created.Add(hud.gameObject);
            _created.Add(hud.OwnedPanelSettings);

            Assert.That(hud.Subtitles, Is.Not.Null, "Hud.AddViews attaches the subtitles");
        }

        [Test]
        public void GunshotsAreShownWithTheirDirection()
        {
            var view = CreateBoundView();

            view.Show(new SoundCueSource(SoundCueKind.Gunshot.Id(), new Vector3(0f, 1.6f, 1f), 120f));
            Assert.That(Texts(view), Is.EqualTo(new[] { "[銃声 正面]" }));
            Assert.That(view.Element.style.display.value, Is.EqualTo(DisplayStyle.Flex));

            view.Show(new SoundCueSource(SoundCueKind.Gunshot.Id(), new Vector3(0f, 1.6f, -15f), 120f));
            Assert.That(Texts(view), Is.EqualTo(new[] { "[銃声 後ろ]" }), "the same kind stays on one line");
        }

        [Test]
        public void DifferentKindsGetTheirOwnLines()
        {
            var view = CreateBoundView();

            view.Show(new SoundCueSource(SoundCueKind.Footstep.Id(), new Vector3(-5f, 0f, 0f), 30f));
            view.Show(new SoundCueSource(SoundCueKind.Explosion.Id(), new Vector3(0f, 0f, 60f), 500f));
            view.Show(new SoundCueSource(SoundCueKind.Reload.Id(), null, 120f));

            Assert.That(Texts(view), Is.EqualTo(new[] { "[足音 左]", "[爆発 正面 遠く]", "[リロード]" }));
            Assert.That(
                view.Element.Query<Label>(className: SubtitleView.LineClass).ToList().Count(),
                Is.EqualTo(3));
        }

        [Test]
        public void ALineDisappearsThreeSecondsAfterItsLastCue()
        {
            var view = CreateBoundView();
            view.Show(new SoundCueSource(SoundCueKind.Gunshot.Id(), new Vector3(10f, 0f, 0f), 120f));

            view.Tick(2f);
            view.Show(new SoundCueSource(SoundCueKind.Gunshot.Id(), new Vector3(10f, 0f, 0f), 120f));
            view.Tick(2.5f);
            Assert.That(Texts(view), Is.EqualTo(new[] { "[銃声 右]" }), "the second shot extended it");

            view.Tick(0.6f);
            Assert.That(view.Lines, Is.Empty);
            Assert.That(view.Element.style.display.value, Is.EqualTo(DisplayStyle.None));
            Assert.That(view.Element.Query<Label>(className: SubtitleView.LineClass).ToList(), Is.Empty);
        }

        [Test]
        public void SoundsTooFarToHearAreNotShown()
        {
            var view = CreateBoundView();

            view.Show(new SoundCueSource(SoundCueKind.Footstep.Id(), new Vector3(0f, 0f, 31f), 30f));

            Assert.That(view.Lines, Is.Empty);
        }

        [Test]
        public void NothingIsShownWhileSubtitlesAreOff()
        {
            AppliedControlSettings.Apply(ControlSettings.Default);
            var view = CreateBoundView();

            view.Show(new SoundCueSource(SoundCueKind.Gunshot.Id(), new Vector3(0f, 0f, 5f), 120f));

            Assert.That(view.ShowsSubtitles, Is.False);
            Assert.That(view.Lines, Is.Empty);
            Assert.That(view.Element.style.display.value, Is.EqualTo(DisplayStyle.None));
        }

        [Test]
        public void TheViewKeepsItsLinesWhenTheTreeIsRebuilt()
        {
            var view = CreateBoundView();
            view.Show(new SoundCueSource(SoundCueKind.Explosion.Id(), new Vector3(0f, 0f, 5f), 500f));
            var oldElement = view.Element;

            view.Bind(CloneLayout());

            Assert.That(oldElement.Query<Label>(className: SubtitleView.LineClass).ToList(), Is.Empty);
            Assert.That(Texts(view), Is.EqualTo(new[] { "[爆発 正面]" }));
        }

        [Test]
        public void ASquadReplyBecomesTheBotsLineEvenWithSubtitlesOff()
        {
            AppliedControlSettings.Apply(ControlSettings.Default.WithShowSubtitles(false));
            var view = CreateBoundView();

            view.Show(SquadOrderReply.Accepted("Bot_1", BotErrandKind.Hold));
            Assert.That(Texts(view), Is.EqualTo(new[] { "Bot_1: 了解、そこを守る" }));

            view.Show(SquadOrderReply.TargetDown("Bot_1"));
            Assert.That(Texts(view), Is.EqualTo(new[] { "Bot_1: 片付けた、戻る" }), "the same bot stays on one line");
        }

        [Test]
        public void SquadRepliesReachEverySubscriber()
        {
            var received = new List<SquadOrderReply>();
            Action<SquadOrderReply> thrower = _ => throw new InvalidOperationException("boom");
            SquadReplyFeed.Replied += thrower;
            SquadReplyFeed.Replied += received.Add;
            LogAssert.Expect(LogType.Exception, new Regex("boom"));

            SquadReplyFeed.Reply(SquadOrderReply.Accepted("Bot_1", BotErrandKind.Attack));

            Assert.That(received, Is.EqualTo(new[] { SquadOrderReply.Accepted("Bot_1", BotErrandKind.Attack) }));
        }

        [Test]
        public void ClearingTheSquadFeedKeepsTheSoundCueSubscribers()
        {
            var cues = new List<SoundCueSource>();
            var replies = new List<SquadOrderReply>();
            SubtitleFeed.CuePlayed += cues.Add;
            SquadReplyFeed.Replied += replies.Add;

            SquadReplyFeed.ClearSubscribers();
            SquadReplyFeed.Reply(SquadOrderReply.TargetDown("Bot_1"));
            SubtitleFeed.Raise(SoundCueKind.Gunshot.Id(), Vector3.zero, 120f);

            Assert.That(replies, Is.Empty);
            Assert.That(cues, Has.Count.EqualTo(1), "the sound cue subscribers belong to the core SubtitleFeed");
        }

        [Test]
        public void ASpeechBecomesItsOwnLineEvenWithSubtitlesOff()
        {
            AppliedControlSettings.Apply(ControlSettings.Default.WithShowSubtitles(false));
            var view = CreateBoundView();

            view.Show(new SubtitleSpeech("Alpha", "Alpha: 前進"));
            view.Show(new SubtitleSpeech("Bravo", "Bravo: 援護する"));

            Assert.That(Texts(view), Is.EqualTo(new[] { "Alpha: 前進", "Bravo: 援護する" }));
        }

        [Test]
        public void ClearingTheSoundCueFeedKeepsTheSpeechSubscribers()
        {
            var received = new List<SubtitleSpeech>();
            SpeechFeed.Spoken += received.Add;

            SubtitleFeed.ClearSubscribers();
            SpeechFeed.Say("Alpha", "前進");

            Assert.That(received, Has.Count.EqualTo(1), "the speech subscribers belong to SpeechFeed");
        }

        [Test]
        public void AKindWithoutASubtitleInTheDataIsNotShown()
        {
            var view = CreateBoundView();

            view.Show(new SoundCueSource("glass", new Vector3(0f, 1.6f, 1f), 120f));

            Assert.That(view.Lines, Is.Empty);
            Assert.That(view.Element.style.display.value, Is.EqualTo(DisplayStyle.None));
        }

        [Test]
        public void AThrowingSubscriberDoesNotStopTheOthers()
        {
            var received = new List<SoundCueSource>();
            Action<SoundCueSource> thrower = _ => throw new InvalidOperationException("boom");
            SubtitleFeed.CuePlayed += thrower;
            SubtitleFeed.CuePlayed += received.Add;
            LogAssert.Expect(LogType.Exception, new Regex("boom"));

            SubtitleFeed.Raise(SoundCueKind.Reload.Id(), Vector3.one, 120f);

            Assert.That(received.Count(), Is.EqualTo(1));
            Assert.That(received[0].KindId, Is.EqualTo(SoundCueKinds.ReloadId));
            Assert.That(received[0].Position, Is.EqualTo((Vector3?)Vector3.one));
            Assert.That(received[0].AudibleDistance, Is.EqualTo(120f));
        }

        [Test]
        public void TheLineBackgroundStartsAtTheOpacityTheLayoutUsedBefore()
        {
            var view = CreateBoundView();

            view.Show(new SoundCueSource(SoundCueKind.Reload.Id(), null, 120f));

            var background = view.LineLabels.Single().style.backgroundColor.value;
            Assert.That(background.r, Is.Zero);
            Assert.That(background.g, Is.Zero);
            Assert.That(background.b, Is.Zero);
            Assert.That(background.a, Is.EqualTo(0.6f).Within(1e-6f), "60% is the rgba(0, 0, 0, 0.6) of Hud.uss");
        }

        [Test]
        public void TheLineBackgroundTakesTheChosenOpacity()
        {
            AppliedControlSettings.Apply(ControlSettings.Default.WithShowSubtitles(true).WithAccessibility(
                AccessibilitySettings.Default.With(AccessibilityValue.SubtitleBackgroundOpacity, 100)));
            var view = CreateBoundView();

            view.Show(new SoundCueSource(SoundCueKind.Reload.Id(), null, 120f));
            view.Show(new SubtitleSpeech("Alpha", "前進"));

            Assert.That(view.LineLabels, Has.Count.EqualTo(2));
            foreach (var label in view.LineLabels)
            {
                Assert.That(label.style.backgroundColor.value.a, Is.EqualTo(1f));
            }
        }

        [Test]
        public void AnotherBackgroundColorKeepsTheChosenOpacity()
        {
            AppliedControlSettings.Apply(ControlSettings.Default.WithShowSubtitles(true).WithAccessibility(
                AccessibilitySettings.Default.With(AccessibilityValue.SubtitleBackgroundOpacity, 30)));
            var view = CreateBoundView();
            view.Show(new SoundCueSource(SoundCueKind.Reload.Id(), null, 120f));

            view.BackgroundColor = new Color(0.2f, 0.4f, 0.6f, 1f);

            var background = view.LineLabels.Single().style.backgroundColor.value;
            Assert.That(background.r, Is.EqualTo(0.2f).Within(1e-6f));
            Assert.That(background.g, Is.EqualTo(0.4f).Within(1e-6f));
            Assert.That(background.b, Is.EqualTo(0.6f).Within(1e-6f));
            Assert.That(background.a, Is.EqualTo(0.3f).Within(1e-6f), "the alpha of the color is not used");
        }

        [Test]
        public void LineBackgroundUsesTheColorAndTheOpacity()
        {
            var transparent = AccessibilitySettings.Default.With(AccessibilityValue.SubtitleBackgroundOpacity, 0);

            Assert.That(SubtitleView.LineBackground(Color.white, transparent), Is.EqualTo(new Color(1f, 1f, 1f, 0f)));
            Assert.Throws<ArgumentNullException>(() => SubtitleView.LineBackground(Color.white, null));
        }

        private SubtitleView CreateBoundView()
        {
            var gameObject = new GameObject(nameof(SubtitleView));
            _created.Add(gameObject);
            var view = gameObject.AddComponent<SubtitleView>();

            var viewer = new GameObject("viewer");
            _created.Add(viewer);
            viewer.transform.SetPositionAndRotation(new Vector3(0f, 1.6f, 0f), Quaternion.identity);
            view.Viewer = viewer.transform;

            view.Bind(CloneLayout());
            return view;
        }

        private static string[] Texts(SubtitleView view)
        {
            var labels = view.Element.Query<Label>(className: SubtitleView.LineClass).ToList();
            var texts = new string[labels.Count];
            for (var i = 0; i < labels.Count; i++)
            {
                texts[i] = labels[i].text;
            }

            return texts;
        }

        private static VisualElement CloneLayout()
        {
            var layout = Resources.Load<VisualTreeAsset>(Hud.LayoutResourcePath);
            Assert.That(layout, Is.Not.Null, "Assets/kits/shooter/Samples~/Demo/UI/Resources/Hud/Hud.uxml should be loadable from Resources");
            return layout.CloneTree();
        }
    }
}
