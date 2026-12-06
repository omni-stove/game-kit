using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Runtime.Tests
{
    public sealed class VoiceCommandOutcomesTests
    {
        [TestCase(VoiceCommandOutcome.Accepted, "accepted")]
        [TestCase(VoiceCommandOutcome.Refused, "refused")]
        [TestCase(VoiceCommandOutcome.NoSpeech, "noSpeech")]
        [TestCase(VoiceCommandOutcome.NoGrammar, "noGrammar")]
        [TestCase(VoiceCommandOutcome.RecognizerUnavailable, "recognizerUnavailable")]
        [TestCase(VoiceCommandOutcome.RecognizerFailed, "recognizerFailed")]
        [TestCase(VoiceCommandOutcome.Cancelled, "cancelled")]
        public void EachOutcomeHasAFixedKey(VoiceCommandOutcome outcome, string key)
        {
            Assert.That(VoiceCommandOutcomes.KeyOf(outcome), Is.EqualTo(key));
        }

        [Test]
        public void EveryOutcomeHasADifferentKey()
        {
            var keys = new HashSet<string>();
            foreach (VoiceCommandOutcome outcome in Enum.GetValues(typeof(VoiceCommandOutcome)))
            {
                Assert.That(keys.Add(VoiceCommandOutcomes.KeyOf(outcome)), Is.True, outcome.ToString());
            }
        }

        [Test]
        public void AnUndefinedOutcomeIsRefused()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => VoiceCommandOutcomes.KeyOf((VoiceCommandOutcome)99));
        }
    }
}
