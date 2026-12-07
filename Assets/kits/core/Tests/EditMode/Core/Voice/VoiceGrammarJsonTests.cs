using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class VoiceGrammarJsonTests
    {
        private static readonly string[] _goForms = { "へ", "へ行け", "に移動", "に向かえ" };
        private static readonly string[] _allValuesIds = { "place", "squad" };
        private static readonly string[] _patternSlotIds = { "squad", "place" };
        private static readonly string[] _placeOnly = { "place" };
        private static readonly string[] _knownIntents = { "move", "stop" };
        private static readonly string[] _knownValues = { "squad", "place" };

        [Test]
        public void TheGrammarReadsTheLanguageIntentsWordsAndThresholds()
        {
            var grammar = VoiceTestGrammar.Grammar();

            Assert.That(grammar.Language, Is.EqualTo(GameLanguage.Japanese));
            Assert.That(grammar.Threshold, Is.EqualTo(0.75f));
            Assert.That(grammar.AmbiguityMargin, Is.EqualTo(0.05f));
            Assert.That(grammar.NearSoundCost, Is.EqualTo(VoiceGrammar.DefaultNearSoundCost));
            Assert.That(grammar.MaxTextLength, Is.EqualTo(32));
            Assert.That(grammar.Intents.Count, Is.EqualTo(2));
            Assert.That(grammar.FindIntent("move").Slots.Count, Is.EqualTo(2));
            Assert.That(grammar.FindIntent("move").Patterns.Count, Is.EqualTo(3));
            Assert.That(grammar.FindWord("go").NormalizedForms, Is.EqualTo(_goForms));
            Assert.That(grammar.ValuesIds(), Is.EqualTo(_allValuesIds));
        }

        [Test]
        public void APatternDropsPunctuationAndSplitsSlotsAndWords()
        {
            var pattern = VoiceTestGrammar.Grammar().FindIntent("move").Patterns[0];

            Assert.That(pattern.Parts.Count, Is.EqualTo(3));
            Assert.That(pattern.Parts[0].Kind, Is.EqualTo(VoicePatternPartKind.Slot));
            Assert.That(pattern.Parts[1].Kind, Is.EqualTo(VoicePatternPartKind.Slot));
            Assert.That(pattern.Parts[2].Kind, Is.EqualTo(VoicePatternPartKind.Word));
            Assert.That(pattern.SlotIds, Is.EqualTo(_patternSlotIds));
        }

        [Test]
        public void ASlotCanDrawFromAnotherValuesSetAndBeOptional()
        {
            const string json = @"{
  ""language"": ""en"",
  ""intents"": [
    {
      ""id"": ""route"",
      ""slots"": [ { ""id"": ""from"", ""values"": ""place"", ""required"": false }, { ""id"": ""to"", ""values"": ""place"" } ],
      ""patterns"": [""from {from} to {to}"", ""go to {to}""]
    }
  ]
}";
            var grammar = VoiceGrammarJson.Parse(json, "route.json");
            var candidates = new VoiceCandidates();
            candidates.Set("place", new[] { new VoiceCandidate("gate", "gate"), new VoiceCandidate("tower", "tower") });

            var match = new VoiceMatcher(grammar).Match("Go to Tower.", candidates);

            Assert.That(grammar.ValuesIds(), Is.EqualTo(_placeOnly));
            Assert.That(grammar.Threshold, Is.EqualTo(VoiceGrammar.DefaultThreshold));
            Assert.That(match.IsAccepted, Is.True);
            Assert.That(match.ValueOf("to"), Is.EqualTo("tower"));
            Assert.That(match.ValueOf("from"), Is.Null);
        }

        [TestCase(@"{""language"": ""ja"", ""intents"": [{""id"": ""move"", ""slots"": [{""id"": ""squad""}], ""patterns"": [""{place}へ""]}]}", "intents[0].patterns")]
        [TestCase(@"{""language"": ""ja"", ""intents"": [{""id"": ""move"", ""patterns"": [""{squad""]}]}", "intents[0].patterns")]
        [TestCase(@"{""language"": ""ja"", ""intents"": [{""id"": ""move"", ""patterns"": [""<go>""]}]}", "intents")]
        [TestCase(@"{""language"": ""ja"", ""intents"": [{""id"": ""move"", ""patterns"": []}]}", "intents[0].patterns")]
        [TestCase(@"{""language"": ""ja"", ""intents"": []}", "intents")]
        [TestCase(@"{""language"": ""ja"", ""threshold"": 1.5, ""intents"": [{""id"": ""stop"", ""patterns"": [""stop""]}]}", "threshold")]
        [TestCase(@"{""language"": ""ja"", ""threshold"": 0, ""intents"": [{""id"": ""stop"", ""patterns"": [""stop""]}]}", "threshold")]
        [TestCase(@"{""language"": ""ja"", ""maxTextLength"": 1000, ""intents"": [{""id"": ""stop"", ""patterns"": [""stop""]}]}", "maxTextLength")]
        [TestCase(@"{""language"": ""日本語"", ""intents"": [{""id"": ""stop"", ""patterns"": [""stop""]}]}", "language")]
        [TestCase(@"{""language"": ""ja"", ""words"": [{""id"": ""go"", ""forms"": [""、""]}], ""intents"": [{""id"": ""stop"", ""patterns"": [""stop""]}]}", "words[0].forms")]
        [TestCase(@"{""language"": ""ja"", ""intents"": [{""id"": ""stop"", ""patterns"": [""stop""], ""example"": ""x""}]}", "intents[0].example")]
        public void AnInvalidGrammarIsRefusedWithTheItem(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => VoiceGrammarJson.Parse(json, "voice-grammar.json"));

            Assert.That(e.Item, Is.EqualTo(item));
        }

        [Test]
        public void KnownListsAcceptAGrammarThatUsesOnlyKnownIntentsAndValues()
        {
            const string json = @"{""language"": ""ja"", ""intents"": [{""id"": "" stop "", ""slots"": [{""id"": ""who"", ""values"": ""squad""}], ""patterns"": [""{who}止まれ""]}]}";

            var grammar = ReadKnowing(json);

            Assert.That(grammar.FindIntent("stop").FindSlot("who").ValuesId, Is.EqualTo("squad"));
        }

        [TestCase(
            @"{""language"": ""ja"", ""intents"": [{""id"": ""dance"", ""patterns"": [""踊れ""]}]}",
            "intents[0].id",
            "the intent 'dance' is not a known voice command (known: move, stop)")]
        [TestCase(
            @"{""language"": ""ja"", ""intents"": [{""id"": ""stop"", ""slots"": [{""id"": ""mood""}], ""patterns"": [""{mood}止まれ""]}]}",
            "intents[0].slots[0].id",
            "the slot takes 'mood', which the game does not fill (known: squad, place)")]
        [TestCase(
            @"{""language"": ""ja"", ""intents"": [{""id"": ""stop"", ""slots"": [{""id"": ""who"", ""values"": ""mood""}], ""patterns"": [""{who}止まれ""]}]}",
            "intents[0].slots[0].values",
            "the slot takes 'mood', which the game does not fill (known: squad, place)")]
        public void KnownListsRefuseAnUnknownIntentOrValuesAtTheItemAndListTheKnownOnes(string json, string item, string reason)
        {
            var e = Assert.Throws<TuningJsonException>(() => ReadKnowing(json));

            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.Message, Does.Contain(reason));
        }

        [Test]
        public void WithoutKnownListsAnyIntentAndValuesAreRead()
        {
            const string json = @"{""language"": ""ja"", ""intents"": [{""id"": ""dance"", ""slots"": [{""id"": ""mood""}], ""patterns"": [""{mood}踊れ""]}]}";

            var grammar = VoiceGrammarJson.Parse(json, "voice-grammar.json");

            Assert.That(grammar.FindIntent("dance").FindSlot("mood").ValuesId, Is.EqualTo("mood"));
        }

        [Test]
        public void TheResourcePathIsPerLanguage()
        {
            Assert.That(VoiceGrammarJson.ResourcePath(GameLanguage.English), Is.EqualTo("Voice/en/grammar"));
        }

        private static VoiceGrammar ReadKnowing(string json)
        {
            return SpecJsonReader.Read(
                json, "voice-grammar.json", "voice grammar JSON", VoiceGrammarJson.ItemNames, fields => VoiceGrammarJson.Read(fields, _knownIntents, _knownValues));
        }
    }
}
