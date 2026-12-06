using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class VoiceLlmJsonTests
    {
        private static readonly string[] _placeAndSquad = { "place", "squad" };

        private static VoiceMatch Read(string response, string text = "アルファを橋の北側へ回して")
        {
            return VoiceLlmJson.ReadResponse(response, text, VoiceTestGrammar.Grammar(), VoiceTestGrammar.Candidates());
        }

        private static JsonNode Member(JsonNode node, string name)
        {
            foreach (var member in node.Members)
            {
                if (string.Equals(member.Key, name, StringComparison.Ordinal))
                {
                    return member.Value;
                }
            }

            return null;
        }

        [Test]
        public void TheRequestHasTheTextTheIntentsAndTheCandidates()
        {
            var candidates = VoiceTestGrammar.Candidates();
            candidates.Set("unused", new[] { new VoiceCandidate("secret", "ひみつ") });

            var json = VoiceLlmJson.WriteRequest("アルファを橋の北側へ回して", VoiceTestGrammar.Grammar(), candidates);
            var root = new JsonParser(json).ParseDocument();

            Assert.That(Member(root, "version").Text, Is.EqualTo("1"));
            Assert.That(Member(root, "language").Text, Is.EqualTo("ja"));
            Assert.That(Member(root, "text").Text, Is.EqualTo("アルファを橋の北側へ回して"));

            var intents = Member(root, "intents").Elements;
            Assert.That(intents.Count, Is.EqualTo(2));
            Assert.That(Member(intents[0], "id").Text, Is.EqualTo("move"));
            var slots = Member(intents[0], "slots").Elements;
            Assert.That(Member(slots[1], "id").Text, Is.EqualTo("place"));
            Assert.That(Member(slots[1], "values").Text, Is.EqualTo("place"));
            Assert.That(Member(slots[1], "required").Kind, Is.EqualTo(JsonNodeKind.True));
            Assert.That(Member(intents[0], "patterns").Elements[0].Text, Is.EqualTo("{squad}、{place}<go>"));

            Assert.That(Member(Member(root, "words").Elements[0], "id").Text, Is.EqualTo("go"));

            var values = Member(root, "values").Elements;
            Assert.That(values.Count, Is.EqualTo(2));
            Assert.That(Member(values[0], "id").Text, Is.EqualTo("place"));
            Assert.That(Member(values[1], "id").Text, Is.EqualTo("squad"));
            var place = Member(values[0], "candidates").Elements[0];
            Assert.That(Member(place, "id").Text, Is.EqualTo("north-bridge"));
            Assert.That(Member(place, "reading").Text, Is.EqualTo("きたのはし"));
            Assert.That(Member(place, "aliases").Elements[0].Text, Is.EqualTo("北の橋"));
            Assert.That(json, Does.Not.Contain("secret"));
        }

        [Test]
        public void AValidResponseBecomesAnIntentWithSlots()
        {
            var match = Read(@"{""intent"": ""move"", ""slots"": {""squad"": ""alpha"", ""place"": ""north-bridge""}, ""confidence"": 0.8}");

            Assert.That(match.IsAccepted, Is.True);
            Assert.That(match.Source, Is.EqualTo(VoiceMatchSource.Llm));
            Assert.That(match.IntentId, Is.EqualTo("move"));
            Assert.That(match.ValueOf("squad"), Is.EqualTo("alpha"));
            Assert.That(match.ValueOf("place"), Is.EqualTo("north-bridge"));
            Assert.That(match.Confidence, Is.EqualTo(0.8f));
            Assert.That(match.Text, Is.EqualTo("あるふぁを橋の北側へ回して"));
        }

        [Test]
        public void AResponseWithoutConfidenceIsFullyConfident()
        {
            var match = Read(@"{""intent"": ""stop"", ""slots"": {""squad"": ""bravo""}}");

            Assert.That(match.IsAccepted, Is.True);
            Assert.That(match.Confidence, Is.EqualTo(1f));
        }

        [Test]
        public void AnUnknownIntentInTheResponseIsRefused()
        {
            var match = Read(@"{""intent"": ""attack"", ""slots"": {""squad"": ""alpha""}}");

            Assert.That(match.IsAccepted, Is.False);
            Assert.That(match.Refusal, Is.EqualTo(VoiceRefusal.UnknownIntent));
            Assert.That(match.Source, Is.EqualTo(VoiceMatchSource.Llm));
            Assert.That(match.IntentId, Is.Null);
        }

        [Test]
        public void AValueThatIsNotACandidateIsRefused()
        {
            var match = Read(@"{""intent"": ""move"", ""slots"": {""squad"": ""alpha"", ""place"": ""west-tower""}}");

            Assert.That(match.Refusal, Is.EqualTo(VoiceRefusal.UnknownValue));
            Assert.That(match.IntentId, Is.EqualTo("move"));
            Assert.That(match.SlotId, Is.EqualTo("place"));
            Assert.That(match.ValueOf("squad"), Is.EqualTo("alpha"));
        }

        [Test]
        public void AValueFromAnotherSlotsCandidatesIsRefused()
        {
            var match = Read(@"{""intent"": ""move"", ""slots"": {""squad"": ""north-bridge"", ""place"": ""north-bridge""}}");

            Assert.That(match.Refusal, Is.EqualTo(VoiceRefusal.UnknownValue));
            Assert.That(match.SlotId, Is.EqualTo("squad"));
        }

        [Test]
        public void ASlotTheIntentDoesNotHaveIsRefused()
        {
            var match = Read(@"{""intent"": ""stop"", ""slots"": {""squad"": ""alpha"", ""place"": ""north-bridge""}}");

            Assert.That(match.Refusal, Is.EqualTo(VoiceRefusal.UnknownSlot));
            Assert.That(match.SlotId, Is.EqualTo("place"));
        }

        [Test]
        public void AMissingRequiredSlotIsRefused()
        {
            var match = Read(@"{""intent"": ""move"", ""slots"": {""squad"": ""alpha"", ""place"": null}}");

            Assert.That(match.Refusal, Is.EqualTo(VoiceRefusal.MissingSlot));
            Assert.That(match.SlotId, Is.EqualTo("place"));
        }

        [TestCase(@"{""intent"": null}")]
        [TestCase(@"{""intent"": """"}")]
        [TestCase(@"{}")]
        public void AResponseWithoutAnIntentIsAnUnknownPhrase(string response)
        {
            Assert.That(Read(response).Refusal, Is.EqualTo(VoiceRefusal.UnknownPhrase));
        }

        [TestCase("move")]
        [TestCase("[]")]
        [TestCase(@"{""intent"": ""move"", ""slots"": {""squad"": ""alpha"", ""place"": ""north-bridge""}, ""reason"": ""x""}")]
        [TestCase(@"{""intent"": 3}")]
        [TestCase(@"{""intent"": ""stop"", ""slots"": [""alpha""]}")]
        [TestCase(@"{""intent"": ""stop"", ""slots"": {""squad"": 1}}")]
        [TestCase(@"{""intent"": ""stop"", ""slots"": {""squad"": ""alpha""}, ""confidence"": 1.5}")]
        [TestCase(@"{""intent"": ""stop"", ""slots"": {""squad"": ""alpha""}, ""confidence"": ""high""}")]
        public void AMalformedResponseIsRefusedWithoutThrowing(string response)
        {
            Assert.That(Read(response).Refusal, Is.EqualTo(VoiceRefusal.InvalidResponse));
        }

        [Test]
        public void TheRelayReadsTheRequestBackIntoTheGrammarAndCandidates()
        {
            var candidates = VoiceTestGrammar.Candidates();
            candidates.Set("unused", new[] { new VoiceCandidate("secret", "ひみつ") });
            var json = VoiceLlmJson.WriteRequest("さっきの部隊を橋の向こうへ回して", VoiceTestGrammar.Grammar(), candidates);

            var request = VoiceLlmJson.ReadRequest(json, "request");

            Assert.That(request.Text, Is.EqualTo("さっきの部隊を橋の向こうへ回して"));
            Assert.That(request.Grammar.Language.Code, Is.EqualTo("ja"));
            Assert.That(request.Grammar.Intents.Count, Is.EqualTo(2));
            Assert.That(request.Grammar.FindIntent("move").FindSlot("place").ValuesId, Is.EqualTo("place"));
            Assert.That(request.Grammar.FindIntent("move").Patterns[0].Source, Is.EqualTo("{squad}、{place}<go>"));
            Assert.That(request.Grammar.FindWord("go").Forms[0], Is.EqualTo("へ"));
            Assert.That(request.Candidates.ValuesIds, Is.EqualTo(_placeAndSquad));
            Assert.That(request.Candidates.Find("place", "north-bridge").Reading, Is.EqualTo("きたのはし"));
            Assert.That(request.Candidates.Find("place", "north-bridge").Aliases[0], Is.EqualTo("北の橋"));
            Assert.That(request.Candidates.Find("squad", "bravo"), Is.Not.Null);
        }

        [TestCase(@"{""version"": 2, ""language"": ""ja"", ""text"": ""あ"", ""intents"": [{""id"": ""stop"", ""patterns"": [""止まれ""]}]}", "version")]
        [TestCase(@"{""version"": 1, ""language"": ""ja"", ""text"": ""、"", ""intents"": [{""id"": ""stop"", ""patterns"": [""止まれ""]}]}", "text")]
        [TestCase(@"{""version"": 1, ""language"": ""ja"", ""text"": ""あ""}", "intents")]
        [TestCase(@"{""version"": 1, ""language"": ""ja"", ""text"": ""あ"", ""intents"": [{""id"": ""stop"", ""patterns"": [""<halt>""]}]}", "intents")]
        [TestCase(@"{""version"": 1, ""language"": ""ja"", ""text"": ""あ"", ""intents"": [{""id"": ""stop"", ""patterns"": [""止まれ""]}], ""values"": [{""id"": ""squad"", ""candidates"": []}, {""id"": ""squad"", ""candidates"": []}]}", "values[1]")]
        [TestCase(@"{""version"": 1, ""language"": ""ja"", ""text"": ""あ"", ""intents"": [{""id"": ""stop"", ""patterns"": [""止まれ""]}], ""values"": [{""id"": ""squad"", ""candidates"": [{""id"": ""alpha"", ""reading"": ""あ""}, {""id"": ""alpha"", ""reading"": ""い""}]}]}", "values[0]")]
        [TestCase(@"{""version"": 1, ""language"": ""ja"", ""text"": ""あ"", ""intents"": [], ""model"": ""x""}", "model")]
        public void AMalformedRequestIsRejectedWithTheItem(string json, string item)
        {
            var error = Assert.Throws<TuningJsonException>(() => VoiceLlmJson.ReadRequest(json, "request"));

            Assert.That(error.Item, Does.StartWith(item));
        }

        [Test]
        public void ARequestLongerThanTheGrammarLimitIsRejected()
        {
            var json = VoiceLlmJson.WriteRequest(new string('あ', VoiceGrammar.MaxTextLengthLimit + 1), VoiceTestGrammar.Grammar(), VoiceTestGrammar.Candidates());

            var error = Assert.Throws<TuningJsonException>(() => VoiceLlmJson.ReadRequest(json, "request"));

            Assert.That(error.Item, Is.EqualTo("text"));
        }

        [Test]
        public void AnAcceptedMatchIsWrittenSoTheGameReadsTheSameCommand()
        {
            var accepted = Read(@"{""intent"": ""move"", ""slots"": {""squad"": ""alpha"", ""place"": ""north-bridge""}, ""confidence"": 0.8}");

            var match = Read(VoiceLlmJson.WriteResponse(accepted));

            Assert.That(match.IsAccepted, Is.True);
            Assert.That(match.IntentId, Is.EqualTo("move"));
            Assert.That(match.ValueOf("squad"), Is.EqualTo("alpha"));
            Assert.That(match.ValueOf("place"), Is.EqualTo("north-bridge"));
            Assert.That(match.Confidence, Is.EqualTo(0.8f));
        }

        [Test]
        public void ARefusalTheRelayFoundReachesTheGameWithItsReason()
        {
            var refused = Read(@"{""intent"": ""move"", ""slots"": {""squad"": ""alpha"", ""place"": ""west-tower""}}");

            var json = VoiceLlmJson.WriteResponse(refused);
            var match = Read(json);

            Assert.That(json, Does.Contain("\"refusal\": \"UnknownValue\""));
            Assert.That(match.Source, Is.EqualTo(VoiceMatchSource.Llm));
            Assert.That(match.Refusal, Is.EqualTo(VoiceRefusal.UnknownValue));
            Assert.That(match.IntentId, Is.EqualTo("move"));
            Assert.That(match.SlotId, Is.EqualTo("place"));
        }

        [Test]
        public void ARefusalWithoutAnIntentIsReadAsIs()
        {
            var match = Read(@"{""refusal"": ""LlmTimeout""}");

            Assert.That(match.Refusal, Is.EqualTo(VoiceRefusal.LlmTimeout));
            Assert.That(match.IntentId, Is.Null);
            Assert.That(match.SlotId, Is.Null);
        }

        [TestCase(@"{""refusal"": ""None""}")]
        [TestCase(@"{""refusal"": ""Nope""}")]
        [TestCase(@"{""refusal"": ""1""}")]
        [TestCase(@"{""refusal"": 1}")]
        [TestCase(@"{""refusal"": ""UnknownValue"", ""slots"": {}}")]
        [TestCase(@"{""refusal"": ""UnknownValue"", ""confidence"": 0.5}")]
        [TestCase(@"{""refusal"": ""UnknownIntent"", ""intent"": ""attack""}")]
        [TestCase(@"{""refusal"": ""MissingSlot"", ""intent"": ""move"", ""slot"": """"}")]
        [TestCase(@"{""intent"": ""move"", ""slot"": ""place""}")]
        public void AMalformedRefusalIsAnInvalidResponse(string response)
        {
            Assert.That(Read(response).Refusal, Is.EqualTo(VoiceRefusal.InvalidResponse));
        }
    }
}
