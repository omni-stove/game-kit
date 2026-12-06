namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    internal static class VoiceTestGrammar
    {
        private static readonly string[] _northBridgeAlias = { "北の橋" };
        private static readonly string[] _southGateAlias = { "南門" };

        public const string Json = @"{
  ""language"": ""ja"",
  ""threshold"": 0.75,
  ""ambiguityMargin"": 0.05,
  ""maxTextLength"": 32,
  ""words"": [
    { ""id"": ""go"", ""forms"": [""へ"", ""へ行け"", ""に移動"", ""に向かえ""] },
    { ""id"": ""stop"", ""forms"": [""止まれ"", ""停止""] }
  ],
  ""intents"": [
    {
      ""id"": ""move"",
      ""slots"": [ { ""id"": ""squad"" }, { ""id"": ""place"" } ],
      ""patterns"": [""{squad}、{place}<go>"", ""{place}<go>、{squad}"", ""{squad}、移動""]
    },
    {
      ""id"": ""stop"",
      ""slots"": [ { ""id"": ""squad"" } ],
      ""patterns"": [""{squad}、<stop>""]
    }
  ]
}";

        public static VoiceGrammar Grammar()
        {
            return VoiceGrammarJson.Parse(Json, "voice-test-grammar");
        }

        // 班の読みはひらがなで登録し、カタカナや半角で言っても合うことを確かめる。
        public static VoiceCandidates Candidates()
        {
            var candidates = new VoiceCandidates();
            candidates.Set("squad", new[]
            {
                new VoiceCandidate("alpha", "あるふぁ"),
                new VoiceCandidate("bravo", "ぶらぼー"),
            });
            candidates.Set("place", new[]
            {
                new VoiceCandidate("north-bridge", "きたのはし", _northBridgeAlias),
                new VoiceCandidate("south-gate", "みなみもん", _southGateAlias),
            });
            return candidates;
        }
    }
}
