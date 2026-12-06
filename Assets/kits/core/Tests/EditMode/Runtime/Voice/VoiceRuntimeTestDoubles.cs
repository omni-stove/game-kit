using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GameKit.Core;

namespace GameKit.Runtime.Tests
{
    internal static class VoiceRuntimeTestGrammar
    {
        private static readonly string[] _northBridgeAlias = { "北の橋" };

        public const string Json = @"{
  ""language"": ""ja"",
  ""words"": [ { ""id"": ""go"", ""forms"": [""へ"", ""に移動""] } ],
  ""intents"": [
    {
      ""id"": ""move"",
      ""slots"": [ { ""id"": ""squad"" }, { ""id"": ""place"" } ],
      ""patterns"": [""{squad}、{place}<go>""]
    }
  ]
}";

        public static VoiceGrammar Grammar()
        {
            return VoiceGrammarJson.Parse(Json, "voice-runtime-test-grammar");
        }

        public static VoiceCandidates Candidates()
        {
            var candidates = new VoiceCandidates();
            candidates.Set("squad", new[] { new VoiceCandidate("alpha", "あるふぁ") });
            candidates.Set("place", new[] { new VoiceCandidate("north-bridge", "きたのはし", _northBridgeAlias) });
            return candidates;
        }

        public static VoiceUtterance Utterance(float seconds = 1f)
        {
            return new VoiceUtterance(new float[(int)(seconds * VoiceUtterance.SampleRate)], VoiceCaptureEnd.Released);
        }
    }

    // 呼んだその場で終わる Task を返し、テストが待たずに結果を見られるようにする。
    internal sealed class StubRecognizer : ISpeechRecognizer
    {
        public bool IsAvailable { get; set; } = true;

        public string UnavailableReason { get; set; }

        public Func<VoiceUtterance, GameLanguage, CancellationToken, Task<SpeechRecognition>> Answer { get; set; }

        public List<GameLanguage> Languages { get; } = new List<GameLanguage>();

        public static StubRecognizer Saying(string text, GameLanguage? language = null)
        {
            return new StubRecognizer
            {
                Answer = (_, asked, __) => Task.FromResult(SpeechRecognition.Recognized(text, language ?? asked)),
            };
        }

        public Task<SpeechRecognition> RecognizeAsync(VoiceUtterance utterance, GameLanguage language, CancellationToken cancellationToken)
        {
            Languages.Add(language);
            return Answer(utterance, language, cancellationToken);
        }
    }

    internal sealed class StubLlm : IVoiceIntentLlm
    {
        public bool IsAvailable { get; set; } = true;

        public int Calls { get; private set; }

        public string LastText { get; private set; }

        public Func<string, VoiceGrammar, VoiceCandidates, Task<VoiceMatch>> Answer { get; set; }

        public Task<VoiceMatch> ResolveAsync(string text, VoiceGrammar grammar, VoiceCandidates candidates, CancellationToken cancellationToken)
        {
            Calls++;
            LastText = text;
            return Answer(text, grammar, candidates);
        }
    }
}
