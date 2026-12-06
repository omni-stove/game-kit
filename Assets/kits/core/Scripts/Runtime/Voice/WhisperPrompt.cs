using System;
using GameKit.Core;

namespace GameKit.Runtime
{
    public sealed class WhisperPrompt
    {
        public WhisperPrompt(string language, string text)
        {
            var code = language?.Trim() ?? string.Empty;
            if (!GameLanguage.IsValidCode(code))
            {
                throw new ArgumentException("'" + language + "' is not a language code", nameof(language));
            }

            if (string.IsNullOrWhiteSpace(text))
            {
                throw new ArgumentException(nameof(text) + " must not be empty", nameof(text));
            }

            Language = code;
            Text = text.Trim();
        }

        public string Language { get; }

        public string Text { get; }
    }
}
