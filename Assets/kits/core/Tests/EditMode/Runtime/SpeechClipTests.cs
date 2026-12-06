using System;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class SpeechClipTests
    {
        private const string AcceptedKey = "rts.voice.reply.accepted";
        private const string ArrivedKey = "rts.voice.reply.arrived";

        [Test]
        public void AClipForTheSpeakerWinsOverAClipForAnySpeaker()
        {
            var any = AudioClip.Create("any", 1, 1, 8000, false);
            var bravo = AudioClip.Create("bravo", 1, 1, 8000, false);
            try
            {
                var clips = new[]
                {
                    new SpeechClip(AcceptedKey, any),
                    new SpeechClip(AcceptedKey, bravo, "rts.squad.bravo"),
                };

                Assert.That(SpeechClip.Find(clips, "rts.squad.bravo", AcceptedKey), Is.SameAs(bravo));
                Assert.That(SpeechClip.Find(clips, "rts.squad.alpha", AcceptedKey), Is.SameAs(any));
                Assert.That(SpeechClip.Find(clips, string.Empty, AcceptedKey), Is.SameAs(any));
                Assert.That(SpeechClip.Find(clips, "rts.squad.alpha", ArrivedKey), Is.Null);
            }
            finally
            {
                Object.DestroyImmediate(any);
                Object.DestroyImmediate(bravo);
            }
        }

        [Test]
        public void TheFirstClipForAnySpeakerIsUsed()
        {
            var first = AudioClip.Create("first", 1, 1, 8000, false);
            var second = AudioClip.Create("second", 1, 1, 8000, false);
            try
            {
                var clips = new[] { new SpeechClip(AcceptedKey, first), new SpeechClip(AcceptedKey, second) };

                Assert.That(SpeechClip.Find(clips, "rts.squad.alpha", AcceptedKey), Is.SameAs(first));
            }
            finally
            {
                Object.DestroyImmediate(first);
                Object.DestroyImmediate(second);
            }
        }

        [Test]
        public void KeysWrittenWithSpacesStillMatch()
        {
            var clip = AudioClip.Create("bravo", 1, 1, 8000, false);
            try
            {
                var clips = new[] { new SpeechClip(" " + AcceptedKey + " ", clip, " rts.squad.bravo ") };

                Assert.That(SpeechClip.Find(clips, "rts.squad.bravo", AcceptedKey), Is.SameAs(clip));
            }
            finally
            {
                Object.DestroyImmediate(clip);
            }
        }

        [Test]
        public void AnEntryWithoutAClipIsSkipped()
        {
            var clips = new[] { new SpeechClip(AcceptedKey, null), null };

            Assert.That(SpeechClip.Find(clips, "rts.squad.bravo", AcceptedKey), Is.Null);
            Assert.That(SpeechClip.Find(null, "rts.squad.bravo", AcceptedKey), Is.Null);
        }

        [Test]
        public void MissingKeysAreRefused()
        {
            var clips = Array.Empty<SpeechClip>();

            Assert.Throws<ArgumentNullException>(() => SpeechClip.Find(clips, null, AcceptedKey));
            Assert.Throws<ArgumentNullException>(() => SpeechClip.Find(clips, "rts.squad.bravo", null));
        }

        [Test]
        public void MissingKeysReadAsEmpty()
        {
            var clip = new SpeechClip(null, null, null);

            Assert.That(clip.TextKey, Is.Empty);
            Assert.That(clip.SpeakerKey, Is.Empty);
            Assert.That(clip.Clip.IsSet, Is.False);
            Assert.That(new SpeechClip().TextKey, Is.Empty);
        }
    }
}
