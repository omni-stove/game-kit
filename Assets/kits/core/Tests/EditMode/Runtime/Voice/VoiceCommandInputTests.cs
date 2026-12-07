using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class VoiceCommandInputTests
    {
        private readonly List<VoiceMatch> _commands = new List<VoiceMatch>();
        private readonly List<VoiceCommandResult> _results = new List<VoiceCommandResult>();
        private GameObject _host;
        private VoiceCommandInput _input;
        private FixedSpeechRecognizer _recognizer;

        [SetUp]
        public void SetUp()
        {
            _commands.Clear();
            _results.Clear();
            _host = new GameObject("VoiceCommandInputTests");
            _recognizer = _host.AddComponent<FixedSpeechRecognizer>();
            _input = _host.AddComponent<VoiceCommandInput>();

            // 本物の設定を読まないよう別のキーにし、言語はゲームの言語の保存を読まないよう決めておく。
            _input.Store = new VoiceCommandSettingsStore("GameKit.Tests.VoiceCommandInput." + Guid.NewGuid().ToString("N"));
            _input.ApplySettings(VoiceCommandSettings.Default.WithLanguageCode("ja"));
            _input.UseGrammar(VoiceRuntimeTestGrammar.Grammar());
            _input.Candidates = VoiceRuntimeTestGrammar.Candidates();
            _input.CommandIssued += _commands.Add;
            _input.Processed += _results.Add;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_host);
        }

        [Test]
        public void PressingAndReleasingTheKeyIssuesTheFixedCommand()
        {
            _recognizer.Use("アルファ、北の橋へ");

            _input.Step(0.1f, true);
            _input.Step(0.5f, true);
            _input.Step(0.1f, false);

            Assert.That(_recognizer.Calls, Is.EqualTo(1));
            Assert.That(_commands.Count, Is.EqualTo(1));
            Assert.That(_commands[0].IntentId, Is.EqualTo("move"));
            Assert.That(_commands[0].ValueOf("squad"), Is.EqualTo("alpha"));
            Assert.That(_commands[0].ValueOf("place"), Is.EqualTo("north-bridge"));
            Assert.That(_results.Count, Is.EqualTo(1));
            Assert.That(_results[0].AudioSeconds, Is.EqualTo(0.6f).Within(0.001f));
            Assert.That(_input.IsBusy, Is.False);
        }

        [Test]
        public void TheCommandIsLoggedWithTheVoiceTag()
        {
            _recognizer.Use("アルファ、北の橋へ");
            LogAssert.Expect(LogType.Log, new Regex(@"^\[Voice\] recognized 'アルファ、北の橋へ' language=ja in \d+ms$"));
            LogAssert.Expect(LogType.Log, new Regex(@"^\[Voice\] grammar accepted intent=move squad=alpha place=north-bridge confidence=1\.00 "));
            LogAssert.Expect(LogType.Log, new Regex(@"^\[Voice\] command accepted intent=move .* source=grammar \(audio 1\.00s, recognize \d+ms, match \d+ms, llm 0ms\)$"));

            _input.Submit(VoiceRuntimeTestGrammar.Utterance());
        }

        [Test]
        public void AQuickTapIsNotRecognized()
        {
            _recognizer.Use("アルファ、北の橋へ");

            _input.Step(0.1f, true);
            _input.Step(0.05f, false);

            Assert.That(_recognizer.Calls, Is.EqualTo(0));
            Assert.That(_results, Is.Empty);
        }

        [Test]
        public void ScreenButtonsTalkLikeTheKey()
        {
            _recognizer.Use("アルファ、北の橋へ");

            _input.BeginTalk();
            _input.Step(0.5f, false);
            _input.EndTalk();
            _input.Step(0.1f, false);

            Assert.That(_commands.Count, Is.EqualTo(1));
        }

        [Test]
        public void VoiceActivityModeIgnoresTheKey()
        {
            _recognizer.Use("アルファ、北の橋へ");
            _input.ApplySettings(_input.Settings.WithMode(VoiceCaptureMode.VoiceActivity));

            _input.Step(0.5f, true);
            _input.Step(0.1f, false);

            Assert.That(_recognizer.Calls, Is.EqualTo(0));
        }

        [Test]
        public void ARefusedTextIsProcessedButIssuesNoCommand()
        {
            _recognizer.Use("こんにちは");

            _input.Submit(VoiceRuntimeTestGrammar.Utterance());

            Assert.That(_commands, Is.Empty);
            Assert.That(_results.Count, Is.EqualTo(1));
            Assert.That(_results[0].Outcome, Is.EqualTo(VoiceCommandOutcome.Refused));
            Assert.That(_results[0].Match.Refusal, Is.EqualTo(VoiceRefusal.UnknownPhrase));
        }

        [Test]
        public void TheLlmDecidesWhatTheGrammarCannot()
        {
            _recognizer.Use("さっきの部隊を橋の向こうへ回して");
            _input.Llm = new StubLlm
            {
                Answer = (text, grammar, candidates) => Done.With(
                    VoiceLlmJson.ReadResponse("{\"intent\":\"move\",\"slots\":{\"squad\":\"alpha\",\"place\":\"north-bridge\"}}", text, grammar, candidates)),
            };

            _input.Submit(VoiceRuntimeTestGrammar.Utterance());

            Assert.That(_commands.Count, Is.EqualTo(1));
            Assert.That(_commands[0].Source, Is.EqualTo(VoiceMatchSource.Llm));
        }

        [Test]
        public void AnUnavailableRecognizerTellsWhyAndIssuesNothing()
        {
            _recognizer.MakeUnavailable("whisper library is missing");
            LogAssert.Expect(LogType.Warning, new Regex(@"^\[Voice\] recognizer unavailable: whisper library is missing$"));

            _input.Submit(VoiceRuntimeTestGrammar.Utterance());

            Assert.That(_commands, Is.Empty);
            Assert.That(_results[0].Outcome, Is.EqualTo(VoiceCommandOutcome.RecognizerUnavailable));
        }

        [Test]
        public void ARecognizerSetInCodeWinsOverTheComponent()
        {
            var stub = StubRecognizer.Saying("アルファ、北の橋へ");

            _input.Recognizer = stub;
            _input.Submit(VoiceRuntimeTestGrammar.Utterance());

            Assert.That(stub.Languages, Is.EqualTo(new[] { GameLanguage.Japanese }));
            Assert.That(_recognizer.Calls, Is.EqualTo(0));
            Assert.That(_commands.Count, Is.EqualTo(1));
        }

        [Test]
        public void TheRecognizerIsFoundOnTheSameObject()
        {
            Assert.That(_input.Recognizer, Is.SameAs(_recognizer));
        }

        [Test]
        public void UtterancesBeyondMaxQueuedDropTheOldestWaitingOne()
        {
            var hold = new AwaitableCompletionSource<SpeechRecognition>();
            _input.Recognizer = new StubRecognizer { Answer = (_, __, ___) => hold.Awaitable };
            LogAssert.Expect(LogType.Warning, new Regex(@"^\[Voice\] dropped a waiting 1\.00s utterance; more than maxQueued 2 were waiting$"));

            // 1 つ目は認識中で列から出ているので、待つのは後の 3 つで、最も古い 1 つを捨てる。
            for (var i = 0; i < 4; i++)
            {
                _input.Submit(VoiceRuntimeTestGrammar.Utterance());
            }

            Assert.That(_input.IsBusy, Is.True);
            Assert.That(_results, Is.Empty);
        }

        [Test]
        public void AThrowingHandlerDoesNotStopTheNextUtterance()
        {
            _recognizer.Use("アルファ、北の橋へ");
            void Throw(VoiceMatch _) => throw new InvalidOperationException("handler boom");
            _input.CommandIssued += Throw;
            LogAssert.Expect(LogType.Error, new Regex(@"^\[Voice\] a command handler threw: handler boom$"));
            LogAssert.Expect(LogType.Exception, new Regex("handler boom"));
            LogAssert.Expect(LogType.Error, new Regex(@"^\[Voice\] a command handler threw: handler boom$"));
            LogAssert.Expect(LogType.Exception, new Regex("handler boom"));

            _input.Submit(VoiceRuntimeTestGrammar.Utterance());
            _input.Submit(VoiceRuntimeTestGrammar.Utterance());

            Assert.That(_commands.Count, Is.EqualTo(2));
        }

        [Test]
        public void ListeningFollowsTheKeyAndThenTheRecognizer()
        {
            var hold = new AwaitableCompletionSource<SpeechRecognition>();
            _input.Recognizer = new StubRecognizer { Answer = (_, __, ___) => hold.Awaitable };

            Assert.That(_input.Listening, Is.EqualTo(VoiceListening.Idle));

            _input.Step(0.1f, true);

            Assert.That(_input.Listening, Is.EqualTo(VoiceListening.Listening));

            _input.Step(0.5f, true);
            _input.Step(0.1f, false);

            Assert.That(_input.IsCapturing, Is.False);
            Assert.That(_input.Listening, Is.EqualTo(VoiceListening.Recognizing));
        }

        [Test]
        public void SpeakingAgainWhileRecognizingShowsListening()
        {
            var hold = new AwaitableCompletionSource<SpeechRecognition>();
            _input.Recognizer = new StubRecognizer { Answer = (_, __, ___) => hold.Awaitable };
            _input.Submit(VoiceRuntimeTestGrammar.Utterance());

            _input.Step(0.1f, true);

            Assert.That(_input.IsBusy, Is.True);
            Assert.That(_input.Listening, Is.EqualTo(VoiceListening.Listening));
        }

        [Test]
        public void ACommandRecognizedLaterIsIssuedWhenTheRecognizerFinishes()
        {
            var hold = new AwaitableCompletionSource<SpeechRecognition>();
            _input.Recognizer = new StubRecognizer { Answer = (_, __, ___) => hold.Awaitable };
            _input.Submit(VoiceRuntimeTestGrammar.Utterance());

            Assert.That(_input.IsBusy, Is.True);
            Assert.That(_commands, Is.Empty);

            hold.SetResult(SpeechRecognition.Recognized("アルファ、北の橋へ", GameLanguage.Japanese));

            Assert.That(_commands.Count, Is.EqualTo(1));
            Assert.That(_input.IsBusy, Is.False);
        }

        [Test]
        public void EnablingCancelsTheUtteranceSubmittedWhileDisabled()
        {
            var hold = new AwaitableCompletionSource<SpeechRecognition>();
            var tokens = new List<CancellationToken>();
            _input.Recognizer = new StubRecognizer
            {
                Answer = (_, __, token) =>
                {
                    tokens.Add(token);
                    return hold.Awaitable;
                },
            };

            // Edit Mode では OnEnable が走らないので、ここでの Submit は無効の間の Submit と同じく自前の取り消しの印を作る。
            _input.Submit(VoiceRuntimeTestGrammar.Utterance());
            _input.RenewCancellation();

            Assert.That(tokens.Count, Is.EqualTo(1));
            Assert.That(tokens[0].IsCancellationRequested, Is.True);

            hold.SetResult(SpeechRecognition.Recognized("アルファ、北の橋へ", GameLanguage.Japanese));

            Assert.That(_commands, Is.Empty);
            Assert.That(_results, Is.Empty);
            Assert.That(_input.IsBusy, Is.False);
        }

        [Test]
        public void AnUtteranceAfterEnablingRunsWithTheNewCancellation()
        {
            var hold = new AwaitableCompletionSource<SpeechRecognition>();
            var tokens = new List<CancellationToken>();
            _input.Recognizer = new StubRecognizer
            {
                Answer = (_, asked, token) =>
                {
                    tokens.Add(token);
                    return tokens.Count == 1 ? hold.Awaitable : Done.With(SpeechRecognition.Recognized("アルファ、北の橋へ", asked));
                },
            };

            _input.Submit(VoiceRuntimeTestGrammar.Utterance());
            _input.RenewCancellation();
            _input.Submit(VoiceRuntimeTestGrammar.Utterance());
            hold.SetResult(SpeechRecognition.Recognized("アルファ、北の橋へ", GameLanguage.Japanese));

            Assert.That(tokens.Count, Is.EqualTo(2));
            Assert.That(tokens[1].IsCancellationRequested, Is.False);
            Assert.That(_commands.Count, Is.EqualTo(1));
            Assert.That(_input.IsBusy, Is.False);
        }

        [Test]
        public void ListeningIsIdleOnceTheCommandIsDecided()
        {
            _recognizer.Use("アルファ、北の橋へ");

            _input.Step(0.1f, true);
            _input.Step(0.5f, true);
            _input.Step(0.1f, false);

            Assert.That(_commands.Count, Is.EqualTo(1));
            Assert.That(_input.Listening, Is.EqualTo(VoiceListening.Idle));
        }

        [Test]
        public void ThePushToTalkKeyTextIsVByDefault()
        {
            Assert.That(_input.PushToTalkKeyText, Is.EqualTo("V"));
        }

        [Test]
        public void ThePushToTalkKeyTextFollowsTheTuning()
        {
            _input.Use(new VoiceCaptureSpec(pushToTalkBinding: "<Gamepad>/leftShoulder"));

            Assert.That(_input.PushToTalkKeyText, Is.EqualTo("Left Shoulder"));
        }

        [Test]
        public void ALanguageWithoutAGrammarIsNotMatched()
        {
            _recognizer.Use("go north");
            _recognizer.UseLanguage("en");
            LogAssert.Expect(LogType.Warning, new Regex(@"^\[Voice\] no voice grammar for language en "));

            _input.Submit(VoiceRuntimeTestGrammar.Utterance());

            Assert.That(_results[0].Outcome, Is.EqualTo(VoiceCommandOutcome.NoGrammar));
        }
    }
}
