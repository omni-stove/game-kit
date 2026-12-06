using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GameKit.Runtime.Tests
{
    public sealed class SpeechFeedTests
    {
        [TearDown]
        public void TearDown()
        {
            SpeechFeed.ClearSubscribers();
        }

        [Test]
        public void SayHandsTheSpeakerAndTheTextToEverySubscriber()
        {
            var first = new List<SubtitleSpeech>();
            var second = new List<SubtitleSpeech>();
            SpeechFeed.Spoken += first.Add;
            SpeechFeed.Spoken += second.Add;

            SpeechFeed.Say("Alpha", "前進");

            Assert.That(first, Has.Count.EqualTo(1));
            Assert.That(first[0].Speaker, Is.EqualTo("Alpha"));
            Assert.That(first[0].Text, Is.EqualTo("前進"));
            Assert.That(second, Has.Count.EqualTo(1));
        }

        [Test]
        public void SayWithoutSubscribersDoesNothing()
        {
            Assert.DoesNotThrow(() => SpeechFeed.Say("Alpha", "前進"));
        }

        [Test]
        public void SayRejectsAMissingSpeakerOrText()
        {
            Assert.Throws<ArgumentNullException>(() => SpeechFeed.Say(null, "前進"));
            Assert.Throws<ArgumentNullException>(() => SpeechFeed.Say("Alpha", null));
        }

        [Test]
        public void AnEmptyTextIsStillSaid()
        {
            var received = new List<SubtitleSpeech>();
            SpeechFeed.Spoken += received.Add;

            SpeechFeed.Say(string.Empty, string.Empty);

            Assert.That(received, Has.Count.EqualTo(1));
        }

        [Test]
        public void AThrowingSubscriberIsLoggedAndTheOthersStillHearIt()
        {
            var before = new List<SubtitleSpeech>();
            var after = new List<SubtitleSpeech>();
            Action<SubtitleSpeech> thrower = _ => throw new InvalidOperationException("boom");
            SpeechFeed.Spoken += before.Add;
            SpeechFeed.Spoken += thrower;
            SpeechFeed.Spoken += after.Add;
            LogAssert.Expect(LogType.Exception, new Regex("boom"));

            SpeechFeed.Say("Alpha", "前進");

            Assert.That(before, Has.Count.EqualTo(1));
            Assert.That(after, Has.Count.EqualTo(1));
        }

        [Test]
        public void AnUnsubscribedHandlerHearsNothing()
        {
            var received = new List<SubtitleSpeech>();
            Action<SubtitleSpeech> handler = received.Add;
            SpeechFeed.Spoken += handler;
            SpeechFeed.Spoken -= handler;

            SpeechFeed.Say("Alpha", "前進");

            Assert.That(received, Is.Empty);
        }

        [Test]
        public void ClearSubscribersDropsEveryHandler()
        {
            var received = new List<SubtitleSpeech>();
            SpeechFeed.Spoken += received.Add;

            SpeechFeed.ClearSubscribers();
            SpeechFeed.Say("Alpha", "前進");

            Assert.That(received, Is.Empty);
        }

        [Test]
        public void SayKeysSaysTheTextInThePlayersLanguageWithTheNamesFilledIn()
        {
            var received = new List<SubtitleSpeech>();
            SpeechFeed.Spoken += received.Add;
            var text = new StringTable(new Dictionary<string, string>
            {
                { "rts.building.headquarters", "本部" },
                { "rts.unit.soldier", "兵士" },
                { "rts.voice.reply.refused.cannotProduce", "{1}では{0}を作れません" },
            });

            SpeechFeed.SayKeys(text, "rts.building.headquarters", "rts.voice.reply.refused.cannotProduce", new[] { "rts.unit.soldier", "rts.building.headquarters" });

            Assert.That(received, Has.Count.EqualTo(1));
            Assert.That(received[0].Speaker, Is.EqualTo("本部"));
            Assert.That(received[0].Text, Is.EqualTo("本部では兵士を作れません"));
        }

        [Test]
        public void SayKeysSaysAKeyWithoutTextAsTheKey()
        {
            var received = new List<SubtitleSpeech>();
            SpeechFeed.Spoken += received.Add;
            var text = new StringTable(new Dictionary<string, string>
            {
                { "rts.voice.reply.moving", "{0}へ向かう" },
            });

            SpeechFeed.SayKeys(text, "rts.squad.bravo", "rts.voice.reply.accepted", null);
            SpeechFeed.SayKeys(text, "rts.squad.bravo", "rts.voice.reply.moving", new[] { "rts.landmark.north_bridge" });

            Assert.That(received[0].Speaker, Is.EqualTo("rts.squad.bravo"));
            Assert.That(received[0].Text, Is.EqualTo("rts.voice.reply.accepted"));
            Assert.That(received[1].Text, Is.EqualTo("rts.landmark.north_bridgeへ向かう"));
        }

        [Test]
        public void SayKeysWithoutASpeakerKeyNamesNoSpeaker()
        {
            var received = new List<SubtitleSpeech>();
            SpeechFeed.Spoken += received.Add;
            var text = new StringTable(new Dictionary<string, string>
            {
                { "rts.voice.reply.accepted", "了解" },
            });

            SpeechFeed.SayKeys(text, string.Empty, "rts.voice.reply.accepted", Array.Empty<string>());

            Assert.That(received[0].Speaker, Is.Empty);
            Assert.That(received[0].Text, Is.EqualTo("了解"));
        }

        [Test]
        public void SayKeysRejectsMissingArguments()
        {
            var text = new StringTable(new Dictionary<string, string>());

            Assert.Throws<ArgumentNullException>(() => SpeechFeed.SayKeys(null, "a", "b", null));
            Assert.Throws<ArgumentNullException>(() => SpeechFeed.SayKeys(text, null, "b", null));
            Assert.Throws<ArgumentNullException>(() => SpeechFeed.SayKeys(text, "a", null, null));
        }

        [Test]
        public void SubscribersAreDroppedWhenPlayStarts()
        {
            var reset = typeof(SpeechFeed).GetMethod("ResetOnPlay", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            Assert.That(reset, Is.Not.Null);
            var attribute = (RuntimeInitializeOnLoadMethodAttribute)Attribute.GetCustomAttribute(reset, typeof(RuntimeInitializeOnLoadMethodAttribute));
            Assert.That(attribute, Is.Not.Null);
            Assert.That(attribute.loadType, Is.EqualTo(RuntimeInitializeLoadType.SubsystemRegistration));

            var received = new List<SubtitleSpeech>();
            SpeechFeed.Spoken += received.Add;
            reset.Invoke(null, null);
            SpeechFeed.Say("Alpha", "前進");

            Assert.That(received, Is.Empty);
        }
    }
}
