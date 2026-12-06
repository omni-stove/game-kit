using System;
using NUnit.Framework;

namespace GameKit.Runtime.Tests
{
    public sealed partial class GameKitRuntimeBoundaryTests
    {
        internal static readonly Type[] SubtitlesTypes =
        {
            typeof(SpeechFeed),
            typeof(SpeechClip),
            typeof(SubtitleSpeech),
            typeof(SubtitleFeed),
            typeof(SoundCueSource),
        };

        [Test]
        public void SpokenSubtitlesHandTheSpeakerAndTheTextAsTheShooterKitDid()
        {
            var speech = new SubtitleSpeech("Alpha", "前進");

            Assert.That(speech.Speaker, Is.EqualTo("Alpha"));
            Assert.That(speech.Text, Is.EqualTo("前進"));
            Assert.That(typeof(SpeechFeed).GetEvent(nameof(SpeechFeed.Spoken)).EventHandlerType, Is.EqualTo(typeof(Action<SubtitleSpeech>)));
        }
    }
}
