using System.Text.Json.Nodes;
using NUnit.Framework;

namespace Voice.Intent.Server.Tests
{
    public sealed class IntentSchemaTests
    {
        private static JsonObject Schema()
        {
            return IntentSchema.Build(TestRequests.Request());
        }

        [Test]
        public void TheIntentIsOneOfTheGrammarsIntentsOrNull()
        {
            var intent = Schema()["properties"]["intent"];

            Assert.That(intent["anyOf"][0]["enum"].ToJsonString(), Is.EqualTo("[\"move\",\"hold\",\"retreat\"]"));
            Assert.That(intent["anyOf"][1]["type"].GetValue<string>(), Is.EqualTo("null"));
        }

        [Test]
        public void EachSlotListsOnlyTheCandidatesOfItsValues()
        {
            var slots = Schema()["properties"]["slots"];

            Assert.That(slots["required"].ToJsonString(), Is.EqualTo("[\"squad\",\"place\",\"from\"]"));
            Assert.That(slots["properties"]["squad"]["anyOf"][0]["enum"].ToJsonString(), Is.EqualTo("[\"alpha\",\"bravo\"]"));
            Assert.That(slots["properties"]["from"]["anyOf"][0]["enum"].ToJsonString(), Is.EqualTo("[\"north-bridge\"]"));
            Assert.That(slots["additionalProperties"].GetValue<bool>(), Is.False);
        }

        [Test]
        public void ASlotWithoutCandidatesCanOnlyBeNull()
        {
            var request = TestRequests.Request();
            request.Candidates.Remove("place");

            var place = IntentSchema.Build(request)["properties"]["slots"]["properties"]["place"];

            Assert.That(place.ToJsonString(), Is.EqualTo("{\"type\":\"null\"}"));
        }

        [Test]
        public void TheAnswerHasOnlyIntentSlotsAndConfidence()
        {
            var schema = Schema();

            Assert.That(schema["required"].ToJsonString(), Is.EqualTo("[\"intent\",\"slots\",\"confidence\"]"));
            Assert.That(schema["additionalProperties"].GetValue<bool>(), Is.False);
            Assert.That(schema["properties"]["confidence"]["type"].GetValue<string>(), Is.EqualTo("number"));
            Assert.That(schema.ToJsonString(), Does.Not.Contain("refusal"));
        }
    }
}
