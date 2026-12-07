using System;
using System.Threading;
using System.Threading.Tasks;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // 音声を聞かず、決めた文字列を順に返す認識器。テストと、whisper を用意していない開発の場で、照合から先を確かめるのに使う。
    [DisallowMultipleComponent]
    public sealed class FixedSpeechRecognizer : MonoBehaviour, ISpeechRecognizer
    {
        [SerializeField, Tooltip("認識したことにする文字列。区切りごとに上から順に返し、最後まで行ったら頭に戻る。空なら何も聞き取れなかったことにする")]
        private string[] _texts = Array.Empty<string>();

        [SerializeField, Tooltip("返す言語のコード (ja・en など)。空なら声の設定の言語")]
        private string _languageCode = string.Empty;

        [SerializeField, Tooltip("返すまで待つ秒。認識の待ちを真似る")]
        private float _delaySeconds;

        [SerializeField, Tooltip("使えない認識器を真似るときの理由。空なら使える")]
        private string _unavailableReason = string.Empty;

        private int _next;

        public bool IsAvailable => string.IsNullOrWhiteSpace(_unavailableReason);

        public string UnavailableReason => IsAvailable ? null : _unavailableReason;

        public int Calls { get; private set; }

        public void Use(params string[] texts)
        {
            _texts = (string[])(texts ?? throw new ArgumentNullException(nameof(texts))).Clone();
            _next = 0;
        }

        public void UseLanguage(string languageCode)
        {
            var code = languageCode?.Trim() ?? string.Empty;
            if (code.Length > 0 && !GameLanguage.IsValidCode(code))
            {
                throw new ArgumentException("'" + code + "' is not a language code", nameof(languageCode));
            }

            _languageCode = code;
        }

        public void UseDelay(float seconds)
        {
            _delaySeconds = SpecGuard.NonNegativeFinite(seconds, nameof(seconds));
        }

        public void MakeUnavailable(string reason)
        {
            _unavailableReason = reason ?? string.Empty;
        }

        public async Awaitable<SpeechRecognition> RecognizeAsync(VoiceUtterance utterance, GameLanguage language, CancellationToken cancellationToken)
        {
            if (utterance == null)
            {
                throw new ArgumentNullException(nameof(utterance));
            }

            Calls++;
            if (!IsAvailable)
            {
                return SpeechRecognition.Failed(_unavailableReason, language);
            }

            var text = NextText();
            var code = _languageCode?.Trim() ?? string.Empty;
            var answered = language;
            if (code.Length > 0)
            {
                if (!GameLanguage.IsValidCode(code))
                {
                    return SpeechRecognition.Failed("'" + code + "' is not a language code", language);
                }

                answered = new GameLanguage(code);
            }

            if (_delaySeconds > 0f && !float.IsInfinity(_delaySeconds))
            {
                // Awaitable.WaitForSecondsAsync はゲームの時間で数えて止めた間は進まないので、声の入力と同じ実時間で待つ。
                await Task.Delay(TimeSpan.FromSeconds(_delaySeconds), cancellationToken);
            }

            cancellationToken.ThrowIfCancellationRequested();
            return SpeechRecognition.Recognized(text, answered);
        }

        private string NextText()
        {
            if (_texts == null || _texts.Length == 0)
            {
                return string.Empty;
            }

            var text = _texts[_next % _texts.Length] ?? string.Empty;
            _next = (_next + 1) % _texts.Length;
            return text;
        }
    }
}
