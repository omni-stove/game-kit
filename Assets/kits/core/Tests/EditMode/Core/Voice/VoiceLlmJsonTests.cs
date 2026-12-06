using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class VoiceLlmJsonTests
    {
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
    }
}
