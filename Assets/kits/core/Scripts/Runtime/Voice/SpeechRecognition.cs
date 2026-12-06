using System;
using GameKit.Core;

namespace GameKit.Runtime
{
    public sealed class SpeechRecognition
    {
        private SpeechRecognition(string text, GameLanguage language, string failure)
        {
            Text = text;
            Language = language;
            Failure = failure;
        }

        // 聞き取れなかったときは空文字。失敗したときも空文字。
        public string Text { get; }

        public GameLanguage Language { get; }

        // 失敗したときの理由。うまくいったなら null。
        public string Failure { get; }

        public bool Succeeded => Failure == null;

        public static SpeechRecognition Recognized(string text, GameLanguage language)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            if (!language.IsDefined)
            {
                throw new ArgumentException(nameof(language) + " must be a defined language", nameof(language));
            }

            return new SpeechRecognition(text.Trim(), language, null);
        }

        public static SpeechRecognition Failed(string reason, GameLanguage language = default)
        {
            if (string.IsNullOrWhiteSpace(reason))
            {
                throw new ArgumentException(nameof(reason) + " must not be empty", nameof(reason));
            }

            return new SpeechRecognition(string.Empty, language, reason);
        }
    }
}
