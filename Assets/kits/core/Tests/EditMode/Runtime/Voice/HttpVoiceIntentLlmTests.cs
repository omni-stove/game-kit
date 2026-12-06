using System;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class HttpVoiceIntentLlmTests
    {
        private static readonly VoiceLlmRelaySpec _enabled = new VoiceLlmRelaySpec(true, "http://127.0.0.1:8790/voice/intent", 2f);

        private GameObject _host;

        [TearDown]
        public void TearDown()
        {
            if (_host != null)
            {
                Object.DestroyImmediate(_host);
            }
        }

        [Test]
        public void TheRelayIsAvailableOnlyWhileEnabledAndNotDisposed()
        {
            using (var off = new HttpVoiceIntentLlm(VoiceLlmRelaySpec.Default))
            {
                Assert.That(off.IsAvailable, Is.False);
            }

            var on = new HttpVoiceIntentLlm(_enabled);
            Assert.That(on.IsAvailable, Is.True);
            Assert.That(on.Spec, Is.SameAs(_enabled));

            on.Dispose();

            Assert.That(on.IsAvailable, Is.False);
        }

        [Test]
        public void AnInvalidRelayJsonLeavesTheRelayOff()
        {
            LogAssert.Expect(LogType.Error, new Regex(@"^\[Voice\] voice LLM relay voice-llm is invalid: .*timeoutSeconds.*; the relay is off$"));

            var spec = VoiceCommandInput.ReadLlmRelaySpec(@"{""enabled"": true, ""timeoutSeconds"": -1}", "voice-llm");

            Assert.That(spec, Is.SameAs(VoiceLlmRelaySpec.Default));
            Assert.That(VoiceCommandInput.ReadLlmRelaySpec(null, "voice-llm"), Is.SameAs(VoiceLlmRelaySpec.Default));
        }

        [Test]
        public void WithoutRelayDataTheInputDoesNotSendToAnLlm()
        {
            LogAssert.Expect(LogType.Log, new Regex(@"^\[Voice\] llm relay is off \(enabled is false in Resources/Tuning/voice-llm\)"));

            _host = new GameObject("HttpVoiceIntentLlmTests");
            var input = _host.AddComponent<VoiceCommandInput>();

            Assert.That(input.LlmRelaySpec.Enabled, Is.False);
            Assert.That(input.Llm, Is.Null);
        }

        [Test]
        public void UsingAnEnabledRelayConnectsTheInputToIt()
        {
            _host = new GameObject("HttpVoiceIntentLlmTests");
            var input = _host.AddComponent<VoiceCommandInput>();
            LogAssert.Expect(LogType.Log, new Regex(@"^\[Voice\] llm relay http://127\.0\.0\.1:8790/voice/intent \(timeout 2\.00s\)$"));

            input.UseLlmRelay(_enabled);

            var relay = input.Llm as HttpVoiceIntentLlm;
            Assert.That(relay, Is.Not.Null);
            Assert.That(relay.Spec, Is.SameAs(_enabled));
            Assert.That(input.LlmRelaySpec, Is.SameAs(_enabled));

            input.UseLlmRelay(VoiceLlmRelaySpec.Default);

            Assert.That(input.Llm, Is.Null);
            Assert.That(relay.IsAvailable, Is.False);
        }

        [Test]
        public void ALlmTheGameSetsIsNotReplacedByTheRelay()
        {
            _host = new GameObject("HttpVoiceIntentLlmTests");
            _host.SetActive(false);
            var input = _host.AddComponent<VoiceCommandInput>();
            var stub = new StubLlm();
            input.Llm = stub;

            _host.SetActive(true);

            Assert.That(input.Llm, Is.SameAs(stub));
        }

        [Test]
        public void ATimedOutRelayIsLoggedAsARefusal()
        {
            var grammar = VoiceRuntimeTestGrammar.Grammar();
            var llm = new StubLlm
            {
                Answer = (text, _, __) => Task.FromResult(VoiceMatch.Refused(VoiceMatchSource.Llm, VoiceRefusal.LlmTimeout, VoiceText.Normalize(text))),
            };
            var pipeline = new VoiceCommandPipeline(language => language == grammar.Language ? grammar : null)
            {
                Recognizer = StubRecognizer.Saying("さっきの部隊を橋の向こうへ回して"),
                Llm = llm,
                Candidates = VoiceRuntimeTestGrammar.Candidates(),
            };
            LogAssert.Expect(LogType.Log, new Regex(@"^\[Voice\] llm refused LlmTimeout text='[^']+' in \d+ms$"));

            var task = pipeline.RunAsync(VoiceRuntimeTestGrammar.Utterance(), GameLanguage.Japanese, CancellationToken.None);

            Assert.That(task.IsCompleted, Is.True);
            Assert.That(task.Result.Outcome, Is.EqualTo(VoiceCommandOutcome.Refused));
            Assert.That(task.Result.Match.Refusal, Is.EqualTo(VoiceRefusal.LlmTimeout));
        }

        [Test]
        public void ARelayFailureIsLoggedWithTheEndpointAndReason()
        {
            Assert.That(
                VoiceCommandLog.LlmRelayFailed("http://127.0.0.1:8790/voice/intent", VoiceRefusal.LlmTimeout, "no answer within 6s"),
                Is.EqualTo("[Voice] llm relay http://127.0.0.1:8790/voice/intent LlmTimeout: no answer within 6s"));
        }

        [Test]
        public void TheRelayNeverHoldsAnApiKey()
        {
            Assert.That(typeof(VoiceLlmRelaySpec).GetProperty("ApiKey"), Is.Null);
            Assert.That(VoiceLlmRelayJson.ItemNames, Has.No.Member("apiKey"));
            Assert.That(typeof(HttpVoiceIntentLlm).GetInterfaces(), Has.Member(typeof(IDisposable)));
        }
    }
}
