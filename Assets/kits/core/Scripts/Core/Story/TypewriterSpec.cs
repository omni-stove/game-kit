using System;

namespace GameKit.Core
{
    public sealed class TypewriterSpec
    {
        public const float DefaultCharactersPerSecond = 30f;
        public const float DefaultPunctuationPauseSeconds = 0.25f;
        public const string DefaultPunctuation = "、。，．,.!?！？…‥";

        public static TypewriterSpec Default { get; } = new TypewriterSpec();

        public TypewriterSpec(
            float charactersPerSecond = DefaultCharactersPerSecond,
            float punctuationPauseSeconds = DefaultPunctuationPauseSeconds,
            string punctuation = DefaultPunctuation)
        {
            CharactersPerSecond = SpecGuard.NonNegativeFinite(charactersPerSecond, nameof(charactersPerSecond));
            PunctuationPauseSeconds = SpecGuard.NonNegativeFinite(punctuationPauseSeconds, nameof(punctuationPauseSeconds));
            Punctuation = punctuation ?? throw new ArgumentNullException(nameof(punctuation));
        }

        // 0 なら全文をすぐ見せる。設定画面の「瞬間」をこの値で表す。
        public float CharactersPerSecond { get; }

        public float PunctuationPauseSeconds { get; }

        // 続けて並んだ句読点 (「……」) は、並びの終わりで 1 度だけ止める。
        public string Punctuation { get; }

        public bool IsInstant => CharactersPerSecond <= 0f;
    }
}
