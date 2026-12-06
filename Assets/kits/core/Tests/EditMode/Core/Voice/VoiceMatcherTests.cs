using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class VoiceMatcherTests
    {
        private static readonly string[] _alphaChoices = { "alpha-1", "alpha-2" };
        private static readonly string[] _bridgeChoices = { "north-bridge-2", "old-bridge" };
        private static readonly string[] _northBridgeAlias = { "北の橋" };
        private static readonly string[] _charlieAlias = { "C班" };

        private static VoiceMatch Match(string text, VoiceCandidates candidates = null)
        {
            return new VoiceMatcher(VoiceTestGrammar.Grammar()).Match(text, candidates ?? VoiceTestGrammar.Candidates());
        }

        [Test]
        public void ASquadAndAPlaceBecomeAMoveWithTwoSlots()
        {
            var match = Match("アルファ、北の橋へ");

            Assert.That(match.IsAccepted, Is.True);
            Assert.That(match.Source, Is.EqualTo(VoiceMatchSource.Grammar));
            Assert.That(match.IntentId, Is.EqualTo("move"));
            Assert.That(match.Slots.Count, Is.EqualTo(2));
            Assert.That(match.ValueOf("squad"), Is.EqualTo("alpha"));
            Assert.That(match.ValueOf("place"), Is.EqualTo("north-bridge"));
            Assert.That(match.Confidence, Is.EqualTo(1f));
        }

        [TestCase("アルファ、北の橋へ")]
        [TestCase("ｱﾙﾌｧ 北の橋に移動")]
        [TestCase("あるふぁ　きたのはしへ行け")]
        public void ASquadNameMatchesInKatakanaHalfWidthOrHiragana(string text)
        {
            var match = Match(text);

            Assert.That(match.IsAccepted, Is.True);
            Assert.That(match.ValueOf("squad"), Is.EqualTo("alpha"));
            Assert.That(match.ValueOf("place"), Is.EqualTo("north-bridge"));
        }

        [Test]
        public void TheSlotsCanComeInAnotherOrder()
        {
            var match = Match("北の橋へ、ブラボー");

            Assert.That(match.IntentId, Is.EqualTo("move"));
            Assert.That(match.ValueOf("squad"), Is.EqualTo("bravo"));
            Assert.That(match.ValueOf("place"), Is.EqualTo("north-bridge"));
        }

        [Test]
        public void AParaphraseNamesTheSameIntent()
        {
            var match = Match("ブラボー、停止");

            Assert.That(match.IntentId, Is.EqualTo("stop"));
            Assert.That(match.ValueOf("squad"), Is.EqualTo("bravo"));
            Assert.That(match.Slots.Count, Is.EqualTo(1));
        }

        [Test]
        public void ANearReadingMatchesWithLowerConfidence()
        {
            var match = Match("アルファー、北の橋へ");

            Assert.That(match.IsAccepted, Is.True);
            Assert.That(match.ValueOf("squad"), Is.EqualTo("alpha"));
            Assert.That(match.Confidence, Is.EqualTo(0.9f).Within(0.0001f));
            Assert.That(match.Slots[0].Score, Is.EqualTo(0.9f).Within(0.0001f));
        }

        [Test]
        public void TwoEquallyNearCandidatesAreRefusedWithTheReason()
        {
            var candidates = VoiceTestGrammar.Candidates();
            candidates.Set("squad", new[]
            {
                new VoiceCandidate("alpha-1", "アルファ1"),
                new VoiceCandidate("alpha-2", "アルファ2"),
            });

            var match = Match("アルファ、北の橋へ", candidates);

            Assert.That(match.IsAccepted, Is.False);
            Assert.That(match.Refusal, Is.EqualTo(VoiceRefusal.Ambiguous));
            Assert.That(match.IntentId, Is.EqualTo("move"));
            Assert.That(match.SlotId, Is.EqualTo("squad"));
            Assert.That(match.Choices, Is.EquivalentTo(_alphaChoices));
            Assert.That(match.ValueOf("place"), Is.EqualTo("north-bridge"));
            Assert.That(match.Confidence, Is.Zero);
        }

        [Test]
        public void AKanjiNumeralPicksOneOfTheNumberedCandidates()
        {
            var candidates = VoiceTestGrammar.Candidates();
            candidates.Set("squad", new[]
            {
                new VoiceCandidate("alpha-1", "アルファ1"),
                new VoiceCandidate("alpha-2", "アルファ2"),
            });

            var match = Match("アルファ二、北の橋へ", candidates);

            Assert.That(match.IsAccepted, Is.True);
            Assert.That(match.ValueOf("squad"), Is.EqualTo("alpha-2"));
        }

        [Test]
        public void TwoCandidatesWithTheSameReadingAreAmbiguous()
        {
            var candidates = VoiceTestGrammar.Candidates();
            candidates.Set("place", new[]
            {
                new VoiceCandidate("north-bridge", "きたのはし"),
                new VoiceCandidate("north-bridge-2", "北の橋"),
                new VoiceCandidate("old-bridge", "ふるいはし", _northBridgeAlias),
            });

            var match = Match("アルファ、北の橋へ", candidates);

            Assert.That(match.Refusal, Is.EqualTo(VoiceRefusal.Ambiguous));
            Assert.That(match.SlotId, Is.EqualTo("place"));
            Assert.That(match.Choices, Is.EquivalentTo(_bridgeChoices));
        }

        [Test]
        public void APatternWithoutAPlaceIsRefusedAsMissingSlot()
        {
            var match = Match("アルファ、移動");

            Assert.That(match.Refusal, Is.EqualTo(VoiceRefusal.MissingSlot));
            Assert.That(match.IntentId, Is.EqualTo("move"));
            Assert.That(match.SlotId, Is.EqualTo("place"));
            Assert.That(match.ValueOf("squad"), Is.EqualTo("alpha"));
        }

        [Test]
        public void APlaceThatIsNotACandidateIsRefusedAsUnknownValue()
        {
            var match = Match("アルファ、南の橋へ");

            Assert.That(match.Refusal, Is.EqualTo(VoiceRefusal.UnknownValue));
            Assert.That(match.IntentId, Is.EqualTo("move"));
            Assert.That(match.SlotId, Is.EqualTo("place"));
        }

        [TestCase("こんにちは")]
        [TestCase("、。")]
        public void TextOutsideTheGrammarIsRefusedAsUnknownPhrase(string text)
        {
            var match = Match(text);

            Assert.That(match.Refusal, Is.EqualTo(VoiceRefusal.UnknownPhrase));
            Assert.That(match.IntentId, Is.Null);
        }

        [Test]
        public void TextLongerThanTheLimitIsRefused()
        {
            var match = Match("アルファ、" + new string('あ', 40) + "へ");

            Assert.That(match.Refusal, Is.EqualTo(VoiceRefusal.TooLong));
        }

        [Test]
        public void CandidatesRegisteredAgainReplaceTheOldOnes()
        {
            var candidates = VoiceTestGrammar.Candidates();
            var matcher = new VoiceMatcher(VoiceTestGrammar.Grammar());
            string changed = null;
            candidates.Changed += id => changed = id;

            candidates.Set("squad", new[] { new VoiceCandidate("charlie", "チャーリー", _charlieAlias) });

            Assert.That(changed, Is.EqualTo("squad"));
            Assert.That(matcher.Match("アルファ、北の橋へ", candidates).Refusal, Is.EqualTo(VoiceRefusal.UnknownValue));
            Assert.That(matcher.Match("チャーリー、北の橋へ", candidates).ValueOf("squad"), Is.EqualTo("charlie"));
            Assert.That(matcher.Match("Ｃ班、北の橋へ", candidates).ValueOf("squad"), Is.EqualTo("charlie"));
        }

        [Test]
        public void ACandidateSetRefusesTheSameIdTwice()
        {
            var candidates = new VoiceCandidates();

            Assert.Throws<ArgumentException>(
                () => candidates.Set("squad", new[] { new VoiceCandidate("alpha", "あるふぁ"), new VoiceCandidate("alpha", "アルファ") }));
        }

        [Test]
        public void ACandidateNeedsAReadingWithALetter()
        {
            Assert.Throws<ArgumentException>(() => _ = new VoiceCandidate("alpha", "、"));
        }
    }
}
