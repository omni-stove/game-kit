using System;
using GameKit.Runtime;
using NUnit.Framework;
using Rts.Core;
using Rts.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Rts.Tests
{
    public sealed class VoicePartsTests
    {
        [Test]
        public void AClipForTheSpeakerWinsOverAClipForAnySpeaker()
        {
            var any = AudioClip.Create("any", 1, 1, 8000, false);
            var bravo = AudioClip.Create("bravo", 1, 1, 8000, false);
            try
            {
                var clips = new[]
                {
                    new VoiceReplyClip(RtsVoiceSpec.DefaultAcceptedKey, any),
                    new VoiceReplyClip(RtsVoiceSpec.DefaultAcceptedKey, bravo, "rts.squad.bravo"),
                };

                Assert.That(VoiceReplyClip.Find(clips, Reply("rts.squad.bravo", RtsVoiceSpec.DefaultAcceptedKey)), Is.SameAs(bravo));
                Assert.That(VoiceReplyClip.Find(clips, Reply("rts.squad.alpha", RtsVoiceSpec.DefaultAcceptedKey)), Is.SameAs(any));
                Assert.That(VoiceReplyClip.Find(clips, Reply("rts.squad.alpha", RtsVoiceSpec.DefaultArrivedKey)), Is.Null);
            }
            finally
            {
                Object.DestroyImmediate(any);
                Object.DestroyImmediate(bravo);
            }
        }

        [Test]
        public void AnEntryWithoutAClipIsSkipped()
        {
            var clips = new[] { new VoiceReplyClip(RtsVoiceSpec.DefaultAcceptedKey, null) };

            Assert.That(VoiceReplyClip.Find(clips, Reply("rts.squad.bravo", RtsVoiceSpec.DefaultAcceptedKey)), Is.Null);
            Assert.That(VoiceReplyClip.Find(null, Reply("rts.squad.bravo", RtsVoiceSpec.DefaultAcceptedKey)), Is.Null);
            Assert.Throws<ArgumentNullException>(() => VoiceReplyClip.Find(clips, null));
        }

        [Test]
        public void TheFlashPaintsOnlyCellsOnTheMap()
        {
            var pixels = new Color32[4 * 3];
            var color = new Color32(1, 2, 3, 255);

            VoiceFlash.Paint(pixels, 4, 3, new[] { new Cell(0, 0), new Cell(3, 2), new Cell(-1, 0), new Cell(4, 0), new Cell(0, 3) }, color);

            // 画素は左下から並ぶので、マップの 1 行目 (y = 0) は画素の一番上の行になる。
            Assert.That(pixels[8], Is.EqualTo(color));
            Assert.That(pixels[3], Is.EqualTo(color));
            var painted = 0;
            foreach (var pixel in pixels)
            {
                painted += pixel.Equals(color) ? 1 : 0;
            }

            Assert.That(painted, Is.EqualTo(2));
            Assert.Throws<ArgumentException>(() => VoiceFlash.Paint(new Color32[5], 4, 3, Array.Empty<Cell>(), color));
        }

        [Test]
        public void ThePushToTalkKeyIsVByDefault()
        {
            Assert.That(VoiceCaptureSpec.Default.PushToTalkBinding, Is.EqualTo("<Keyboard>/v"));
        }

        [Test]
        public void BlankKeysFallBackToTheDefaults()
        {
            var keys = new VoiceHudKeys(" ", string.Empty, null, " rts.custom.refused. ");

            Assert.That(keys.PushToTalk, Is.EqualTo(VoiceHudKeys.DefaultPushToTalkKey));
            Assert.That(keys.OpenMic, Is.EqualTo(VoiceHudKeys.DefaultOpenMicKey));
            Assert.That(keys.OrderPrefix, Is.EqualTo(VoiceHudKeys.DefaultOrderKeyPrefix));
            Assert.That(keys.RefusedPrefix, Is.EqualTo("rts.custom.refused."));
        }

        [TestCase(VoiceCommandOutcome.NoSpeech, "noSpeech")]
        [TestCase(VoiceCommandOutcome.NoGrammar, "noGrammar")]
        [TestCase(VoiceCommandOutcome.RecognizerUnavailable, "recognizerUnavailable")]
        [TestCase(VoiceCommandOutcome.RecognizerFailed, "recognizerFailed")]
        [TestCase(VoiceCommandOutcome.Refused, "refused")]
        public void EachOutcomeHasAFixedKey(VoiceCommandOutcome outcome, string key)
        {
            Assert.That(VoiceHeard.KeyOf(outcome), Is.EqualTo(key));
        }

        private static VoiceReply Reply(string speakerKey, string textKey)
        {
            return new VoiceReply(VoiceReplyKind.Accepted, 0, speakerKey, textKey);
        }
    }
}
