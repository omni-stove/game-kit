using GameKit.Core;

namespace Voice.Intent.Server.Tests
{
    internal static class TestRequests
    {
        public const string Text = "さっきの部隊を橋の向こうへ回して";

        private const string _grammar = @"{
  ""language"": ""ja"",
  ""words"": [ { ""id"": ""go"", ""forms"": [""へ"", ""に移動""] } ],
  ""intents"": [
    {
      ""id"": ""move"",
      ""slots"": [ { ""id"": ""squad"" }, { ""id"": ""place"" } ],
      ""patterns"": [""{squad}、{place}<go>""]
    },
    {
      ""id"": ""hold"",
      ""slots"": [ { ""id"": ""squad"" }, { ""id"": ""from"", ""values"": ""place"", ""required"": false } ],
      ""patterns"": [""{squad}、待機""]
    },
    {
      ""id"": ""retreat"",
      ""patterns"": [""全軍撤退""]
    }
  ]
}";

        private static readonly string[] _northBridgeAlias = { "北の橋", "橋の向こう" };

        public static VoiceGrammar Grammar()
        {
            return VoiceGrammarJson.Parse(_grammar, "voice-intent-server-test-grammar");
        }

        public static VoiceCandidates Candidates()
        {
            var candidates = new VoiceCandidates();
            candidates.Set("squad", new[] { new VoiceCandidate("alpha", "あるふぁ"), new VoiceCandidate("bravo", "ぶらぼー") });
            candidates.Set("place", new[] { new VoiceCandidate("north-bridge", "きたのはし", _northBridgeAlias) });
            return candidates;
        }

        public static string Json(string text = Text)
        {
            return VoiceLlmJson.WriteRequest(text, Grammar(), Candidates());
        }

        public static VoiceLlmRequest Request(string text = Text)
        {
            return VoiceLlmJson.ReadRequest(Json(text), "test request");
        }
    }
}
