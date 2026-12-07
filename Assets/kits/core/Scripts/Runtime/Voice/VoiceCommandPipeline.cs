using System;
using System.Diagnostics;
using System.Threading;
using GameKit.Core;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace GameKit.Runtime
{
    // 区切り 1 つを、認識 → 文法の照合 → (決まらなければ) LLM の順に命令にする。各段の結果と時間を [Voice] のログに出す。
    // マイクにも MonoBehaviour にも触らないので、決めた認識器と LLM を渡してテストできる。
    // 認識器と LLM はどのスレッドで終えてもよいので、待った後はメインスレッドに戻ってから続ける。
    public sealed class VoiceCommandPipeline
    {
        private readonly Func<GameLanguage, VoiceGrammar> _grammars;
        private VoiceCandidates _candidates = new VoiceCandidates();
        private VoiceMatcher _matcher;

        // grammars は言語の文法を返し、無ければ null を返す。認識器が言語を聞き分けることがあるので、言語ごとに引く。
        public VoiceCommandPipeline(Func<GameLanguage, VoiceGrammar> grammars)
        {
            _grammars = grammars ?? throw new ArgumentNullException(nameof(grammars));
        }

        public ISpeechRecognizer Recognizer { get; set; }

        public IVoiceIntentLlm Llm { get; set; }

        public VoiceCandidates Candidates
        {
            get => _candidates;
            set => _candidates = value ?? throw new ArgumentNullException(nameof(value));
        }

        public async Awaitable<VoiceCommandResult> RunAsync(VoiceUtterance utterance, GameLanguage language, CancellationToken cancellationToken)
        {
            if (utterance == null)
            {
                throw new ArgumentNullException(nameof(utterance));
            }

            if (!language.IsDefined)
            {
                throw new ArgumentException(nameof(language) + " must be a defined language", nameof(language));
            }

            var trace = new Progress(utterance.Seconds, language);
            var recognizer = Recognizer;
            if (recognizer == null || !recognizer.IsAvailable)
            {
                trace.Failure = recognizer == null ? "no " + nameof(ISpeechRecognizer) + " is set" : Reason(recognizer.UnavailableReason);
                Debug.LogWarning(VoiceCommandLog.RecognizerUnavailable(trace.Failure));
                return trace.Finish(VoiceCommandOutcome.RecognizerUnavailable);
            }

            var clock = Stopwatch.StartNew();
            SpeechRecognition recognition = null;
            var cancelled = false;
            try
            {
                recognition = await recognizer.RecognizeAsync(utterance, language, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                cancelled = true;
            }
            catch (Exception e)
            {
                // 認識器が約束を破って投げても、声の入力を止めずに次の区切りを受ける。
                recognition = SpeechRecognition.Failed(e.GetType().Name + ": " + e.Message);
            }

            trace.RecognizeSeconds = clock.Elapsed.TotalSeconds;
            await Awaitable.MainThreadAsync();
            if (cancelled || cancellationToken.IsCancellationRequested)
            {
                return trace.Finish(VoiceCommandOutcome.Cancelled);
            }

            if (recognition == null)
            {
                recognition = SpeechRecognition.Failed(nameof(ISpeechRecognizer) + "." + nameof(ISpeechRecognizer.RecognizeAsync) + " returned null");
            }

            if (!recognition.Succeeded)
            {
                trace.Failure = recognition.Failure;
                Debug.LogWarning(VoiceCommandLog.RecognizerFailed(recognition.Failure, trace.RecognizeSeconds));
                return trace.Finish(VoiceCommandOutcome.RecognizerFailed);
            }

            if (recognition.Language.IsDefined)
            {
                trace.Language = recognition.Language;
            }

            trace.Text = recognition.Text;
            Debug.Log(VoiceCommandLog.Recognized(recognition.Text, trace.Language, trace.RecognizeSeconds));
            if (recognition.Text.Length == 0)
            {
                return trace.Finish(VoiceCommandOutcome.NoSpeech);
            }

            var grammar = _grammars(trace.Language);
            if (grammar == null)
            {
                Debug.LogWarning(VoiceCommandLog.NoGrammar(trace.Language));
                return trace.Finish(VoiceCommandOutcome.NoGrammar);
            }

            var candidates = _candidates;
            clock.Restart();
            trace.GrammarMatch = MatcherFor(grammar).Match(recognition.Text, candidates);
            trace.MatchSeconds = clock.Elapsed.TotalSeconds;
            Debug.Log(VoiceCommandLog.Matched(trace.GrammarMatch, trace.MatchSeconds));
            if (trace.GrammarMatch.IsAccepted)
            {
                return trace.Finish(VoiceCommandOutcome.Accepted);
            }

            // 長すぎる文は LLM にも回さない。文法の上限は、LLM に送る量と費用の上限も兼ねるため。
            if (trace.GrammarMatch.Refusal == VoiceRefusal.TooLong)
            {
                return trace.Finish(VoiceCommandOutcome.Refused);
            }

            var llm = Llm;
            if (llm == null || !llm.IsAvailable)
            {
                Debug.Log(VoiceCommandLog.NoLlm(trace.GrammarMatch.Refusal));
                return trace.Finish(VoiceCommandOutcome.Refused);
            }

            clock.Restart();
            try
            {
                trace.LlmMatch = await llm.ResolveAsync(recognition.Text, grammar, candidates, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                cancelled = true;
            }
            catch (Exception e)
            {
                trace.LlmFailure = e.GetType().Name + ": " + e.Message;
            }

            trace.LlmSeconds = clock.Elapsed.TotalSeconds;
            await Awaitable.MainThreadAsync();
            if (cancelled || cancellationToken.IsCancellationRequested)
            {
                trace.LlmMatch = null;
                return trace.Finish(VoiceCommandOutcome.Cancelled);
            }

            if (trace.LlmFailure == null && trace.LlmMatch == null)
            {
                trace.LlmFailure = nameof(IVoiceIntentLlm) + "." + nameof(IVoiceIntentLlm.ResolveAsync) + " returned null";
            }

            if (trace.LlmFailure != null)
            {
                Debug.LogWarning(VoiceCommandLog.LlmFailed(trace.LlmFailure, trace.LlmSeconds));
                return trace.Finish(VoiceCommandOutcome.Refused);
            }

            Debug.Log(VoiceCommandLog.Matched(trace.LlmMatch, trace.LlmSeconds));
            return trace.Finish(trace.LlmMatch.IsAccepted ? VoiceCommandOutcome.Accepted : VoiceCommandOutcome.Refused);
        }

        private static string Reason(string reason)
        {
            return string.IsNullOrWhiteSpace(reason) ? "the recognizer gave no reason" : reason;
        }

        // 照合器は言い回しごとの下ごしらえを持つので、同じ文法が続く間は作り直さない。
        private VoiceMatcher MatcherFor(VoiceGrammar grammar)
        {
            if (_matcher == null || !ReferenceEquals(_matcher.Grammar, grammar))
            {
                _matcher = new VoiceMatcher(grammar);
            }

            return _matcher;
        }

        private sealed class Progress
        {
            public GameLanguage Language;
            public string Text;
            public string Failure;
            public VoiceMatch GrammarMatch;
            public VoiceMatch LlmMatch;
            public string LlmFailure;
            public double RecognizeSeconds;
            public double MatchSeconds;
            public double LlmSeconds;

            private readonly float _audioSeconds;

            public Progress(float audioSeconds, GameLanguage language)
            {
                _audioSeconds = audioSeconds;
                Language = language;
            }

            public VoiceCommandResult Finish(VoiceCommandOutcome outcome)
            {
                return new VoiceCommandResult(
                    outcome, _audioSeconds, Language, Text, Failure, GrammarMatch, LlmMatch, LlmFailure, RecognizeSeconds, MatchSeconds, LlmSeconds);
            }
        }
    }
}
