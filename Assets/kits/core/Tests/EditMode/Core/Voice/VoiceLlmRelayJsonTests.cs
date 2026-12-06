using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class VoiceLlmRelayJsonTests
    {
        [Test]
        public void TheRelayIsOffUntilTheGameTurnsItOn()
        {
            var spec = VoiceLlmRelaySpec.Default;

            Assert.That(spec.Enabled, Is.False);
            Assert.That(spec.Endpoint, Is.EqualTo("http://127.0.0.1:8790/voice/intent"));
            Assert.That(spec.TimeoutSeconds, Is.EqualTo(6f));
            Assert.That(VoiceLlmRelayJson.ResourcePath, Is.EqualTo("Tuning/voice-llm"));
        }

        [Test]
        public void TheJsonSetsWhetherWhereAndHowLong()
        {
            var spec = VoiceLlmRelayJson.Parse(
                @"{""enabled"": true, ""endpoint"": "" https://relay.example.com/voice/intent "", ""timeoutSeconds"": 3.5}", "voice-llm");

            Assert.That(spec.Enabled, Is.True);
            Assert.That(spec.Endpoint, Is.EqualTo("https://relay.example.com/voice/intent"));
            Assert.That(spec.EndpointUri.Host, Is.EqualTo("relay.example.com"));
            Assert.That(spec.TimeoutSeconds, Is.EqualTo(3.5f));
        }

        [Test]
        public void LeftOutItemsKeepTheDefaults()
        {
            var spec = VoiceLlmRelayJson.Parse(@"{""enabled"": true}", "voice-llm");

            Assert.That(spec.Enabled, Is.True);
            Assert.That(spec.Endpoint, Is.EqualTo(VoiceLlmRelaySpec.DefaultEndpoint));
            Assert.That(spec.TimeoutSeconds, Is.EqualTo(VoiceLlmRelaySpec.DefaultTimeoutSeconds));
        }

        [Test]
        public void AnEmptyEndpointIsAllowedOnlyWhileOff()
        {
            Assert.That(VoiceLlmRelayJson.Parse(@"{""enabled"": false, ""endpoint"": """"}", "voice-llm").EndpointUri, Is.Null);

            var error = Assert.Throws<TuningJsonException>(() => VoiceLlmRelayJson.Parse(@"{""enabled"": true, ""endpoint"": """"}", "voice-llm"));

            Assert.That(error.Item, Is.EqualTo("endpoint"));
        }

        [TestCase(@"{""endpoint"": ""ftp://relay.example.com/voice""}", "endpoint")]
        [TestCase(@"{""endpoint"": ""/voice/intent""}", "endpoint")]
        [TestCase(@"{""timeoutSeconds"": 0}", "timeoutSeconds")]
        [TestCase(@"{""timeoutSeconds"": 61}", "timeoutSeconds")]
        [TestCase(@"{""enabled"": ""yes""}", "enabled")]
        [TestCase(@"{""apiKey"": ""sk-123""}", "apiKey")]
        public void AWrongItemIsRejectedWithItsName(string json, string item)
        {
            var error = Assert.Throws<TuningJsonException>(() => VoiceLlmRelayJson.Parse(json, "voice-llm"));

            Assert.That(error.Item, Is.EqualTo(item));
        }
    }
}
