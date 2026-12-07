using System;
using System.Collections.Generic;
using System.Threading;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;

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

    internal static class Done
    {
        // Awaitable には終わった値から作る口が無いので、完了元で値を入れて終わった Awaitable を作る。
        public static Awaitable<T> With<T>(T value)
        {
            var source = new AwaitableCompletionSource<T>();
            source.SetResult(value);
            return source.Awaitable;
        }

        // 終わった Awaitable の結果を 1 度だけ読む。Awaitable は読むとプールに戻るので、2 度読まない。
        public static T Result<T>(Awaitable<T> awaitable)
        {
            Assert.That(awaitable.GetAwaiter().IsCompleted, Is.True);
            return awaitable.GetAwaiter().GetResult();
        }
    }

    // 呼んだその場で終わる Awaitable を返し、テストが待たずに結果を見られるようにする。
    internal sealed class StubRecognizer : ISpeechRecognizer
    {
        public bool IsAvailable { get; set; } = true;

        public string UnavailableReason { get; set; }

        public Func<VoiceUtterance, GameLanguage, CancellationToken, Awaitable<SpeechRecognition>> Answer { get; set; }

        public List<GameLanguage> Languages { get; } = new List<GameLanguage>();

        public static StubRecognizer Saying(string text, GameLanguage? language = null)
        {
            return new StubRecognizer
            {
                Answer = (_, asked, __) => Done.With(SpeechRecognition.Recognized(text, language ?? asked)),
            };
        }

        public Awaitable<SpeechRecognition> RecognizeAsync(VoiceUtterance utterance, GameLanguage language, CancellationToken cancellationToken)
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

        public Func<string, VoiceGrammar, VoiceCandidates, Awaitable<VoiceMatch>> Answer { get; set; }

        public Awaitable<VoiceMatch> ResolveAsync(string text, VoiceGrammar grammar, VoiceCandidates candidates, CancellationToken cancellationToken)
        {
            Calls++;
            LastText = text;
            return Answer(text, grammar, candidates);
        }
    }
}
