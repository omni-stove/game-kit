using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;

namespace GameKit.DataCheck.Tests
{
    public sealed class KitReadersTests
    {
        private const string _tag = "[Kit]";

        private static readonly string[] _hitClips = { "hit.a", "hit.b" };

        private static readonly string[] _unknownCoin =
        {
            "[Kit] the feedback JSON 'Resources/Tuning/feedback.json' (feedbacks[2].sound) plays the sound 'coin', which is not in the sounds of 'Resources/Tuning/sounds.json'",
        };

        private static readonly ContentSource _feedback = new ContentSource(
            "{\"feedbacks\": [{\"key\": \"hit\", \"sound\": \"hit\"}, {\"key\": \"step\"}, {\"key\": \"coin\", \"sound\": \"coin\"}]}",
            "Resources/Tuning/feedback.json");

        [Test]
        public void SoundsReadsTheKeysOfTheSoundJson()
        {
            var problems = new List<string>();

            var sounds = KitReaders.Sounds(Sounds("{\"maxVoices\": 8, \"sounds\": [{\"key\": \"hit\", \"clips\": [\"hit.a\", \"hit.b\"]}]}"), _tag, problems);

            Assert.That(problems, Is.Empty);
            Assert.That(sounds.MaxVoices, Is.EqualTo(8));
            Assert.That(sounds.Find("hit").Clips, Is.EqualTo(_hitClips));
        }

        [Test]
        public void AMissingSoundJsonIsNoErrorAndChecksNoKey()
        {
            var problems = new List<string>();

            var sounds = KitReaders.Sounds(new ContentSource(null, "sounds.json"), _tag, problems);
            KitReaders.FeedbackSounds(KitReaders.Feedback(_feedback, _tag, problems), _feedback, sounds, new ContentSource(null, "sounds.json"), _tag, problems);

            Assert.That(sounds, Is.Null);
            Assert.That(problems, Is.Empty);
        }

        [Test]
        public void ABrokenSoundJsonNamesTheItemAndChecksNoKey()
        {
            var problems = new List<string>();
            var source = Sounds("{\"sounds\": [{\"key\": \"hit\", \"volume\": 2}]}");

            var sounds = KitReaders.Sounds(source, _tag, problems);
            KitReaders.FeedbackSounds(KitReaders.Feedback(_feedback, _tag, problems), _feedback, sounds, source, _tag, problems);

            Assert.That(sounds, Is.Null);
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.Contain("sounds[0].volume"));
        }

        [Test]
        public void AFeedbackSoundMissingFromTheSoundJsonIsAnError()
        {
            var problems = new List<string>();
            var source = Sounds("{\"sounds\": [{\"key\": \"hit\"}]}");

            var sounds = KitReaders.Sounds(source, _tag, problems);
            KitReaders.FeedbackSounds(KitReaders.Feedback(_feedback, _tag, problems), _feedback, sounds, source, _tag, problems);

            Assert.That(problems, Is.EqualTo(_unknownCoin));
        }

        [Test]
        public void EveryFeedbackSoundInTheSoundJsonIsNoError()
        {
            var problems = new List<string>();
            var source = Sounds("{\"sounds\": [{\"key\": \"hit\"}, {\"key\": \"coin\", \"clips\": []}]}");

            var sounds = KitReaders.Sounds(source, _tag, problems);
            KitReaders.FeedbackSounds(KitReaders.Feedback(_feedback, _tag, problems), _feedback, sounds, source, _tag, problems);

            Assert.That(problems, Is.Empty);
        }

        private static ContentSource Sounds(string text)
        {
            return new ContentSource(text, "Resources/Tuning/sounds.json");
        }
    }
}
