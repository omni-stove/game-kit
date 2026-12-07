using NUnit.Framework;
using UnityEngine;

namespace GameKit.Runtime.Tests
{
    public sealed class VoiceHudTests
    {
        [Test]
        public void TheDefaultKeysHangOffTheVoiceHudPrefix()
        {
            var keys = new VoiceHudKeys();

            Assert.That(keys.KeyPrefix, Is.EqualTo("voice.hud."));
            Assert.That(keys.PushToTalk, Is.EqualTo("voice.hud.pushToTalk"));
            Assert.That(keys.OpenMic, Is.EqualTo("voice.hud.openMic"));
            Assert.That(keys.OrderPrefix, Is.EqualTo("voice.hud.order."));
            Assert.That(keys.RefusedPrefix, Is.EqualTo("voice.hud.refused."));
            Assert.That(keys.HeardPrefix, Is.EqualTo("voice.hud.heard."));
            Assert.That(keys.AllSquads, Is.EqualTo("voice.hud.allSquads"));
            Assert.That(keys.LastTarget, Is.EqualTo("voice.hud.lastTarget"));
        }

        [Test]
        public void AGamePrefixMovesEveryBlankKey()
        {
            var keys = new VoiceHudKeys(" game.voice. ", refusedPrefix: " game.custom.refused. ", allSquads: " ");

            Assert.That(keys.KeyPrefix, Is.EqualTo("game.voice."));
            Assert.That(keys.PushToTalk, Is.EqualTo("game.voice.pushToTalk"));
            Assert.That(keys.RefusedPrefix, Is.EqualTo("game.custom.refused."));
            Assert.That(keys.AllSquads, Is.EqualTo("game.voice.allSquads"));
        }

        [Test]
        public void ABlankPrefixFallsBackToTheDefault()
        {
            var keys = new VoiceHudKeys(" ", string.Empty, null, "custom.order.");

            Assert.That(keys.KeyPrefix, Is.EqualTo(VoiceHudKeys.DefaultKeyPrefix));
            Assert.That(keys.PushToTalk, Is.EqualTo(VoiceHudKeys.DefaultKeyPrefix + VoiceHudKeys.PushToTalkName));
            Assert.That(keys.OpenMic, Is.EqualTo(VoiceHudKeys.DefaultKeyPrefix + VoiceHudKeys.OpenMicName));
            Assert.That(keys.OrderPrefix, Is.EqualTo("custom.order."));
        }

        [Test]
        public void TheStandInKeepsWhatItWasToldToShow()
        {
            var host = new GameObject("VoiceView");
            try
            {
                var view = host.AddComponent<StandInVoiceView>();
                Assert.That(view, Is.InstanceOf<VoiceView>());
                Assert.That(view.Hint, Is.Empty);
                Assert.That(view.Listening, Is.EqualTo(VoiceListening.Idle));

                view.ShowHint("V");
                view.ShowListening(VoiceListening.Recognizing);
                view.ShowResult("go north", "north", true);
                view.ShowReply("Alpha", "Roger");
                view.ShowHint(null);

                Assert.That(view.Hint, Is.Empty);
                Assert.That(view.Listening, Is.EqualTo(VoiceListening.Recognizing));
                Assert.That(view.Heard, Is.EqualTo("go north"));
                Assert.That(view.Line, Is.EqualTo("north"));
                Assert.That(view.Refused, Is.True);
                Assert.That(view.Speaker, Is.EqualTo("Alpha"));
                Assert.That(view.Reply, Is.EqualTo("Roger"));
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void TheStandInShowsTheResultAndTheReplyForTheConfiguredSeconds()
        {
            var host = new GameObject("VoiceView");
            try
            {
                var view = host.AddComponent<StandInVoiceView>();
                Assert.That(view.ResultSeconds, Is.EqualTo(StandInVoiceView.DefaultResultSeconds));
                Assert.That(view.ReplySeconds, Is.EqualTo(StandInVoiceView.DefaultReplySeconds));
                view.ResultSeconds = 2f;
                view.ReplySeconds = -1f;
                var now = Time.unscaledTime;

                view.ShowResult("heard", "line", false);
                view.ShowReply(string.Empty, "reply");

                Assert.That(view.ShowsResultAt(now + 1f), Is.True);
                Assert.That(view.ShowsResultAt(now + 3f), Is.False);
                Assert.That(view.ReplySeconds, Is.EqualTo(0f), "a negative time is read as zero");
                Assert.That(view.ShowsReplyAt(now + 1f), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void TheStandInMarkBlinksWhileListeningAndStaysWhileRecognizing()
        {
            var host = new GameObject("VoiceView");
            try
            {
                var view = host.AddComponent<StandInVoiceView>();
                var blink = StandInVoiceView.DefaultMarkBlinkSeconds;

                Assert.That(view.ShowsMarkAt(0f), Is.False, "no mark while idle");

                view.ShowListening(VoiceListening.Listening);
                Assert.That(view.ShowsMarkAt(blink * 0.5f), Is.True);
                Assert.That(view.ShowsMarkAt(blink * 1.5f), Is.False);
                Assert.That(view.ShowsMarkAt(blink * 2.5f), Is.True);

                view.ShowListening(VoiceListening.Recognizing);
                Assert.That(view.ShowsMarkAt(blink * 1.5f), Is.True);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }
    }
}
