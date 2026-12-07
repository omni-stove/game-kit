using System;
using System.Threading;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;

namespace GameKit.Runtime.Tests
{
    public sealed class VoiceCommandPipelineTests
    {
        private static VoiceCommandPipeline Pipeline(ISpeechRecognizer recognizer, IVoiceIntentLlm llm = null, VoiceGrammar grammar = null)
        {
            var known = grammar ?? VoiceRuntimeTestGrammar.Grammar();
            return new VoiceCommandPipeline(language => language == known.Language ? known : null)
            {
                Recognizer = recognizer,
                Llm = llm,
                Candidates = VoiceRuntimeTestGrammar.Candidates(),
            };
        }

        private static VoiceCommandResult Run(VoiceCommandPipeline pipeline, GameLanguage? language = null, CancellationToken token = default)
        {
            return Done.Result(pipeline.RunAsync(VoiceRuntimeTestGrammar.Utterance(), language ?? GameLanguage.Japanese, token));
        }

        [Test]
        public void TheRecognizedTextBecomesACommandThroughTheGrammar()
        {
            var llm = new StubLlm();

            var result = Run(Pipeline(StubRecognizer.Saying("アルファ、北の橋へ"), llm));

            Assert.That(result.Outcome, Is.EqualTo(VoiceCommandOutcome.Accepted));
            Assert.That(result.Text, Is.EqualTo("アルファ、北の橋へ"));
            Assert.That(result.Language, Is.EqualTo(GameLanguage.Japanese));
            Assert.That(result.AudioSeconds, Is.EqualTo(1f));
            Assert.That(result.Match.Source, Is.EqualTo(VoiceMatchSource.Grammar));
            Assert.That(result.Match.IntentId, Is.EqualTo("move"));
            Assert.That(result.Match.ValueOf("squad"), Is.EqualTo("alpha"));
            Assert.That(result.Match.ValueOf("place"), Is.EqualTo("north-bridge"));
            Assert.That(result.LlmMatch, Is.Null);
            Assert.That(llm.Calls, Is.EqualTo(0));
            Assert.That(result.RecognizeSeconds, Is.GreaterThanOrEqualTo(0d));
            Assert.That(result.MatchSeconds, Is.GreaterThanOrEqualTo(0d));
            Assert.That(result.LlmSeconds, Is.EqualTo(0d));
        }

        [Test]
        public void ARefusedTextGoesToTheLlmAndItsCommandIsUsed()
        {
            var llm = new StubLlm
            {
                Answer = (text, grammar, candidates) => Done.With(
                    VoiceLlmJson.ReadResponse("{\"intent\":\"move\",\"slots\":{\"squad\":\"alpha\",\"place\":\"north-bridge\"}}", text, grammar, candidates)),
            };

            var result = Run(Pipeline(StubRecognizer.Saying("さっきの部隊を橋の向こうへ回して"), llm));

            Assert.That(llm.Calls, Is.EqualTo(1));
            Assert.That(llm.LastText, Is.EqualTo("さっきの部隊を橋の向こうへ回して"));
            Assert.That(result.Outcome, Is.EqualTo(VoiceCommandOutcome.Accepted));
            Assert.That(result.GrammarMatch.IsAccepted, Is.False);
            Assert.That(result.Match, Is.SameAs(result.LlmMatch));
            Assert.That(result.Match.Source, Is.EqualTo(VoiceMatchSource.Llm));
            Assert.That(result.Match.ValueOf("place"), Is.EqualTo("north-bridge"));
        }

        [Test]
        public void WithoutAnLlmTheGrammarRefusalIsKept()
        {
            var result = Run(Pipeline(StubRecognizer.Saying("こんにちは"), new StubLlm { IsAvailable = false }));

            Assert.That(result.Outcome, Is.EqualTo(VoiceCommandOutcome.Refused));
            Assert.That(result.Match, Is.SameAs(result.GrammarMatch));
            Assert.That(result.Match.Refusal, Is.EqualTo(VoiceRefusal.UnknownPhrase));
        }

        [Test]
        public void AnLlmRefusalIsTheResult()
        {
            var llm = new StubLlm
            {
                Answer = (text, grammar, candidates) => Done.With(
                    VoiceMatch.Refused(VoiceMatchSource.Llm, VoiceRefusal.InvalidResponse, text)),
            };

            var result = Run(Pipeline(StubRecognizer.Saying("こんにちは"), llm));

            Assert.That(result.Outcome, Is.EqualTo(VoiceCommandOutcome.Refused));
            Assert.That(result.Match.Source, Is.EqualTo(VoiceMatchSource.Llm));
            Assert.That(result.Match.Refusal, Is.EqualTo(VoiceRefusal.InvalidResponse));
        }

        [Test]
        public void AThrowingLlmKeepsTheGrammarRefusalAndTellsWhy()
        {
            var llm = new StubLlm { Answer = (_, __, ___) => throw new InvalidOperationException("server down") };

            var result = Run(Pipeline(StubRecognizer.Saying("こんにちは"), llm));

            Assert.That(result.Outcome, Is.EqualTo(VoiceCommandOutcome.Refused));
            Assert.That(result.LlmMatch, Is.Null);
            Assert.That(result.Match, Is.SameAs(result.GrammarMatch));
            Assert.That(result.LlmFailure, Does.Contain("server down"));
        }

        [Test]
        public void TooLongATextIsNotSentToTheLlm()
        {
            var llm = new StubLlm();

            var result = Run(Pipeline(StubRecognizer.Saying(new string('あ', VoiceGrammar.DefaultMaxTextLength + 1)), llm));

            Assert.That(result.Outcome, Is.EqualTo(VoiceCommandOutcome.Refused));
            Assert.That(result.Match.Refusal, Is.EqualTo(VoiceRefusal.TooLong));
            Assert.That(llm.Calls, Is.EqualTo(0));
        }

        [Test]
        public void AnUnavailableRecognizerIsNotCalledAndItsReasonIsKept()
        {
            var recognizer = new StubRecognizer { IsAvailable = false, UnavailableReason = "no whisper model" };

            var result = Run(Pipeline(recognizer));

            Assert.That(result.Outcome, Is.EqualTo(VoiceCommandOutcome.RecognizerUnavailable));
            Assert.That(result.Failure, Is.EqualTo("no whisper model"));
            Assert.That(recognizer.Languages, Is.Empty);
            Assert.That(result.Match, Is.Null);
        }

        [Test]
        public void NoRecognizerIsUnavailable()
        {
            var result = Run(Pipeline(null));

            Assert.That(result.Outcome, Is.EqualTo(VoiceCommandOutcome.RecognizerUnavailable));
            Assert.That(result.Failure, Does.Contain(nameof(ISpeechRecognizer)));
        }

        [Test]
        public void AFailedOrThrowingRecognizerIsAFailure()
        {
            var failing = new StubRecognizer { Answer = (_, __, ___) => Done.With(SpeechRecognition.Failed("decode error")) };
            var throwing = new StubRecognizer { Answer = (_, __, ___) => throw new InvalidOperationException("crashed") };

            var failed = Run(Pipeline(failing));
            var thrown = Run(Pipeline(throwing));

            Assert.That(failed.Outcome, Is.EqualTo(VoiceCommandOutcome.RecognizerFailed));
            Assert.That(failed.Failure, Is.EqualTo("decode error"));
            Assert.That(thrown.Outcome, Is.EqualTo(VoiceCommandOutcome.RecognizerFailed));
            Assert.That(thrown.Failure, Does.Contain("crashed"));
        }

        [Test]
        public void AnEmptyTextIsNoSpeech()
        {
            var llm = new StubLlm();

            var result = Run(Pipeline(StubRecognizer.Saying("  "), llm));

            Assert.That(result.Outcome, Is.EqualTo(VoiceCommandOutcome.NoSpeech));
            Assert.That(result.Match, Is.Null);
            Assert.That(llm.Calls, Is.EqualTo(0));
        }

        [Test]
        public void TheRecognizedLanguagePicksTheGrammar()
        {
            var result = Run(Pipeline(StubRecognizer.Saying("go north", GameLanguage.English)), GameLanguage.Japanese);

            Assert.That(result.Outcome, Is.EqualTo(VoiceCommandOutcome.NoGrammar));
            Assert.That(result.Language, Is.EqualTo(GameLanguage.English));
            Assert.That(result.Text, Is.EqualTo("go north"));
        }

        [Test]
        public void TheSettingsLanguageIsPassedToTheRecognizer()
        {
            var recognizer = StubRecognizer.Saying("go north");

            Run(Pipeline(recognizer), GameLanguage.English);

            Assert.That(recognizer.Languages, Is.EqualTo(new[] { GameLanguage.English }));
        }

        [Test]
        public void ACancelledRunIsCancelled()
        {
            using var cancel = new CancellationTokenSource();
            var recognizer = new StubRecognizer
            {
                Answer = (_, language, token) =>
                {
                    cancel.Cancel();
                    token.ThrowIfCancellationRequested();
                    return Done.With(SpeechRecognition.Recognized("アルファ、北の橋へ", language));
                },
            };

            var result = Run(Pipeline(recognizer), token: cancel.Token);

            Assert.That(result.Outcome, Is.EqualTo(VoiceCommandOutcome.Cancelled));
            Assert.That(result.Match, Is.Null);
        }

        [Test]
        public void ARecognizerThatFinishesLaterIsAwaited()
        {
            var hold = new AwaitableCompletionSource<SpeechRecognition>();
            var pipeline = Pipeline(new StubRecognizer { Answer = (_, __, ___) => hold.Awaitable });

            var run = pipeline.RunAsync(VoiceRuntimeTestGrammar.Utterance(), GameLanguage.Japanese, CancellationToken.None);

            Assert.That(run.GetAwaiter().IsCompleted, Is.False);
            hold.SetResult(SpeechRecognition.Recognized("アルファ、北の橋へ", GameLanguage.Japanese));
            var result = Done.Result(run);
            Assert.That(result.Outcome, Is.EqualTo(VoiceCommandOutcome.Accepted));
            Assert.That(result.Match.ValueOf("place"), Is.EqualTo("north-bridge"));
        }

        [Test]
        public void ArgumentsAreChecked()
        {
            var pipeline = Pipeline(StubRecognizer.Saying("x"));

            Assert.Throws<ArgumentNullException>(() => new VoiceCommandPipeline(null));
            Assert.Throws<ArgumentNullException>(() => pipeline.Candidates = null);
            var noUtterance = pipeline.RunAsync(null, GameLanguage.Japanese, CancellationToken.None);
            var noLanguage = pipeline.RunAsync(VoiceRuntimeTestGrammar.Utterance(), default, CancellationToken.None);

            Assert.Throws<ArgumentNullException>(() => Done.Result(noUtterance));
            Assert.Throws<ArgumentException>(() => Done.Result(noLanguage));
        }
    }
}
